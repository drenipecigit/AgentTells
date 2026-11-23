using System.Text;
using AgentTells.Shop.RequestLogging;
using Microsoft.Data.Sqlite;

namespace AgentTells.Tests;

// Reads the request log back in tests. The Shop itself never reads the log; a sensor will later.
public static class RequestLogReader
{
    private const string SelectAllColumns =
        "SELECT TimeUtc, Method, Path, StatusCode, DurationMs, ClientIp, UserAgent, Referer, " +
        "AcceptLanguage, Accept, SecFetchMode, SecFetchDest, VisitorId, VisitorCookieSent, UserId " +
        "FROM RequestLog ORDER BY Id";

    // Returns every row, in the order they were written.
    public static List<RequestLogEntry> ReadAll(string connectionString)
    {
        List<RequestLogEntry> entries = new List<RequestLogEntry>();

        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = SelectAllColumns;

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            RequestLogEntry entry = new RequestLogEntry();
            entry.TimeUtc = reader.GetString(0);
            entry.Method = reader.GetString(1);
            entry.Path = reader.GetString(2);
            entry.StatusCode = reader.GetInt32(3);
            entry.DurationMs = reader.GetDouble(4);
            entry.ClientIp = ReadText(reader, 5);
            entry.UserAgent = ReadText(reader, 6);
            entry.Referer = ReadText(reader, 7);
            entry.AcceptLanguage = ReadText(reader, 8);
            entry.Accept = ReadText(reader, 9);
            entry.SecFetchMode = ReadText(reader, 10);
            entry.SecFetchDest = ReadText(reader, 11);
            entry.VisitorId = ReadText(reader, 12);
            entry.VisitorCookieSent = ReadYesNo(reader, 13);
            entry.UserId = ReadText(reader, 14);
            entries.Add(entry);
        }

        return entries;
    }

    // Every value of every row as one long text, so a test can check that a secret is nowhere in the log.
    public static string ReadAllText(string connectionString)
    {
        StringBuilder text = new StringBuilder();

        using SqliteConnection connection = new SqliteConnection(connectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM RequestLog";

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            for (int column = 0; column < reader.FieldCount; column++)
            {
                if (!reader.IsDBNull(column))
                {
                    text.Append(Convert.ToString(reader.GetValue(column)));
                }
                text.Append('|');
            }
            text.Append('\n');
        }

        return text.ToString();
    }

    private static string? ReadText(SqliteDataReader reader, int column)
    {
        if (reader.IsDBNull(column))
        {
            return null;
        }
        return reader.GetString(column);
    }

    // The column holds 1, 0 or NULL. Anything else means the format is broken, so we throw.
    private static bool? ReadYesNo(SqliteDataReader reader, int column)
    {
        if (reader.IsDBNull(column))
        {
            return null;
        }

        long value = reader.GetInt64(column);
        if (value == 1)
        {
            return true;
        }
        if (value == 0)
        {
            return false;
        }
        throw new InvalidOperationException("VisitorCookieSent must be 0, 1 or NULL, but was " + value);
    }
}
