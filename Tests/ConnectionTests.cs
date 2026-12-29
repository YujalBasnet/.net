using Gradebook;
using Xunit;

public sealed class ConnectionTests : IDisposable
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"Gradebook test {Guid.NewGuid()}.db");
    public void Dispose() => File.Delete(path);

    [Fact]
    public async Task MissingFileIsNotRecreated()
    {
        await Assert.ThrowsAsync<Rule>(() => new Database(path, existingOnly:true).Initialize());
        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task UnversionedFileIsNotInitialised()
    {
        File.WriteAllBytes(path, Array.Empty<byte>());
        await Assert.ThrowsAsync<Rule>(() => new Database(path, existingOnly:true).Initialize());
        Assert.Equal(0L, new FileInfo(path).Length);
    }

    [Fact]
    public async Task ExistingFileRetainsStudentAfterReopening()
    {
        var initial = new Database(path);
        await initial.Initialize();
        const string password = "Fictional-password-2026";
        var first = new Account(initial,TimeProvider.System);
        await first.Setup("TestTeacher",password,password);
        await first.Login("TestTeacher",password);
        await new Students(first).Save(new Student {
            FullName="Test Student", StudentNo="TEST-21", ClassName="A", Programme="Computing"
        });
        first.SignOut();
        var again = new Database(path,existingOnly:true);
        Assert.Equal(Path.GetFullPath(path),await again.Initialize(),ignoreCase:true);
        var second = new Account(again,TimeProvider.System);
        await second.Login("TestTeacher",password);
        Assert.Equal("TEST-21",Assert.Single((await new Students(second).Find()).Rows).StudentNo);
    }
}
