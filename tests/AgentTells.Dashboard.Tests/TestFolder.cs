using AgentTells.VisitReport;
using Microsoft.Data.Sqlite;

namespace AgentTells.Dashboard.Tests;

// Gives each test its own empty folder in the test bin folder (inside the repo, git-ignored).
// Every file a test makes, or gives the dashboard as its log file, is inside this folder, so even mutated
// code can only create or change files here. We never use the system temp folder (outside the project).
// A copy of the one in AgentTells.VisitReport.Tests.
public class TestFolder : IDisposable
{
    public string FolderPath { get; }

    public TestFolder()
    {
        FolderPath = Path.Combine(AppContext.BaseDirectory, "dashboard-test-" + Guid.NewGuid().ToString());
        Directory.CreateDirectory(FolderPath);
    }

    // A path inside the folder. The file is not created.
    public string PathOf(string fileName)
    {
        return Path.Combine(FolderPath, fileName);
    }

    // The names of every file in the folder, sorted, to see that nothing was added.
    public List<string> FileNames()
    {
        List<string> names = new List<string>();
        foreach (string file in Directory.GetFiles(FolderPath))
        {
            names.Add(Path.GetFileName(file));
        }
        names.Sort(StringComparer.Ordinal);
        return names;
    }

    public void Dispose()
    {
        if (!Directory.Exists(FolderPath))
        {
            return;
        }

        // A mutant that turns pooling on would keep a file open, and the folder could not be deleted.
        // So clear the pools of THIS folder's files only (never ClearAllPools: other tests run at the same time).
        foreach (string file in Directory.GetFiles(FolderPath))
        {
            using SqliteConnection readerConnection = new SqliteConnection(LogFileReader.MakeConnectionString(file));
            SqliteConnection.ClearPool(readerConnection);
            using SqliteConnection testConnection = new SqliteConnection(TestLogFile.MakeWritableConnectionString(file));
            SqliteConnection.ClearPool(testConnection);
        }

        Directory.Delete(FolderPath, true);
    }
}
