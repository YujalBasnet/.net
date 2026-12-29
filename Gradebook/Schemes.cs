using Dapper;
using System.Globalization;

namespace Gradebook;

public sealed record Subject
{
    public int SubjectId { get; init; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public bool IsFinalised { get; init; }
}

public sealed record Assessment
{
    public int AssessmentId { get; init; }
    public int SubjectId { get; init; }
    public string Name { get; set; } = "";
    public string MaxMark { get; set; } = "";
    public int WeightBp { get; init; }
}

public sealed class Schemes(Account account)
{
    public Task<List<Subject>> List() => account.Private(db =>
        db.Query<Subject>("SELECT * FROM Subject ORDER BY Code").ToList());
    public Task<List<Assessment>> Parts(int id) => account.Private(db =>
        db.Query<Assessment>("SELECT * FROM Assessment WHERE SubjectId=@id ORDER BY AssessmentId",new {id}).ToList());

    public Task<int> Save(Subject subject) => account.Private(db =>
    {
        var args = new { code=Rule.Key(subject.Code),title=Rule.Required(subject.Title),id=subject.SubjectId };
        if (args.id == 0)
            return db.ExecuteScalar<int>("INSERT INTO Subject(Code,Title) VALUES(@code,@title) RETURNING SubjectId",args);
        RequireOne(db.Execute("UPDATE Subject SET Code=@code,Title=@title,IsFinalised=0 WHERE SubjectId=@id",args));
        return args.id;
    });

    public Task Delete(int id) => account.Private(db =>
        RequireOne(db.Execute("DELETE FROM Subject WHERE SubjectId=@id",new {id})));

    public Task Finalise(int id) => account.Private(db =>
    {
        if (db.ExecuteScalar<int>("SELECT sum(WeightBp) FROM Assessment WHERE SubjectId=@id",new {id}) != 10000)
            throw new Rule("Add components totalling exactly 100%.");
        return RequireOne(db.Execute("UPDATE Subject SET IsFinalised=1 WHERE SubjectId=@id",new {id}));
    });

    public static int BasisPoints(string text)
    {
        var value = text.Trim();
        if (!decimal.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var percent)
            || percent is <= 0 or > 100 || (value.Contains('.') && value.Length-value.IndexOf('.')>3))
            throw new Rule("Enter a weight above 0 and up to 100 with at most two decimal places.");
        return (int)(percent*100);
    }

    public Task Save(Assessment part,string weight) => account.Private(db =>
    {
        var bp = BasisPoints(weight);
        if (!decimal.TryParse(part.MaxMark,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var mark) || mark<=0)
            throw new Rule("Maximum mark must be positive.");
        var args = new { id=part.AssessmentId, sid=part.SubjectId, name=Rule.Required(part.Name),
            key=Rule.Key(part.Name), max=mark.ToString(CultureInfo.InvariantCulture), bp };
        RequireOne(db.Execute("UPDATE Subject SET IsFinalised=0 WHERE SubjectId=@sid",args));
        var other = db.ExecuteScalar<int>("SELECT coalesce(sum(WeightBp),0) FROM Assessment WHERE SubjectId=@sid AND AssessmentId<>@id",args);
        if (other+bp>10000) throw new Rule("The total cannot exceed 100%.");
        return RequireOne(db.Execute(args.id==0 ? """
            INSERT INTO Assessment(SubjectId,Name,NameKey,MaxMark,WeightBp) VALUES(@sid,@name,@key,@max,@bp)
            """ : """
            UPDATE Assessment SET Name=@name,NameKey=@key,MaxMark=@max,WeightBp=@bp WHERE AssessmentId=@id AND SubjectId=@sid
            """,args));
    });

    public Task Remove(Assessment part) => account.Private(db =>
    {
        RequireOne(db.Execute("DELETE FROM Assessment WHERE AssessmentId=@AssessmentId AND SubjectId=@SubjectId",part));
        return RequireOne(db.Execute("UPDATE Subject SET IsFinalised=0 WHERE SubjectId=@SubjectId",part));
    });

    private static int RequireOne(int count) => count==1 ? count : throw new Rule("Record not found. Refresh and retry.");
}
