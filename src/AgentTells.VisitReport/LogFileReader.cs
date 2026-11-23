using System.Globalization;
using AgentTells.Sensor;
using Microsoft.Data.Sqlite;

namespace AgentTells.VisitReport;

// Reads every row of a request log file into LogRow objects, sorted by Id.
//
// Read-only, on purpose and in two layers:
// - File.Exists first, so a missing file gives a clear message.
// - The connection itself is opened in read-only mode, so SQLite refuses every write and never creates
//   a file, even if the first check is removed or wrong.
// No connection pool, so the file is really closed when we are done and the Shop can keep writing to it.
//
// Every text value in the file came from a client (or from someone who edited the file), so the reader
// trusts nothing: it checks the columns and the not-null values itself.
public static class LogFileReader
{
    // The 16 columns of the log format, in the order they are read below.
    public static readonly string[] ExpectedColumns =
    {
        "Id",
        "TimeUtc",
        "Method",
        "Path",
        "StatusCode",
        "DurationMs",
        "ClientIp",
        "UserAgent",
        "Referer",
        "AcceptLanguage",
        "Accept",
        "SecFetchMode",
        "SecFetchDest",
        "VisitorId",
        "VisitorCookieSent",
        "UserId",
    };

    // The builder escapes the path, so a ";" in it cannot add extra connection-string options.
    public static string MakeConnectionString(string path)
    {
        SqliteConnectionStringBuilder builder = new SqliteConnectionStringBuilder();
        builder.DataSource = path;
        builder.Mode = SqliteOpenMode.ReadOnly;
        builder.Pooling = false;
        return builder.ToString();
    }

    public static List<LogRow> ReadAll(string path)
    {
        if (!File.Exists(path))
        {
            throw new LogFileException("The file does not exist.");
        }

        try
        {
            // One connection, opened as late and closed as early as possible: while we read, SQLite holds a
            // shared lock and a Shop write has to wait. Grouping and printing happen after this, with the
            // file closed.
            using SqliteConnection connection = new SqliteConnection(MakeConnectionString(path));
            connection.Open();
            CheckColumns(connection);
            return ReadRows(connection);
        }
        catch (SqliteException exception)
        {
            // For example "file is not a database".
            throw new LogFileException("The file could not be read: " + exception.Message, exception);
        }
    }

    private static void CheckColumns(SqliteConnection connection)
    {
        List<string> foundColumns = new List<string>();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(RequestLog)";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            // Column 1 of table_info is the column's name.
            foundColumns.Add(reader.GetString(1));
        }

        // table_info gives no rows when the table does not exist.
        if (foundColumns.Count == 0)
        {
            throw new LogFileException("The file has no RequestLog table.");
        }

        // Extra columns are allowed (a newer format), missing ones are not.
        foreach (string expected in ExpectedColumns)
        {
            if (!foundColumns.Contains(expected))
            {
                throw new LogFileException("The RequestLog table has no column " + expected + ".");
            }
        }
    }

    private static List<LogRow> ReadRows(SqliteConnection connection)
    {
        List<LogRow> rows = new List<LogRow>();

        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "SELECT Id, TimeUtc, Method, Path, StatusCode, DurationMs, ClientIp, UserAgent, Referer, " +
            "AcceptLanguage, Accept, SecFetchMode, SecFetchDest, VisitorId, VisitorCookieSent, UserId " +
            "FROM RequestLog ORDER BY Id";

        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (reader.IsDBNull(0))
            {
                throw new LogFileException("A row has no Id: column Id is NULL.");
            }

            LogRow row = new LogRow();
            row.Id = reader.GetInt64(0);
            // Used at the start of every error message about this row.
            string rowName = "Row with Id " + row.Id.ToString(CultureInfo.InvariantCulture);

            row.TimeUtc = ReadNotNullText(reader, 1, rowName);
            row.Method = ReadNotNullText(reader, 2, rowName);
            row.Path = ReadNotNullText(reader, 3, rowName);
            ThrowIfNull(reader, 4, rowName);
            row.StatusCode = reader.GetInt32(4);
            ThrowIfNull(reader, 5, rowName);
            row.DurationMs = reader.GetDouble(5);
            row.ClientIp = ReadText(reader, 6);
            row.UserAgent = ReadText(reader, 7);
            row.Referer = ReadText(reader, 8);
            row.AcceptLanguage = ReadText(reader, 9);
            row.Accept = ReadText(reader, 10);
            row.SecFetchMode = ReadText(reader, 11);
            row.SecFetchDest = ReadText(reader, 12);
            row.VisitorId = ReadText(reader, 13);
            row.VisitorCookieSent = ReadYesNo(reader, 14, rowName);
            row.UserId = ReadText(reader, 15);
            rows.Add(row);
        }

        return rows;
    }

    private static void ThrowIfNull(SqliteDataReader reader, int column, string rowName)
    {
        if (reader.IsDBNull(column))
        {
            throw new LogFileException(rowName + ": column " + ExpectedColumns[column] + " is NULL.");
        }
    }

    private static string ReadNotNullText(SqliteDataReader reader, int column, string rowName)
    {
        ThrowIfNull(reader, column, rowName);
        return reader.GetString(column);
    }

    // NULL stays null and "" stays "". They mean different things (not sent / sent empty).
    private static string? ReadText(SqliteDataReader reader, int column)
    {
        if (reader.IsDBNull(column))
        {
            return null;
        }
        return reader.GetString(column);
    }

    // The column holds 1, 0 or NULL. Anything else means the file is broken, so we stop.
    private static bool? ReadYesNo(SqliteDataReader reader, int column, string rowName)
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
        throw new LogFileException(rowName + ": column " + ExpectedColumns[column] + " must be 0, 1 or NULL, but was "
            + value.ToString(CultureInfo.InvariantCulture) + ".");
    }
}
