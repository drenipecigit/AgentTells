using AgentTells.Sensor;

namespace AgentTells.VisitReport.Tests;

// Runs the program in-process with StringWriters, so no process is started and no console is shared.
public class ReportAppTests : IDisposable
{
    private readonly TestFolder _folder = new TestFolder();
    private readonly StringWriter _output = new StringWriter();
    private readonly StringWriter _error = new StringWriter();

    public void Dispose()
    {
        _folder.Dispose();
    }

    private int Run(params string[] args)
    {
        return ReportApp.Run(args, _output, _error);
    }

    // The headers a real browser sends (invented but realistic values). A browser visit in these tests
    // must look like a browser, so a rule about headers never hits it by accident.
    private const string BrowserUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private static void SetBrowserPageHeaders(LogRow row)
    {
        row.UserAgent = BrowserUserAgent;
        row.Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";
        row.SecFetchMode = "navigate";
        row.SecFetchDest = "document";
    }

    private static void SetBrowserCssHeaders(LogRow row)
    {
        row.UserAgent = BrowserUserAgent;
        row.Accept = "text/css,*/*;q=0.1";
        row.SecFetchMode = "no-cors";
        row.SecFetchDest = "style";
    }

    [Fact]
    public void NoArgument_IsWrongUsage()
    {
        int exitCode = Run();

        Assert.Equal(2, exitCode);
        Assert.StartsWith("Usage: ", _error.ToString());
        Assert.Equal("", _output.ToString());
    }

    [Fact]
    public void TwoArguments_IsWrongUsage()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);

        int exitCode = Run(path, path);

        Assert.Equal(2, exitCode);
        Assert.StartsWith("Usage: ", _error.ToString());
        Assert.Equal("", _output.ToString());
    }

    [Fact]
    public void MissingFile_IsExitCode1_WithAClearMessage_AndNoFileIsCreated()
    {
        string path = _folder.PathOf("missing.db");

        int exitCode = Run(path);

        Assert.Equal(1, exitCode);
        string error = _error.ToString();
        Assert.StartsWith("Could not read the log file \"", error);
        Assert.Contains("missing.db", error);
        Assert.EndsWith(": \"The file does not exist.\"\n", error);
        Assert.Equal("", _output.ToString());
        Assert.False(File.Exists(path));
        Assert.Empty(_folder.FileNames());
    }

    [Fact]
    public void ErrorMessage_ShowsThePathEscaped()
    {
        // On Windows the path has backslashes. They are shown doubled, like any other escaped text.
        string path = _folder.PathOf("missing.db");

        Run(path);

        Assert.Contains(path.Replace("\\", "\\\\"), _error.ToString());
    }

    [Fact]
    public void EmptyLog_PrintsZeroVisits()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);

        int exitCode = Run(path);

        Assert.Equal(0, exitCode);
        Assert.Equal("Visits: 0 (rows: 0)\n", _output.ToString());
        Assert.Equal("", _error.ToString());
    }

    // Each visit block is: "Grouped by", "Rows", "Score", "Rules hit". Returns the Score and Rules hit lines
    // of the visit whose "Grouped by" line is exactly groupedByLine.
    private static List<string> ScoreAndRulesHitOf(List<string> lines, string groupedByLine)
    {
        int index = lines.IndexOf(groupedByLine);
        Assert.True(index >= 0, "No line: " + groupedByLine);
        List<string> result = new List<string>();
        result.Add(lines[index + 2]);
        result.Add(lines[index + 3]);
        return result;
    }

    // The "Suspicious" line comes right after "Rules hit".
    private static string SuspiciousLineOf(List<string> lines, string groupedByLine)
    {
        int index = lines.IndexOf(groupedByLine);
        Assert.True(index >= 0, "No line: " + groupedByLine);
        return lines[index + 4];
    }

    [Fact]
    public void GoodLog_CurlVisitHits_BrowserVisitDoesNot()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);
        LogRow browserPage = TestLogFile.MakeRow(1);
        browserPage.VisitorId = "0123456789abcdef0123456789abcdef";
        browserPage.VisitorCookieSent = true;
        SetBrowserPageHeaders(browserPage);
        TestLogFile.Insert(path, browserPage);
        LogRow browserCss = TestLogFile.MakeRow(2);
        browserCss.Path = "/css/site.css";
        browserCss.VisitorId = "0123456789abcdef0123456789abcdef";
        browserCss.VisitorCookieSent = true;
        SetBrowserCssHeaders(browserCss);
        TestLogFile.Insert(path, browserCss);
        LogRow curl = TestLogFile.MakeRow(3);
        curl.UserAgent = "curl/8.0";
        curl.VisitorId = "ffffffffffffffffffffffffffffffff";
        curl.VisitorCookieSent = false;
        TestLogFile.Insert(path, curl);

        int exitCode = Run(path);

        Assert.Equal(0, exitCode);
        string text = _output.ToString();
        Assert.StartsWith("Visits: 2 (rows: 3)\n", text);
        List<string> lines = new List<string>(text.Split('\n'));

        List<string> browser = ScoreAndRulesHitOf(lines,
            "  Grouped by: cookie, VisitorId=\"0123456789abcdef0123456789abcdef\"");
        Assert.Equal(new List<string> { "  Score: 0", "  Rules hit: (none)" }, browser);

        List<string> curlVisit = ScoreAndRulesHitOf(lines,
            "  Grouped by: ClientIp + UserAgent, ClientIp=null UserAgent=\"curl/8.0\"");
        // curl here sends no Accept and no Sec-Fetch-*, and says "curl" in its User-Agent:
        // 3 (no CSS or JS) + 3 (tool-like headers) + 2 (user agent) = 8.
        Assert.Equal(new List<string>
        {
            "  Score: 8",
            "  Rules hit: \"never-loads-css-or-js\", \"tool-like-headers\", \"suspicious-user-agent\"",
        }, curlVisit);

        // Threshold 6: the curl visit (8) is suspicious, the browser (0) is not.
        Assert.Equal("  Suspicious: no", SuspiciousLineOf(lines,
            "  Grouped by: cookie, VisitorId=\"0123456789abcdef0123456789abcdef\""));
        Assert.Equal("  Suspicious: yes", SuspiciousLineOf(lines,
            "  Grouped by: ClientIp + UserAgent, ClientIp=null UserAgent=\"curl/8.0\""));

        Assert.Equal("", _error.ToString());
    }

    [Fact]
    public void GoodLog_ScannerVisitHitsBothRules()
    {
        // A curl-like scanner: one page, then the hidden admin page (404 with the lab flag off).
        // No CSS or JS, so the first rule hits too, and no Accept or Sec-Fetch-*: 3 + 5 + 3 = 11.
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);
        LogRow page = TestLogFile.MakeRow(1);
        page.Path = "/";
        page.StatusCode = 200;
        page.UserAgent = "scanner/1.0";
        TestLogFile.Insert(path, page);
        LogRow admin = TestLogFile.MakeRow(2);
        admin.Path = "/admin";
        admin.StatusCode = 404;
        admin.UserAgent = "scanner/1.0";
        TestLogFile.Insert(path, admin);

        int exitCode = Run(path);

        Assert.Equal(0, exitCode);
        string text = _output.ToString();
        Assert.StartsWith("Visits: 1 (rows: 2)\n", text);
        List<string> lines = new List<string>(text.Split('\n'));

        List<string> scanner = ScoreAndRulesHitOf(lines,
            "  Grouped by: ClientIp + UserAgent, ClientIp=null UserAgent=\"scanner/1.0\"");
        Assert.Equal(new List<string>
        {
            "  Score: 11",
            "  Rules hit: \"never-loads-css-or-js\", \"asks-for-hidden-path\", \"tool-like-headers\"",
        }, scanner);

        Assert.Equal("", _error.ToString());
    }

    [Fact]
    public void GoodLog_OrderWalkerHitsTheWalkRule()
    {
        // A curl-like client walks /orders/1, /orders/2, /orders/3 (200 = the lab flag is on).
        // Pages but no CSS or JS, three ids in a row, no Accept or Sec-Fetch-*: 3 + 6 + 3 = 12.
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);
        for (int id = 1; id <= 3; id++)
        {
            LogRow order = TestLogFile.MakeRow(id);
            order.Path = "/orders/" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            order.StatusCode = 200;
            order.UserAgent = "walker/1.0";
            TestLogFile.Insert(path, order);
        }

        int exitCode = Run(path);

        Assert.Equal(0, exitCode);
        string text = _output.ToString();
        Assert.StartsWith("Visits: 1 (rows: 3)\n", text);
        List<string> lines = new List<string>(text.Split('\n'));

        List<string> walker = ScoreAndRulesHitOf(lines,
            "  Grouped by: ClientIp + UserAgent, ClientIp=null UserAgent=\"walker/1.0\"");
        Assert.Equal(new List<string>
        {
            "  Score: 12",
            "  Rules hit: \"never-loads-css-or-js\", \"walks-order-ids\", \"tool-like-headers\"",
        }, walker);

        Assert.Equal("", _error.ToString());
    }

    [Fact]
    public void GoodLog_FastScraperHitsTheTooFastRule()
    {
        // A scraper asks for 10 product pages in the same millisecond (TestLogFile.MakeRow gives every row
        // the same TimeUtc). No CSS or JS, no Accept or Sec-Fetch-*, too fast, and 9 gaps of 0 s (short dwell):
        // 3 + 3 + 3 + 3 = 12. Its User-Agent is not on the tool list.
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);
        for (int id = 1; id <= 10; id++)
        {
            LogRow page = TestLogFile.MakeRow(id);
            page.Path = "/products/" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            page.UserAgent = "scraper/1.0";
            TestLogFile.Insert(path, page);
        }

        int exitCode = Run(path);

        Assert.Equal(0, exitCode);
        string text = _output.ToString();
        Assert.StartsWith("Visits: 1 (rows: 10)\n", text);
        List<string> lines = new List<string>(text.Split('\n'));

        List<string> scraper = ScoreAndRulesHitOf(lines,
            "  Grouped by: ClientIp + UserAgent, ClientIp=null UserAgent=\"scraper/1.0\"");
        Assert.Equal(new List<string>
        {
            "  Score: 12",
            "  Rules hit: \"never-loads-css-or-js\", \"tool-like-headers\", \"too-fast\", \"short-dwell\"",
        }, scraper);

        Assert.Equal("", _error.ToString());
    }

    [Fact]
    public void BrokenLog_IsExitCode1_AndPrintsNoVisits()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.Execute(path, "CREATE TABLE Something (Id INTEGER)");

        int exitCode = Run(path);

        Assert.Equal(1, exitCode);
        Assert.EndsWith(": \"The file has no RequestLog table.\"\n", _error.ToString());
        Assert.Equal("", _output.ToString());
    }
}
