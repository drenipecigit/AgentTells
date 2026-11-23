using System.Security.Cryptography;
using AgentTells.Sensor;
using Microsoft.Data.Sqlite;

namespace AgentTells.VisitReport.Tests;

public class LogFileReaderTests : IDisposable
{
    private readonly TestFolder _folder = new TestFolder();

    public void Dispose()
    {
        _folder.Dispose();
    }

    private string MakeRealLogFile()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);
        return path;
    }

    private static string HashOf(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    [Fact]
    public void EmptyTable_GivesNoRows()
    {
        string path = MakeRealLogFile();

        List<LogRow> rows = LogFileReader.ReadAll(path);

        Assert.Empty(rows);
    }

    [Fact]
    public void TwoRows_EverySixteenFieldsComeBack()
    {
        string path = MakeRealLogFile();
        LogRow first = new LogRow();
        first.Id = 1;
        first.TimeUtc = "2026-11-23T14:05:09.123Z";
        first.Method = "GET";
        first.Path = "/css/site.css";
        first.StatusCode = 200;
        first.DurationMs = 3.25;
        first.ClientIp = "127.0.0.1";
        first.UserAgent = "test-browser/1.0";
        first.Referer = "http://127.0.0.1/";
        first.AcceptLanguage = "sv-SE";
        first.Accept = "text/css";
        first.SecFetchMode = "no-cors";
        first.SecFetchDest = "style";
        first.VisitorId = "0123456789abcdef0123456789abcdef";
        first.VisitorCookieSent = true;
        first.UserId = "1";
        TestLogFile.Insert(path, first);
        LogRow second = TestLogFile.MakeRow(2);
        second.Method = "POST";
        second.Path = "/login";
        second.StatusCode = 400;
        second.DurationMs = 0.5;
        TestLogFile.Insert(path, second);

        List<LogRow> rows = LogFileReader.ReadAll(path);

        Assert.Equal(2, rows.Count);
        LogRow row = rows[0];
        Assert.Equal(1, row.Id);
        Assert.Equal("2026-11-23T14:05:09.123Z", row.TimeUtc);
        Assert.Equal("GET", row.Method);
        Assert.Equal("/css/site.css", row.Path);
        Assert.Equal(200, row.StatusCode);
        Assert.Equal(3.25, row.DurationMs);
        Assert.Equal("127.0.0.1", row.ClientIp);
        Assert.Equal("test-browser/1.0", row.UserAgent);
        Assert.Equal("http://127.0.0.1/", row.Referer);
        Assert.Equal("sv-SE", row.AcceptLanguage);
        Assert.Equal("text/css", row.Accept);
        Assert.Equal("no-cors", row.SecFetchMode);
        Assert.Equal("style", row.SecFetchDest);
        Assert.Equal("0123456789abcdef0123456789abcdef", row.VisitorId);
        Assert.Equal(true, row.VisitorCookieSent);
        Assert.Equal("1", row.UserId);

        Assert.Equal(2, rows[1].Id);
        Assert.Equal("POST", rows[1].Method);
        Assert.Equal("/login", rows[1].Path);
        Assert.Equal(400, rows[1].StatusCode);
        Assert.Equal(0.5, rows[1].DurationMs);
    }

    [Fact]
    public void NullAndEmpty_StayApart_InEveryNullableTextField()
    {
        string path = MakeRealLogFile();
        LogRow nulls = TestLogFile.MakeRow(1);
        TestLogFile.Insert(path, nulls);
        LogRow empties = TestLogFile.MakeRow(2);
        empties.ClientIp = "";
        empties.UserAgent = "";
        empties.Referer = "";
        empties.AcceptLanguage = "";
        empties.Accept = "";
        empties.SecFetchMode = "";
        empties.SecFetchDest = "";
        empties.VisitorId = "";
        empties.UserId = "";
        TestLogFile.Insert(path, empties);

        List<LogRow> rows = LogFileReader.ReadAll(path);

        Assert.Equal(2, rows.Count);
        LogRow a = rows[0];
        Assert.Null(a.ClientIp);
        Assert.Null(a.UserAgent);
        Assert.Null(a.Referer);
        Assert.Null(a.AcceptLanguage);
        Assert.Null(a.Accept);
        Assert.Null(a.SecFetchMode);
        Assert.Null(a.SecFetchDest);
        Assert.Null(a.VisitorId);
        Assert.Null(a.UserId);
        LogRow b = rows[1];
        Assert.Equal("", b.ClientIp);
        Assert.Equal("", b.UserAgent);
        Assert.Equal("", b.Referer);
        Assert.Equal("", b.AcceptLanguage);
        Assert.Equal("", b.Accept);
        Assert.Equal("", b.SecFetchMode);
        Assert.Equal("", b.SecFetchDest);
        Assert.Equal("", b.VisitorId);
        Assert.Equal("", b.UserId);
    }

    [Fact]
    public void VisitorCookieSent_OneZeroNull_BecomeTrueFalseNull()
    {
        string path = MakeRealLogFile();
        LogRow yes = TestLogFile.MakeRow(1);
        yes.VisitorCookieSent = true;
        TestLogFile.Insert(path, yes);
        LogRow no = TestLogFile.MakeRow(2);
        no.VisitorCookieSent = false;
        TestLogFile.Insert(path, no);
        LogRow unknown = TestLogFile.MakeRow(3);
        unknown.VisitorCookieSent = null;
        TestLogFile.Insert(path, unknown);

        List<LogRow> rows = LogFileReader.ReadAll(path);

        Assert.Equal(3, rows.Count);
        Assert.Equal(true, rows[0].VisitorCookieSent);
        Assert.Equal(false, rows[1].VisitorCookieSent);
        Assert.Null(rows[2].VisitorCookieSent);
    }

    [Fact]
    public void VisitorCookieSent_Two_IsAnError()
    {
        string path = MakeRealLogFile();
        TestLogFile.Insert(path, TestLogFile.MakeRow(7));
        TestLogFile.Execute(path, "UPDATE RequestLog SET VisitorCookieSent = 2");

        LogFileException error = Assert.Throws<LogFileException>(() => LogFileReader.ReadAll(path));

        Assert.Equal("Row with Id 7: column VisitorCookieSent must be 0, 1 or NULL, but was 2.", error.Message);
    }

    [Fact]
    public void Rows_ComeBackSortedById_EvenWhenStoredOutOfOrder()
    {
        // No primary key, so the file really keeps the order 3, 1, 2 and only ORDER BY can sort it.
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateTable(path, TestLogFile.LooseColumns);
        TestLogFile.Insert(path, TestLogFile.MakeRow(3));
        TestLogFile.Insert(path, TestLogFile.MakeRow(1));
        TestLogFile.Insert(path, TestLogFile.MakeRow(2));

        List<LogRow> rows = LogFileReader.ReadAll(path);

        Assert.Equal(3, rows.Count);
        Assert.Equal(1, rows[0].Id);
        Assert.Equal(2, rows[1].Id);
        Assert.Equal(3, rows[2].Id);
    }

    [Fact]
    public void MissingFile_IsAClearError_AndNoFileIsCreated()
    {
        string path = _folder.PathOf("does-not-exist.db");

        LogFileException error = Assert.Throws<LogFileException>(() => LogFileReader.ReadAll(path));

        Assert.Contains("does not exist", error.Message);
        Assert.False(File.Exists(path));
        Assert.Empty(_folder.FileNames());
    }

    [Fact]
    public void FileWithoutTheTable_IsAClearError()
    {
        string path = _folder.PathOf("other.db");
        TestLogFile.Execute(path, "CREATE TABLE Something (Id INTEGER)");

        LogFileException error = Assert.Throws<LogFileException>(() => LogFileReader.ReadAll(path));

        Assert.Contains("no RequestLog table", error.Message);
    }

    [Theory]
    [InlineData("Id")]
    [InlineData("TimeUtc")]
    [InlineData("Method")]
    [InlineData("Path")]
    [InlineData("StatusCode")]
    [InlineData("DurationMs")]
    [InlineData("ClientIp")]
    [InlineData("UserAgent")]
    [InlineData("Referer")]
    [InlineData("AcceptLanguage")]
    [InlineData("Accept")]
    [InlineData("SecFetchMode")]
    [InlineData("SecFetchDest")]
    [InlineData("VisitorId")]
    [InlineData("VisitorCookieSent")]
    [InlineData("UserId")]
    public void MissingColumn_IsAClearError_NamingTheColumn(string missing)
    {
        string path = _folder.PathOf("requestlog.db");
        List<string> columns = new List<string>();
        foreach (string column in TestLogFile.LooseColumns)
        {
            if (!column.StartsWith(missing + " ", StringComparison.Ordinal))
            {
                columns.Add(column);
            }
        }
        Assert.Equal(15, columns.Count);
        TestLogFile.CreateTable(path, columns.ToArray());

        LogFileException error = Assert.Throws<LogFileException>(() => LogFileReader.ReadAll(path));

        Assert.Equal("The RequestLog table has no column " + missing + ".", error.Message);
    }

    [Fact]
    public void ExtraColumn_IsIgnored()
    {
        string path = _folder.PathOf("requestlog.db");
        List<string> columns = new List<string>(TestLogFile.RealColumns);
        columns.Add("SomethingNew TEXT");
        TestLogFile.CreateTable(path, columns.ToArray());
        TestLogFile.Insert(path, TestLogFile.MakeRow(1));

        List<LogRow> rows = LogFileReader.ReadAll(path);

        Assert.Single(rows);
    }

    [Fact]
    public void TextFileThatIsNotADatabase_IsAClearError()
    {
        string path = _folder.PathOf("notes.db");
        File.WriteAllText(path, "this is not a database, just some text that is long enough to have a header");

        LogFileException error = Assert.Throws<LogFileException>(() => LogFileReader.ReadAll(path));

        // Our own start, then SQLite's reason (for example "file is not a database").
        Assert.StartsWith("The file could not be read: SQLite Error", error.Message);
        Assert.IsType<SqliteException>(error.InnerException);
    }

    [Theory]
    [InlineData("Id")]
    [InlineData("TimeUtc")]
    [InlineData("Method")]
    [InlineData("Path")]
    [InlineData("StatusCode")]
    [InlineData("DurationMs")]
    public void NullInANotNullColumn_IsAClearError_NamingTheColumn(string column)
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateTable(path, TestLogFile.LooseColumns);
        TestLogFile.Insert(path, TestLogFile.MakeRow(5));
        // column is one of the fixed names above, written in this test.
        TestLogFile.Execute(path, "UPDATE RequestLog SET " + column + " = NULL");

        LogFileException error = Assert.Throws<LogFileException>(() => LogFileReader.ReadAll(path));

        Assert.Contains("column " + column + " is NULL", error.Message);
    }

    [Fact]
    public void NullInMethod_NamesTheRowId()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateTable(path, TestLogFile.LooseColumns);
        TestLogFile.Insert(path, TestLogFile.MakeRow(42));
        TestLogFile.Execute(path, "UPDATE RequestLog SET Method = NULL");

        LogFileException error = Assert.Throws<LogFileException>(() => LogFileReader.ReadAll(path));

        Assert.Equal("Row with Id 42: column Method is NULL.", error.Message);
    }

    [Fact]
    public void Reading_DoesNotChangeTheFile_OrAddFiles()
    {
        string path = MakeRealLogFile();
        TestLogFile.Insert(path, TestLogFile.MakeRow(1));
        string hashBefore = HashOf(path);
        DateTime writeTimeBefore = File.GetLastWriteTimeUtc(path);
        List<string> filesBefore = _folder.FileNames();

        List<LogRow> rows = LogFileReader.ReadAll(path);

        Assert.Single(rows);
        Assert.Equal(hashBefore, HashOf(path));
        Assert.Equal(writeTimeBefore, File.GetLastWriteTimeUtc(path));
        Assert.Equal(filesBefore, _folder.FileNames());
    }

    [Fact]
    public void AfterReading_TheFileIsClosed_AndCanBeDeleted()
    {
        string path = MakeRealLogFile();
        TestLogFile.Insert(path, TestLogFile.MakeRow(1));

        List<LogRow> rows = LogFileReader.ReadAll(path);
        File.Delete(path);

        Assert.Single(rows);
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void TheReadersConnection_RefusesToWrite()
    {
        string path = MakeRealLogFile();

        using SqliteConnection connection = new SqliteConnection(LogFileReader.MakeConnectionString(path));
        connection.Open();
        using SqliteCommand insert = connection.CreateCommand();
        insert.CommandText =
            "INSERT INTO RequestLog (TimeUtc, Method, Path, StatusCode, DurationMs) VALUES ('t', 'GET', '/', 200, 1)";
        SqliteException error = Assert.Throws<SqliteException>(() => insert.ExecuteNonQuery());

        // 8 = SQLITE_READONLY: "attempt to write a readonly database".
        Assert.Equal(8, error.SqliteErrorCode);
    }

    [Fact]
    public void ExpectedColumns_AreTheSixteenOfTheFormat()
    {
        string[] expected =
        {
            "Id", "TimeUtc", "Method", "Path", "StatusCode", "DurationMs", "ClientIp", "UserAgent", "Referer",
            "AcceptLanguage", "Accept", "SecFetchMode", "SecFetchDest", "VisitorId", "VisitorCookieSent", "UserId",
        };

        Assert.Equal(expected, LogFileReader.ExpectedColumns);
    }
}
