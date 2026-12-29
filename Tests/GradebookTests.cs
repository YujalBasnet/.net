using Gradebook;
using Xunit;

public sealed class GradebookTests : IDisposable
{
    private const string Password="Fictional-Test-Only!";
    private readonly string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".db");
    private Account Open() => new(new Database(path),TimeProvider.System);
    public void Dispose() => File.Delete(path);
    private async Task<Account> Login()
    {
        var account=Open();
        if (!await account.Exists()) await account.Setup("Teacher",Password,Password);
        await account.Login(" teacher ",Password);
        return account;
    }

    [Fact]
    public async Task CredentialsRotateAndRoutesRequireSession()
    {
        var a=Open();
        await Assert.ThrowsAsync<Rule>(()=>a.Setup("teacher",Password,"different"));
        var code=await a.Setup("teacher",Password,Password);
        await Assert.ThrowsAsync<Rule>(()=>a.Setup("other",Password,Password));
        await Assert.ThrowsAsync<Rule>(()=>a.Login("teacher","bad"));
        await a.Login("Teacher",Password);
        a.SignOut(true);
        await Assert.ThrowsAsync<Rule>(()=>new Students(a).Find());
        await a.Login("teacher",Password);
        await Assert.ThrowsAsync<Rule>(()=>a.Change("bad",Password,Password));
        var next=Password+"2";
        await a.Change(Password,next,next);
        await Assert.ThrowsAsync<Rule>(()=>a.Login("teacher",Password));
        await a.Login("teacher",next);
        a.SignOut();
        await Assert.ThrowsAsync<Rule>(()=>new Schemes(a).List());
        var replacement=await a.Reset("teacher",code,Password,Password);
        Assert.NotEqual(code,replacement);
        Assert.False(a.SignedIn);
        await Assert.ThrowsAsync<Rule>(()=>a.Reset("teacher",code,next,next));
        await Assert.ThrowsAsync<Rule>(()=>a.Login("teacher",next));
        await a.Login("teacher",Password);
        Assert.False(Open().SignedIn);
    }

    [Fact]
    public async Task ThrottlePersists()
    {
        var a=await Login();
        a.SignOut();
        for(int i=0;i<5;i++) await Assert.ThrowsAsync<Rule>(()=>a.Login("teacher","wrong"));
        await Assert.ThrowsAsync<Rule>(()=>Open().Login("teacher",Password));
    }

    [Fact]
    public async Task StudentLifecycle()
    {
        var service=new Students(await Login());
        var png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");
        var row=new Student { StudentNo=" s-001 ",FullName="Asha Rai",Programme="Computing",ClassName="A",Photo=png };
        await Assert.ThrowsAsync<Rule>(()=>service.Save(row with {Photo=[1,2]}));
        await Assert.ThrowsAsync<Rule>(()=>service.Save(row with {Semester=0}));
        await service.Save(row);
        var saved=Assert.Single((await service.Find("asha","Computing")).Rows);
        Assert.Equal(png,saved.Photo);
        await service.Save(saved with { Semester=2 });
        await service.SetActive(saved.StudentId,false);
        Assert.Empty((await service.Find()).Rows);
        await Assert.ThrowsAsync<Rule>(()=>service.Save(row with {StudentNo="S-001"}));
        await service.SetActive(saved.StudentId,true);
        var again=Assert.Single((await new Students(await Login()).Find("s-001")).Rows);
        Assert.Equal(2,again.Semester);
        Assert.Equal(png,again.Photo);
    }

    [Theory]
    [InlineData("60","40")]
    [InlineData("33.33","33.34")]
    public async Task SchemeLifecycle(string first,string last)
    {
        var s=new Schemes(await Login());
        var subject=new Subject { Code=" cs6004 ",Title="Application Development" };
        var id=await s.Save(subject);
        await Assert.ThrowsAsync<Rule>(()=>s.Save(subject with {Code="CS6004"}));
        var part=new Assessment {SubjectId=id,Name="Coursework",MaxMark="100"};
        await Assert.ThrowsAsync<Rule>(()=>s.Save(part with {MaxMark="0"},first));
        await Assert.ThrowsAsync<Rule>(()=>s.Save(part,"1.001"));
        await s.Save(part,first);
        await Assert.ThrowsAsync<Rule>(()=>s.Save(part with {Name=" coursework "},"1"));
        var other=await s.Save(subject with {Code="OTHER"});
        await s.Save(part with {SubjectId=other},first);
        await s.Delete(other);
        Assert.Empty(await s.Parts(other));
        Assert.False(Assert.Single(await s.List()).IsFinalised);
        await Assert.ThrowsAsync<Rule>(()=>s.Finalise(id));
        if(first=="60") await Assert.ThrowsAsync<Rule>(()=>s.Save(part with {Name="Extra"},"41"));
        else await s.Save(part with {Name="Group coursework"},first);
        await s.Save(part with {Name="Practical exam",MaxMark="50"},last);
        await s.Finalise(id);
        s=new Schemes(await Login());
        var saved=Assert.Single(await s.List());
        Assert.True(saved.IsFinalised);
        var item=(await s.Parts(id))[0];
        await Assert.ThrowsAsync<Rule>(()=>s.Save(item,"99"));
        Assert.True(Assert.Single(await s.List()).IsFinalised);
        await s.Save(item with {Name="Report"},first);
        Assert.False(Assert.Single(await s.List()).IsFinalised);
        await s.Finalise(id);
        await s.Save(saved with {Title="Development"});
        Assert.False(Assert.Single(await s.List()).IsFinalised);
        await s.Remove(item);
        Assert.DoesNotContain(await s.Parts(id),x=>x.AssessmentId==item.AssessmentId);
        await s.Delete(id);
        Assert.Empty(await s.List());
    }
}
