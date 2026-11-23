using Microsoft.Data.Sqlite;

namespace AgentTells.Tests;

public class TestDatabaseTests
{
    // TestDatabase.Dispose clears only its own connection pool (not every pool in the process).
    // This checks that the file can still be deleted after the database was used: on Windows a pooled
    // connection keeps the file open, so a missing ClearPool would make File.Delete fail.
    [Fact]
    public void Dispose_DeletesItsOwnFile_EvenAfterItWasUsed()
    {
        TestDatabase database = new TestDatabase("pool-test-");
        using (SqliteConnection connection = new SqliteConnection(database.ConnectionString))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            command.ExecuteScalar();
        }
        Assert.True(File.Exists(database.FilePath));

        database.Dispose();

        Assert.False(File.Exists(database.FilePath));
    }
}
