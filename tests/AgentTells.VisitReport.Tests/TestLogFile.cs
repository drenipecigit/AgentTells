using AgentTells.Sensor;
using Microsoft.Data.Sqlite;

namespace AgentTells.VisitReport.Tests;

// Builds hand-made log files for the tests. The test side may create and write files; the reader may not.
// No connection pool, so the file is closed again when we are done and can be deleted.
public static class TestLogFile
{
    // A copy of the Shop's CREATE TABLE (RequestLogDatabase.EnsureCreated). A copy, because these tests
    // must not reference the Shop. A test in AgentTells.Tests checks the Shop's real table.
    public static readonly string[] RealColumns =
    {
        "Id INTEGER PRIMARY KEY",
        "TimeUtc TEXT NOT NULL",
        "Method TEXT NOT NULL",
        "Path TEXT NOT NULL",
        "StatusCode INTEGER NOT NULL",
        "DurationMs REAL NOT NULL",
        "ClientIp TEXT",
        "UserAgent TEXT",
        "Referer TEXT",
        "AcceptLanguage TEXT",
        "Accept TEXT",
        "SecFetchMode TEXT",
        "SecFetchDest TEXT",
        "VisitorId TEXT",
        "VisitorCookieSent INTEGER",
        "UserId TEXT",
    };

    // The same names, but no primary key and no NOT NULL. Lets a test store rows out of order, or NULL
    // where the real format forbids it (like a hand-edited file).
    public static readonly string[] LooseColumns =
    {
        "Id INTEGER",
        "TimeUtc TEXT",
        "Method TEXT",
        "Path TEXT",
        "StatusCode INTEGER",
        "DurationMs REAL",
        "ClientIp TEXT",
        "UserAgent TEXT",
        "Referer TEXT",
        "AcceptLanguage TEXT",
        "Accept TEXT",
        "SecFetchMode TEXT",
        "SecFetchDest TEXT",
        "VisitorId TEXT",
        "VisitorCookieSent INTEGER",
        "UserId TEXT",
    };

    public static string MakeWritableConnectionString(string path)
    {
        SqliteConnectionStringBuilder builder = new SqliteConnectionStringBuilder();
        builder.DataSource = path;
        builder.Mode = SqliteOpenMode.ReadWriteCreate;
        builder.Pooling = false;
        return builder.ToString();
    }

    // Runs SQL written in the test itself (never anything from outside).
    public static void Execute(string path, string sql)
    {
        using SqliteConnection connection = new SqliteConnection(MakeWritableConnectionString(path));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public static void CreateTable(string path, string[] columns)
    {
        Execute(path, "CREATE TABLE RequestLog (" + string.Join(", ", columns) + ")");
    }

    public static void CreateRealTable(string path)
    {
        CreateTable(path, RealColumns);
    }

    // A row with every not-null field filled in, and every nullable field null.
    public static LogRow MakeRow(long id)
    {
        LogRow row = new LogRow();
        row.Id = id;
        row.TimeUtc = "2026-11-23T14:05:09.123Z";
        row.Method = "GET";
        row.Path = "/";
        row.StatusCode = 200;
        row.DurationMs = 1.5;
        return row;
    }

    // Writes all 16 fields. null becomes NULL; true/false become 1/0.
    public static void Insert(string path, LogRow row)
    {
        using SqliteConnection connection = new SqliteConnection(MakeWritableConnectionString(path));
        connection.Open();
        using SqliteCommand insert = connection.CreateCommand();
        insert.CommandText =
            "INSERT INTO RequestLog (Id, TimeUtc, Method, Path, StatusCode, DurationMs, ClientIp, UserAgent, " +
            "Referer, AcceptLanguage, Accept, SecFetchMode, SecFetchDest, VisitorId, VisitorCookieSent, UserId) " +
            "VALUES ($id, $time, $method, $path, $status, $duration, $ip, $userAgent, " +
            "$referer, $acceptLanguage, $accept, $secFetchMode, $secFetchDest, $visitorId, $cookieSent, $userId)";
        insert.Parameters.AddWithValue("$id", row.Id);
        insert.Parameters.AddWithValue("$time", row.TimeUtc);
        insert.Parameters.AddWithValue("$method", row.Method);
        insert.Parameters.AddWithValue("$path", row.Path);
        insert.Parameters.AddWithValue("$status", row.StatusCode);
        insert.Parameters.AddWithValue("$duration", row.DurationMs);
        insert.Parameters.AddWithValue("$ip", TextOrNull(row.ClientIp));
        insert.Parameters.AddWithValue("$userAgent", TextOrNull(row.UserAgent));
        insert.Parameters.AddWithValue("$referer", TextOrNull(row.Referer));
        insert.Parameters.AddWithValue("$acceptLanguage", TextOrNull(row.AcceptLanguage));
        insert.Parameters.AddWithValue("$accept", TextOrNull(row.Accept));
        insert.Parameters.AddWithValue("$secFetchMode", TextOrNull(row.SecFetchMode));
        insert.Parameters.AddWithValue("$secFetchDest", TextOrNull(row.SecFetchDest));
        insert.Parameters.AddWithValue("$visitorId", TextOrNull(row.VisitorId));
        insert.Parameters.AddWithValue("$cookieSent", YesNoOrNull(row.VisitorCookieSent));
        insert.Parameters.AddWithValue("$userId", TextOrNull(row.UserId));
        insert.ExecuteNonQuery();
    }

    private static object TextOrNull(string? value)
    {
        if (value == null)
        {
            return DBNull.Value;
        }
        return value;
    }

    private static object YesNoOrNull(bool? value)
    {
        if (value == null)
        {
            return DBNull.Value;
        }
        if (value == true)
        {
            return 1;
        }
        return 0;
    }
}
