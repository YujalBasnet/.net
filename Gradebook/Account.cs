using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Dapper;

namespace Gradebook;

public sealed class Account(Database store, TimeProvider clock)
{
    private readonly PasswordHasher<Account> hasher = new();
    private volatile string? session;
    public bool SignedIn => session != null;
    public bool Locked { get; private set; }
    public void SignOut(bool locked = false)
    {
        Locked = locked && SignedIn;
        session = null;
    }

    internal Task<T> Private<T>(Func<SqliteConnection,T> operation)
    {
        var ticket = session;
        return store.Run(db =>
        {
            if (ticket == null || ticket != session ||
                ticket != db.ExecuteScalar<string>("SELECT PasswordHash FROM Teacher"))
                throw new Rule("Sign in again to continue.");
            return operation(db);
        });
    }

    public Task<bool> Exists() => store.Run(db => db.ExecuteScalar<int>("SELECT count(*) FROM Teacher") != 0);

    private static void Validate(string password, string confirmation)
    {
        if (password.Length is < 12 or > 256 || string.IsNullOrWhiteSpace(password))
            throw new Rule("Use 12–256 characters for your password.");
        if (password != confirmation) throw new Rule("The passwords do not match.");
    }

    private string Rotate(SqliteConnection db, string username, string password)
    {
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(20));
        db.Execute("""
            INSERT INTO Teacher(TeacherId,Username,PasswordHash,RecoveryHash)
            VALUES(1,@username,@hash,@recovery)
            ON CONFLICT(TeacherId) DO UPDATE SET PasswordHash=excluded.PasswordHash,
            RecoveryHash=excluded.RecoveryHash,FailedCount=0,RetryAfter=0
            """, new { username, hash=hasher.HashPassword(this,password), recovery=hasher.HashPassword(this,code) });
        return code;
    }

    public Task<string> Setup(string username,string password,string confirmation) => store.Run(db =>
    {
        if (db.ExecuteScalar<int>("SELECT count(*) FROM Teacher") != 0)
            throw new Rule("An account already exists. Sign in instead.");
        var key = Rule.Key(username);
        if (key.Length is < 3 or > 50 || key.Any(c => !char.IsLetterOrDigit(c) && !"._-".Contains(c)))
            throw new Rule("Use 3–50 letters, digits, dots, underscores or hyphens.");
        Validate(password,confirmation);
        return Rotate(db,key,password);
    });

    public async Task Login(string username,string password)
    {
        session = await Verify(username,password);
        Locked = false;
    }

    public async Task Change(string current,string password,string confirmation)
    {
        Validate(password,confirmation);
        await Verify(null,current,password);
        SignOut();
    }

    public async Task<string> Reset(string username,string code,string password,string confirmation)
    {
        Validate(password,confirmation);
        var replacement = await Verify(username,code.Trim(),password);
        SignOut();
        return replacement;
    }

    private async Task<string> Verify(string? username,string secret,string? password=null)
    {
        var result = await store.Run<string?>(db =>
        {
            var user = db.QuerySingleOrDefault<Teacher>("SELECT * FROM Teacher");
            long now = clock.GetUtcNow().ToUnixTimeSeconds();
            if (user == null || user.RetryAfter > now) return null;
            bool reset = username != null && password != null;
            var hash = reset ? user.RecoveryHash : user.PasswordHash;
            if (hasher.VerifyHashedPassword(this,hash,secret) == PasswordVerificationResult.Failed ||
                (username == null ? session != user.PasswordHash : username.Trim().Normalize().ToUpperInvariant() != user.Username))
            {
                db.Execute("""
                    UPDATE Teacher SET FailedCount=(FailedCount+1)%5,
                    RetryAfter=CASE WHEN FailedCount>=4 THEN @until ELSE 0 END
                    """, new { until=now+60 });
                return null; // Commit the failure before reporting it.
            }
            if (reset) return Rotate(db,user.Username,password!);
            var next = password == null ? hash : hasher.HashPassword(this,password);
            db.Execute("UPDATE Teacher SET PasswordHash=@next,FailedCount=0,RetryAfter=0",new { next });
            return next;
        });
        return result ?? throw new Rule("Could not verify credentials. After five attempts, wait one minute.");
    }

    private sealed record Teacher
    {
        public string Username { get; init; } = "";
        public string PasswordHash { get; init; } = "";
        public string RecoveryHash { get; init; } = "";
        public long RetryAfter { get; init; }
    }
}
