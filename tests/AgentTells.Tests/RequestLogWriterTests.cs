using AgentTells.Shop.RequestLogging;
using Microsoft.Data.Sqlite;

namespace AgentTells.Tests;

public class RequestLogWriterTests : IDisposable
{
    private readonly TestDatabase _database;
    private readonly RequestLogWriter _writer;

    public RequestLogWriterTests()
    {
        _database = new TestDatabase("requestlog-test-");
        RequestLogDatabase.EnsureCreated(_database.ConnectionString);
        _writer = new RequestLogWriter(_database.ConnectionString);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    private static RequestLogEntry MakeFullEntry()
    {
        RequestLogEntry entry = new RequestLogEntry();
        entry.TimeUtc = "2026-11-23T14:05:09.123Z";
        entry.Method = "POST";
        entry.Path = "/login";
        entry.StatusCode = 302;
        entry.DurationMs = 3.42;
        entry.ClientIp = "127.0.0.1";
        entry.UserAgent = "Test-Agent/1.0";
        entry.Referer = "http://127.0.0.1/login";
        entry.AcceptLanguage = "sv-SE,sv;q=0.9";
        entry.Accept = "text/html,application/xhtml+xml";
        entry.SecFetchMode = "navigate";
        entry.SecFetchDest = "document";
        entry.VisitorId = "0123456789abcdef0123456789abcdef";
        entry.VisitorCookieSent = true;
        entry.UserId = "2";
        return entry;
    }

    private static RequestLogEntry MakeMinimalEntry()
    {
        RequestLogEntry entry = new RequestLogEntry();
        entry.TimeUtc = "2026-11-23T14:05:09.123Z";
        entry.Method = "GET";
        entry.Path = "/";
        entry.StatusCode = 200;
        entry.DurationMs = 0.5;
        return entry;
    }

    [Fact]
    public void Write_StoresEveryField()
    {
        _writer.Write(MakeFullEntry());

        List<RequestLogEntry> rows = RequestLogReader.ReadAll(_database.ConnectionString);
        Assert.Single(rows);
        RequestLogEntry row = rows[0];
        Assert.Equal("2026-11-23T14:05:09.123Z", row.TimeUtc);
        Assert.Equal("POST", row.Method);
        Assert.Equal("/login", row.Path);
        Assert.Equal(302, row.StatusCode);
        Assert.Equal(3.42, row.DurationMs);
        Assert.Equal("127.0.0.1", row.ClientIp);
        Assert.Equal("Test-Agent/1.0", row.UserAgent);
        Assert.Equal("http://127.0.0.1/login", row.Referer);
        Assert.Equal("sv-SE,sv;q=0.9", row.AcceptLanguage);
        Assert.Equal("text/html,application/xhtml+xml", row.Accept);
        Assert.Equal("navigate", row.SecFetchMode);
        Assert.Equal("document", row.SecFetchDest);
        Assert.Equal("0123456789abcdef0123456789abcdef", row.VisitorId);
        Assert.True(row.VisitorCookieSent);
        Assert.Equal("2", row.UserId);
    }

    [Fact]
    public void Write_StoresVisitorCookieNotSent_AsZero()
    {
        RequestLogEntry entry = MakeFullEntry();
        entry.VisitorCookieSent = false;

        _writer.Write(entry);

        Assert.False(RequestLogReader.ReadAll(_database.ConnectionString)[0].VisitorCookieSent);
    }

    // Missing values must stay NULL, not "", so "never sent" and "sent empty" stay different.
    [Fact]
    public void Write_KeepsMissingValuesAsNull()
    {
        _writer.Write(MakeMinimalEntry());

        using SqliteConnection connection = new SqliteConnection(_database.ConnectionString);
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM RequestLog WHERE ClientIp IS NULL AND UserAgent IS NULL AND Referer IS NULL " +
            "AND AcceptLanguage IS NULL AND Accept IS NULL AND SecFetchMode IS NULL AND SecFetchDest IS NULL " +
            "AND VisitorId IS NULL AND VisitorCookieSent IS NULL AND UserId IS NULL";
        long count = Convert.ToInt64(command.ExecuteScalar());
        Assert.Equal(1, count);
    }

    [Fact]
    public void Write_KeepsEmptyText_AsEmptyText()
    {
        RequestLogEntry entry = MakeMinimalEntry();
        entry.Referer = "";

        _writer.Write(entry);

        Assert.Equal("", RequestLogReader.ReadAll(_database.ConnectionString)[0].Referer);
    }

    // Parameters keep the values apart from the SQL text, so SQL in a value is just text.
    [Fact]
    public void Write_StoresSqlInAValue_AsPlainText()
    {
        RequestLogEntry entry = MakeMinimalEntry();
        entry.Path = "/x'); DROP TABLE RequestLog;--";
        entry.UserAgent = "it's \"quoted\"";

        _writer.Write(entry);
        _writer.Write(MakeMinimalEntry());

        List<RequestLogEntry> rows = RequestLogReader.ReadAll(_database.ConnectionString);
        Assert.Equal(2, rows.Count);
        Assert.Equal("/x'); DROP TABLE RequestLog;--", rows[0].Path);
        Assert.Equal("it's \"quoted\"", rows[0].UserAgent);
    }

    // The three NOT NULL text columns start as "" (never null), so a forgotten value can't crash the insert.
    [Fact]
    public void NewEntry_StartsWithEmptyText_NotNull()
    {
        RequestLogEntry entry = new RequestLogEntry();

        Assert.Equal("", entry.TimeUtc);
        Assert.Equal("", entry.Method);
        Assert.Equal("", entry.Path);
    }

    [Fact]
    public void Write_KeepsTheOrderOfWriting()
    {
        RequestLogEntry first = MakeMinimalEntry();
        first.Path = "/one";
        RequestLogEntry second = MakeMinimalEntry();
        second.Path = "/two";

        _writer.Write(first);
        _writer.Write(second);

        List<RequestLogEntry> rows = RequestLogReader.ReadAll(_database.ConnectionString);
        Assert.Equal("/one", rows[0].Path);
        Assert.Equal("/two", rows[1].Path);
    }
}
