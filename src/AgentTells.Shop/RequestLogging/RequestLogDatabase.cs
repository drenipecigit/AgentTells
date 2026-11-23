using Microsoft.Data.Sqlite;

namespace AgentTells.Shop.RequestLogging;

// Creates the request log: its own SQLite file, separate from shop.db.
public static class RequestLogDatabase
{
    // Reads "RequestLog:DatabasePath" from configuration. Same rule as the shop database:
    // a relative path is placed in the content root (the Shop project folder).
    public static string GetDatabasePath(IConfiguration configuration, string contentRootPath)
    {
        string? path = configuration["RequestLog:DatabasePath"];
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException("RequestLog:DatabasePath is missing in configuration.");
        }

        if (Path.IsPathRooted(path))
        {
            return path;
        }

        return Path.Combine(contentRootPath, path);
    }

    // Called once at startup. Safe to call again: the table is only created if it is missing.
    // These columns are the log format that a sensor will read. Change them only on purpose.
    public static void EnsureCreated(string connectionString)
    {
        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();

        using SqliteCommand create = connection.CreateCommand();
        create.CommandText =
            "CREATE TABLE IF NOT EXISTS RequestLog (" +
            "Id INTEGER PRIMARY KEY, " +
            "TimeUtc TEXT NOT NULL, " +
            "Method TEXT NOT NULL, " +
            "Path TEXT NOT NULL, " +
            "StatusCode INTEGER NOT NULL, " +
            "DurationMs REAL NOT NULL, " +
            "ClientIp TEXT, " +
            "UserAgent TEXT, " +
            "Referer TEXT, " +
            "AcceptLanguage TEXT, " +
            "Accept TEXT, " +
            "SecFetchMode TEXT, " +
            "SecFetchDest TEXT, " +
            "VisitorId TEXT, " +
            "VisitorCookieSent INTEGER, " +
            "UserId TEXT)";
        create.ExecuteNonQuery();
    }
}
