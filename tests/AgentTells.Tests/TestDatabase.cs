using AgentTells.Shop.Data;
using Microsoft.Data.Sqlite;

namespace AgentTells.Tests;

// Gives each test its own SQLite file in the test bin folder (inside the repo, git-ignored).
// We never use the system temp folder, because that is outside the project.
public class TestDatabase : IDisposable
{
    public string FilePath { get; }

    public string ConnectionString { get; }

    public TestDatabase() : this("shop-test-")
    {
    }

    // The prefix only makes the file name easier to recognize, for example "requestlog-test-".
    public TestDatabase(string fileNamePrefix)
    {
        string fileName = fileNamePrefix + Guid.NewGuid().ToString() + ".db";
        FilePath = Path.Combine(AppContext.BaseDirectory, fileName);
        ConnectionString = ShopDatabase.MakeConnectionString(FilePath);
    }

    public void Dispose()
    {
        // SQLite keeps closed connections in a pool, which keeps the file open.
        // Clearing the pool lets us delete the file.
        // Only THIS file's pool: ClearAllPools() would also pull connections away from other tests
        // that run at the same time (xUnit runs test classes in parallel), which made tests flaky.
        using SqliteConnection connection = new SqliteConnection(ConnectionString);
        SqliteConnection.ClearPool(connection);
        if (File.Exists(FilePath))
        {
            File.Delete(FilePath);
        }
    }
}
