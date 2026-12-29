using Dapper;
using SkiaSharp;
using System.ComponentModel.DataAnnotations;

namespace Gradebook;

public sealed record Student
{
    public int StudentId { get; init; }
    public string StudentNo { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string Programme { get; set; } = "";
    public int Semester { get; set; } = 1;
    public string ClassName { get; set; } = "";
    public byte[]? Photo { get; set; }
    public bool IsActive { get; init; } = true;
}

public static class Photos
{
    public const int Limit = 2 * 1024 * 1024;
    public static void Check(byte[] data)
    {
        if (data.Length > Limit) throw new Rule("Choose a photo of 2 MiB or less.");
        try
        {
            using var stream = new MemoryStream(data,false);
            using var codec = SKCodec.Create(stream);
            if (codec?.EncodedFormat is SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg)
            {
                var info = codec.Info;
                if ((long)info.Width * info.Height <= 16000000)
                {
                    using var image = new SKBitmap(info.Width,info.Height);
                    if (codec.GetPixels(image.Info,image.GetPixels()) == SKCodecResult.Success) return;
                }
            }
        }
        catch (Exception e) when (e is not OutOfMemoryException) { }
        throw new Rule("Choose a valid PNG or JPEG up to 16 megapixels.");
    }
}

public sealed class Students(Account account)
{
    public const int Size = 8;
    public Task<(List<Student> Rows,List<string> Programmes,int Count)> Find(
        string query="",string programme="",bool all=false,int page=0) => account.Private(db =>
    {
        const string filter = """
             FROM Student WHERE (@all OR IsActive=1) AND (@programme='' OR Programme=@programme)
             AND (instr(upper(FullName),@term)>0 OR instr(StudentNo,@term)>0)
            """;
        var args = new { term=query.Trim().ToUpperInvariant(), programme, all, skip=page*Size, size=Size };
        return (db.Query<Student>("SELECT * "+filter+" ORDER BY FullName COLLATE NOCASE, StudentId LIMIT @size OFFSET @skip",args).ToList(),
            db.Query<string>("SELECT DISTINCT Programme FROM Student ORDER BY Programme").ToList(),
            db.ExecuteScalar<int>("SELECT count(*) "+filter,args));
    });

    public Task Save(Student input) => account.Private(db =>
    {
        var row = input with { StudentNo=Rule.Key(input.StudentNo), FullName=Rule.Required(input.FullName),
            Programme=Rule.Required(input.Programme), ClassName=Rule.Required(input.ClassName), Email=input.Email?.Trim() };
        if (row.Semester < 1) throw new Rule("Semester must be positive.");
        if (!string.IsNullOrEmpty(row.Email) && !new EmailAddressAttribute().IsValid(row.Email))
            throw new Rule("Enter a valid email address.");
        if (row.Photo != null) Photos.Check(row.Photo);
        if (db.Execute(row.StudentId == 0 ? """
            INSERT INTO Student(StudentNo,FullName,Programme,Semester,ClassName,Email,Photo)
            VALUES(@StudentNo,@FullName,@Programme,@Semester,@ClassName,@Email,@Photo)
            """ : """
            UPDATE Student SET StudentNo=@StudentNo,FullName=@FullName,Programme=@Programme,
            Semester=@Semester,ClassName=@ClassName,Email=@Email,Photo=@Photo WHERE StudentId=@StudentId
            """,row)!=1) throw new Rule("Student not found.");
        return true;
    });

    public Task SetActive(int id,bool active) => account.Private(db =>
        db.Execute("UPDATE Student SET IsActive=@active WHERE StudentId=@id",new {id,active})==1
            ? true : throw new Rule("Student not found."));
}
