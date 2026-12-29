using Dapper;
using Microsoft.Data.Sqlite;

namespace Gradebook;

public sealed class Rule(string message) : Exception(message)
{
    internal static string Required(string value) =>
        string.IsNullOrWhiteSpace(value) ? throw new Rule("Complete all required fields.") : value.Trim();
    internal static string Key(string value) => Required(value).Normalize().ToUpperInvariant();
}

public sealed class Database(string path, bool existingOnly = false)
{
    public string DatabasePath { get; } = System.IO.Path.GetFullPath(path);

    private readonly string connectionString = new SqliteConnectionStringBuilder {
        DataSource = System.IO.Path.GetFullPath(path), ForeignKeys = true, Pooling = false,
        Mode = existingOnly ? SqliteOpenMode.ReadWrite : SqliteOpenMode.ReadWriteCreate
    }.ToString();

    public Task<string> Initialize()
    {
        return Run(db =>
        {
            var tables = db.Query<string>("""
                SELECT name FROM sqlite_master
                WHERE type='table' AND name IN ('Teacher','Student','Subject','Assessment')
                """).ToHashSet(StringComparer.Ordinal);

            var expected = new[] { "Teacher", "Student", "Subject", "Assessment" };
            if (expected.Any(name => !tables.Contains(name)))
                throw new Rule("The gradebook database schema is incomplete.");

            // Check the expected column names without reading private rows.
            db.ExecuteScalar<long>("SELECT count(*) FROM (SELECT TeacherId,Username,PasswordHash,RecoveryHash,FailedCount,RetryAfter FROM Teacher LIMIT 0)");
            db.ExecuteScalar<long>("SELECT count(*) FROM (SELECT StudentId,StudentNo,FullName,Email,Photo,Programme,Semester,ClassName,IsActive FROM Student LIMIT 0)");
            db.ExecuteScalar<long>("SELECT count(*) FROM (SELECT SubjectId,Code,Title,IsFinalised FROM Subject LIMIT 0)");
            db.ExecuteScalar<long>("SELECT count(*) FROM (SELECT AssessmentId,SubjectId,Name,NameKey,MaxMark,WeightBp FROM Assessment LIMIT 0)");
            var path = db.Query<DatabaseListEntry>("PRAGMA database_list").Single(entry => entry.Name == "main").File;
            System.Diagnostics.Debug.WriteLine($"SQLite database: {path}");
            return path;
        });
    }

    internal Task<T> Run<T>(Func<SqliteConnection,T> action) => Task.Run(() =>
    {
        try
        {
            using var db = new SqliteConnection(connectionString);
            db.Open();
            using var tx = db.BeginTransaction();
            var version = db.ExecuteScalar<int>("PRAGMA user_version");
            if (version == 0 && !existingOnly) db.Execute(Schema);
            else if (version == 0) throw new Rule("This file has no Gradebook schema version. Choose your original grades.db.");
            else if (version != 1) throw new Rule("This database needs a newer app version.");
            var result = action(db);
            tx.Commit();
            return result;
        }
        catch (SqliteException e) when (e.SqliteExtendedErrorCode == 2067)
        {
            throw new Rule("That number, code or component name is already in use.");
        }
        catch (SqliteException)
        {
            throw new Rule("Cannot access the gradebook. Check disk space and permissions, then retry.");
        }
    });

    private const string Schema = """
        CREATE TABLE Teacher(
            TeacherId INTEGER PRIMARY KEY CHECK(TeacherId=1),
            Username TEXT NOT NULL UNIQUE COLLATE NOCASE,
            PasswordHash TEXT NOT NULL, RecoveryHash TEXT NOT NULL,
            FailedCount INTEGER NOT NULL DEFAULT 0, RetryAfter INTEGER NOT NULL DEFAULT 0);
        CREATE TABLE Student(
            StudentId INTEGER PRIMARY KEY, StudentNo TEXT NOT NULL UNIQUE COLLATE NOCASE,
            FullName TEXT NOT NULL, Email TEXT, Photo BLOB CHECK(length(Photo)<=2097152),
            Programme TEXT NOT NULL, Semester INTEGER NOT NULL CHECK(Semester>0),
            ClassName TEXT NOT NULL, IsActive INTEGER NOT NULL DEFAULT 1);
        CREATE TABLE Subject(
            SubjectId INTEGER PRIMARY KEY AUTOINCREMENT, Code TEXT NOT NULL UNIQUE COLLATE NOCASE,
            Title TEXT NOT NULL, IsFinalised INTEGER NOT NULL DEFAULT 0);
        CREATE TABLE Assessment(
            AssessmentId INTEGER PRIMARY KEY AUTOINCREMENT,
            SubjectId INTEGER NOT NULL REFERENCES Subject ON DELETE CASCADE,
            Name TEXT NOT NULL, NameKey TEXT NOT NULL,
            MaxMark TEXT NOT NULL CHECK(CAST(MaxMark AS REAL)>0),
            WeightBp INTEGER NOT NULL CHECK(WeightBp BETWEEN 1 AND 10000),
            UNIQUE(SubjectId,NameKey));
        PRAGMA user_version=1;
        """;

    private sealed class DatabaseListEntry
    {
        public long Seq { get; init; }
        public string Name { get; init; } = "";
        public string File { get; init; } = "";
    }
}
