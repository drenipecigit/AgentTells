using AgentTells.Sensor;
using AgentTells.Shop.RequestLogging;
using AgentTells.VisitReport;
using Microsoft.Data.Sqlite;

namespace AgentTells.Tests;

// The visit report reads a log file that the REAL Shop wrote (real middleware, real writer, real table).
// The direction of the references stays: these tests know both the Shop and the visit report;
// the visit report itself never knows the Shop.
public class VisitReportOnShopLogTests : IDisposable
{
    private readonly TestShop _shop;

    public VisitReportOnShopLogTests()
    {
        _shop = new TestShop();
    }

    public void Dispose()
    {
        _shop.Dispose();
    }

    // TestShop gives the connection string; the visit report wants the file path.
    private string LogFilePath()
    {
        SqliteConnectionStringBuilder builder = new SqliteConnectionStringBuilder(_shop.LogConnectionString);
        return builder.DataSource;
    }

    // The test client sends no headers by itself. A real browser sends these (invented but realistic values),
    // so the browser visit must send them too, or a rule about headers would hit it by accident.
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private static async Task BrowserGetPage(HttpClient browser, string path)
    {
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("User-Agent", BrowserUserAgent);
        request.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        request.Headers.TryAddWithoutValidation("Sec-Fetch-Mode", "navigate");
        request.Headers.TryAddWithoutValidation("Sec-Fetch-Dest", "document");
        await TestShop.SendAndFinishAsync(browser, request);
    }

    private static async Task BrowserGetCss(HttpClient browser, string path)
    {
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("User-Agent", BrowserUserAgent);
        request.Headers.TryAddWithoutValidation("Accept", "text/css,*/*;q=0.1");
        request.Headers.TryAddWithoutValidation("Sec-Fetch-Mode", "no-cors");
        request.Headers.TryAddWithoutValidation("Sec-Fetch-Dest", "style");
        await TestShop.SendAndFinishAsync(browser, request);
    }

    // A browser-like client (keeps cookies, browser headers) and a curl-like client (no cookies, its own
    // User-Agent). Every body is read to the end, so the Shop has written its log row (race rule from plan 06).
    private async Task SendBrowserAndCurlRequests()
    {
        using HttpClient browser = _shop.CreateClient();
        await BrowserGetPage(browser, "/");
        await BrowserGetCss(browser, "/css/site.css");
        await BrowserGetPage(browser, "/products/1");

        using HttpClient curl = _shop.CreateClientWithoutCookies();
        for (int i = 0; i < 3; i++)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/");
            request.Headers.TryAddWithoutValidation("User-Agent", "visitreport-curl");
            await TestShop.SendAndFinishAsync(curl, request);
        }
    }

    [Fact]
    public async Task TheReader_GivesTheSameRowsAsTheShopWrote()
    {
        await SendBrowserAndCurlRequests();

        List<RequestLogEntry> written = _shop.ReadLog();
        List<LogRow> read = LogFileReader.ReadAll(LogFilePath());

        Assert.Equal(6, written.Count);
        Assert.Equal(written.Count, read.Count);
        for (int i = 0; i < read.Count; i++)
        {
            RequestLogEntry expected = written[i];
            LogRow actual = read[i];
            Assert.Equal(expected.TimeUtc, actual.TimeUtc);
            Assert.Equal(expected.Method, actual.Method);
            Assert.Equal(expected.Path, actual.Path);
            Assert.Equal(expected.StatusCode, actual.StatusCode);
            Assert.Equal(expected.DurationMs, actual.DurationMs);
            Assert.Equal(expected.ClientIp, actual.ClientIp);
            Assert.Equal(expected.UserAgent, actual.UserAgent);
            Assert.Equal(expected.Referer, actual.Referer);
            Assert.Equal(expected.AcceptLanguage, actual.AcceptLanguage);
            Assert.Equal(expected.Accept, actual.Accept);
            Assert.Equal(expected.SecFetchMode, actual.SecFetchMode);
            Assert.Equal(expected.SecFetchDest, actual.SecFetchDest);
            Assert.Equal(expected.VisitorId, actual.VisitorId);
            Assert.Equal(expected.VisitorCookieSent, actual.VisitorCookieSent);
            Assert.Equal(expected.UserId, actual.UserId);
        }

        // Ids from the Shop's file: strictly increasing.
        for (int i = 1; i < read.Count; i++)
        {
            Assert.True(read[i].Id > read[i - 1].Id, "Id " + read[i].Id + " is not after " + read[i - 1].Id);
        }

        // The Shop really wrote NULL for a header nobody sent, and the reader kept it null (not "").
        Assert.Null(read[0].Referer);
        Assert.Equal("visitreport-curl", read[5].UserAgent);
        // The browser's headers really reached the log.
        Assert.Equal(BrowserUserAgent, read[0].UserAgent);
        Assert.Equal("document", read[0].SecFetchDest);
        Assert.Equal("style", read[1].SecFetchDest);
        Assert.Null(read[5].SecFetchDest);
    }

    [Fact]
    public void TheShopsTable_HasExactlyTheColumnsTheReaderExpects()
    {
        // The Shop creates the table at startup. Creating a client starts the Shop.
        using HttpClient client = _shop.CreateClient();

        List<string> columns = new List<string>();
        using SqliteConnection connection = new SqliteConnection(LogFileReader.MakeConnectionString(LogFilePath()));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info(RequestLog)";
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            columns.Add(reader.GetString(1));
        }

        Assert.Equal(LogFileReader.ExpectedColumns, columns.ToArray());
    }

    [Fact]
    public async Task TheShopsRows_AreGroupedIntoOneBrowserVisitAndOneCurlVisit()
    {
        await SendBrowserAndCurlRequests();

        List<Visit> visits = VisitGrouper.Group(LogFileReader.ReadAll(LogFilePath()));

        Assert.Equal(2, visits.Count);
        // The browser: its first row had no cookie yet, but its id came back, so all 3 rows are one visit.
        Assert.True(visits[0].GroupedByCookie);
        Assert.Equal(3, visits[0].Rows.Count);
        Assert.Equal(false, visits[0].Rows[0].VisitorCookieSent);
        Assert.Equal(true, visits[0].Rows[1].VisitorCookieSent);
        // curl: never sent the cookie back, so its 3 rows are grouped on ClientIp + UserAgent.
        Assert.False(visits[1].GroupedByCookie);
        Assert.Equal("visitreport-curl", visits[1].UserAgent);
        Assert.Equal(3, visits[1].Rows.Count);
    }

    [Fact]
    public async Task TheProgram_PrintsTheShopsLog()
    {
        await SendBrowserAndCurlRequests();
        StringWriter output = new StringWriter();
        StringWriter error = new StringWriter();

        int exitCode = ReportApp.Run(new string[] { LogFilePath() }, output, error);

        Assert.Equal(0, exitCode);
        Assert.StartsWith("Visits: 2 (rows: 6)\n", output.ToString());
        Assert.Equal("", error.ToString());

        // The browser-like client fetched /css/site.css, so the rule does not hit it. curl fetched only pages.
        List<string> lines = new List<string>(output.ToString().Split('\n'));
        List<string> browser = ScoreAndRulesHitOf(lines, "  Grouped by: cookie, ");
        Assert.Equal(new List<string> { "  Score: 0", "  Rules hit: (none)" }, browser);
        List<string> curl = ScoreAndRulesHitOf(lines, "  Grouped by: ClientIp + UserAgent, ");
        // The curl-like client sends no Accept and no Sec-Fetch-*, so the header rule hits too, and its
        // User-Agent "visitreport-curl" contains "curl": 3 + 3 + 2 = 8.
        Assert.Equal(new List<string>
        {
            "  Score: 8",
            "  Rules hit: \"never-loads-css-or-js\", \"tool-like-headers\", \"suspicious-user-agent\"",
        }, curl);

        // Threshold 6: curl (8) is suspicious, the browser (0) is not. The line comes right after "Rules hit".
        Assert.Equal("  Suspicious: no", LineAfterRulesHitOf(lines, "  Grouped by: cookie, "));
        Assert.Equal("  Suspicious: yes", LineAfterRulesHitOf(lines, "  Grouped by: ClientIp + UserAgent, "));
    }

    // Each visit block is: "Grouped by", "Rows", "Score", "Rules hit". Finds the one "Grouped by" line that
    // starts with groupedByStart and returns the Score and Rules hit lines of that visit.
    private static List<string> ScoreAndRulesHitOf(List<string> lines, string groupedByStart)
    {
        int index = -1;
        int found = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].StartsWith(groupedByStart, StringComparison.Ordinal))
            {
                index = i;
                found = found + 1;
            }
        }
        Assert.Equal(1, found);
        List<string> result = new List<string>();
        result.Add(lines[index + 2]);
        result.Add(lines[index + 3]);
        return result;
    }

    // The line after "Rules hit" of the one visit whose "Grouped by" line starts with groupedByStart.
    private static string LineAfterRulesHitOf(List<string> lines, string groupedByStart)
    {
        int index = -1;
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].StartsWith(groupedByStart, StringComparison.Ordinal))
            {
                index = i;
            }
        }
        Assert.True(index >= 0, "No line starts with: " + groupedByStart);
        return lines[index + 4];
    }

    [Fact]
    public async Task AfterReading_TheShopStillWritesToItsLog()
    {
        await SendBrowserAndCurlRequests();
        List<LogRow> before = LogFileReader.ReadAll(LogFilePath());

        // The Shop is still running. If the reader had left the file locked, this row could not be written
        // (the Shop would wait and then log an error instead).
        using HttpClient client = _shop.CreateClientWithoutCookies();
        await TestShop.GetAndFinishAsync(client, "/");

        Assert.Equal(6, before.Count);
        Assert.Equal(7, _shop.ReadLog().Count);
        Assert.Equal(7, LogFileReader.ReadAll(LogFilePath()).Count);
        foreach (string message in _shop.Logs.GetMessages())
        {
            Assert.DoesNotContain("Could not write the request log", message);
        }
    }
}
