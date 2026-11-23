using Microsoft.Data.Sqlite;

namespace AgentTells.Shop.RequestLogging;

// Writes one row per request to the request log. Only writes, never reads.
public class RequestLogWriter
{
    private readonly string _connectionString;

    public RequestLogWriter(string connectionString)
    {
        _connectionString = connectionString;
    }

    // Opens a new connection for every row, like the repositories do. Every value is a parameter,
    // so text from the client (a path, a User-Agent) can never become part of the SQL.
    public void Write(RequestLogEntry entry)
    {
        using SqliteConnection connection = new SqliteConnection(_connectionString);
        connection.Open();
        using SqliteCommand insert = connection.CreateCommand();
        insert.CommandText =
            "INSERT INTO RequestLog (TimeUtc, Method, Path, StatusCode, DurationMs, ClientIp, UserAgent, " +
            "Referer, AcceptLanguage, Accept, SecFetchMode, SecFetchDest, VisitorId, VisitorCookieSent, UserId) " +
            "VALUES ($time, $method, $path, $status, $duration, $ip, $userAgent, " +
            "$referer, $acceptLanguage, $accept, $secFetchMode, $secFetchDest, $visitorId, $cookieSent, $userId)";

        insert.Parameters.AddWithValue("$time", entry.TimeUtc);
        insert.Parameters.AddWithValue("$method", entry.Method);
        insert.Parameters.AddWithValue("$path", entry.Path);
        insert.Parameters.AddWithValue("$status", entry.StatusCode);
        insert.Parameters.AddWithValue("$duration", entry.DurationMs);
        insert.Parameters.AddWithValue("$ip", TextOrNull(entry.ClientIp));
        insert.Parameters.AddWithValue("$userAgent", TextOrNull(entry.UserAgent));
        insert.Parameters.AddWithValue("$referer", TextOrNull(entry.Referer));
        insert.Parameters.AddWithValue("$acceptLanguage", TextOrNull(entry.AcceptLanguage));
        insert.Parameters.AddWithValue("$accept", TextOrNull(entry.Accept));
        insert.Parameters.AddWithValue("$secFetchMode", TextOrNull(entry.SecFetchMode));
        insert.Parameters.AddWithValue("$secFetchDest", TextOrNull(entry.SecFetchDest));
        insert.Parameters.AddWithValue("$visitorId", TextOrNull(entry.VisitorId));
        insert.Parameters.AddWithValue("$cookieSent", YesNoOrNull(entry.VisitorCookieSent));
        insert.Parameters.AddWithValue("$userId", TextOrNull(entry.UserId));
        insert.ExecuteNonQuery();
    }

    // A C# null must be sent as DBNull.Value, which SQLite stores as NULL.
    private static object TextOrNull(string? value)
    {
        if (value == null)
        {
            return DBNull.Value;
        }
        return value;
    }

    // true -> 1, false -> 0, null -> NULL.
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
