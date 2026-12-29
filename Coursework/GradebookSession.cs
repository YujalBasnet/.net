using Gradebook;

namespace Coursework;

// The router is mounted only after selection. Keep one file for the WebView lifetime.
public sealed class GradebookSession
{
    public Database? Current { get; private set; }
    public string ActivePath { get; private set; } = "";

    public async Task Connect(string path, bool create)
    {
        if (Current != null) throw new Rule("Restart Gradebook to change files.");
        path = Path.GetFullPath(path);
        if (create)
        {
            // CreateNew refuses to truncate an existing file, even in a race.
            using (File.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
            await new Database(path).Initialize();
        }
        else if (!File.Exists(path))
            throw new Rule("File missing. Select an existing grades.db to continue.");

        var selected = new Database(path, existingOnly: true);
        ActivePath = await selected.Initialize();
        Current = selected;
    }
}
