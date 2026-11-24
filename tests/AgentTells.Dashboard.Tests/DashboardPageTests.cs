using System.Net;
using System.Security.Cryptography;
using AgentTells.Sensor;

namespace AgentTells.Dashboard.Tests;

// The page at "/": it reads the log file (read-only), groups and scores the visits like the visit report,
// and shows them, highest score first. A missing or broken file gives 503 and a clear message.
// All data here is invented.
public class DashboardPageTests : IDisposable
{
    private const string ChromeUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/159.0.0.0 Safari/537.36";
    private const string BrowserId = "0123456789abcdef0123456789abcdef";
    private const string CuriousId = "fedcba9876543210fedcba9876543210";

    private readonly TestFolder _folder = new TestFolder();
    private readonly string _logPath;
    private readonly TestDashboard _dashboard;

    public DashboardPageTests()
    {
        _logPath = _folder.PathOf("requestlog.db");
        _dashboard = new TestDashboard(_logPath);
    }

    public void Dispose()
    {
        _dashboard.Dispose();
        _folder.Dispose();
    }

    private async Task<HttpResponseMessage> GetPage()
    {
        using HttpClient client = _dashboard.CreateClient();
        return await client.GetAsync("/");
    }

    private async Task<string> GetPageText()
    {
        HttpResponseMessage response = await GetPage();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    private static LogRow BrowserRow(long id, string visitorId, string path, string accept, string mode, string dest)
    {
        LogRow row = TestLogFile.MakeRow(id);
        row.Path = path;
        row.UserAgent = ChromeUserAgent;
        row.Accept = accept;
        row.SecFetchMode = mode;
        row.SecFetchDest = dest;
        row.VisitorId = visitorId;
        row.VisitorCookieSent = true;
        return row;
    }

    // Three visits, written in this log order: a browser (score 0), curl (8), a curious human (5).
    private void WriteThreeVisits()
    {
        TestLogFile.CreateRealTable(_logPath);
        TestLogFile.Insert(_logPath, BrowserRow(1, BrowserId, "/", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(2, BrowserId, "/css/site.css", "text/css,*/*;q=0.1", "no-cors", "style"));

        LogRow curl = TestLogFile.MakeRow(3);
        curl.UserAgent = "curl/8.0";
        curl.Accept = "*/*";
        TestLogFile.Insert(_logPath, curl);

        TestLogFile.Insert(_logPath, BrowserRow(4, CuriousId, "/", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(5, CuriousId, "/css/site.css", "text/css,*/*;q=0.1", "no-cors", "style"));
        TestLogFile.Insert(_logPath, BrowserRow(6, CuriousId, "/admin", "text/html", "navigate", "document"));
    }

    private static string Sha256Of(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    // ---- What the page shows ----

    [Fact]
    public async Task Page_ShowsTheTotals()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        Assert.Contains("Visits: 3 (rows: 6)", text);
        Assert.Contains("Suspicious from score 6", text);
    }

    [Fact]
    public async Task Page_ShowsScoreRulesAndSuspicious_ForEachVisit()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        // Every value is shown the same way as in the visit report (SafeText), then HTML-encoded: " is &quot;.
        Assert.Contains("Visit 1 - score 8 - suspicious: yes", text);
        Assert.Contains(
            "&quot;never-loads-css-or-js&quot;, &quot;tool-like-headers&quot;, &quot;suspicious-user-agent&quot;", text);
        Assert.Contains("Visit 2 - score 5 - suspicious: no", text);
        Assert.Contains("&quot;asks-for-hidden-path&quot;", text);
        Assert.Contains("Visit 3 - score 0 - suspicious: no", text);
        Assert.Contains("(none)", text);
    }

    [Fact]
    public async Task Page_SortsHighestScoreFirst()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        int first = text.IndexOf("Visit 1 - score 8", StringComparison.Ordinal);
        int second = text.IndexOf("Visit 2 - score 5", StringComparison.Ordinal);
        int third = text.IndexOf("Visit 3 - score 0", StringComparison.Ordinal);
        Assert.True(first >= 0 && first < second && second < third, "Visits are not sorted by score");
    }

    [Fact]
    public async Task Page_SameScore_KeepsTheLogOrder()
    {
        // Two curl-like visits with the same score: the one whose first row came first is shown first.
        TestLogFile.CreateRealTable(_logPath);
        LogRow later = TestLogFile.MakeRow(1);
        later.UserAgent = "curl/b";
        TestLogFile.Insert(_logPath, later);
        LogRow earlier = TestLogFile.MakeRow(2);
        earlier.UserAgent = "curl/a";
        TestLogFile.Insert(_logPath, earlier);

        string text = await GetPageText();

        int b = text.IndexOf("UserAgent=&quot;curl/b&quot;", StringComparison.Ordinal);
        int a = text.IndexOf("UserAgent=&quot;curl/a&quot;", StringComparison.Ordinal);
        Assert.True(b >= 0 && a >= 0 && b < a, "Same score: the visit with the lower first Id must come first");
    }

    [Fact]
    public async Task Page_SameScore_KeepsTheLogOrder_InABigList()
    {
        // With 16 items or fewer, .NET sorts in a way that keeps equal items in their order anyway, so the
        // small test above can not see the Id tie-break. 40 visits use the other sort, which does not.
        // 30 visits score 8 (curl-like, no CSS), 10 score 0 (browser with CSS), mixed in the log.
        TestLogFile.CreateRealTable(_logPath);
        long id = 1;
        for (int i = 0; i < 40; i++)
        {
            string number = i.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
            if (i % 4 == 3)
            {
                string visitorId = "0000000000000000000000000000" + i.ToString("0000", System.Globalization.CultureInfo.InvariantCulture);
                TestLogFile.Insert(_logPath, BrowserRow(id, visitorId, "/", "text/html", "navigate", "document"));
                id = id + 1;
                TestLogFile.Insert(_logPath, BrowserRow(id, visitorId, "/css/site.css", "text/css", "no-cors", "style"));
                id = id + 1;
            }
            else
            {
                LogRow curl = TestLogFile.MakeRow(id);
                curl.UserAgent = "curl/tie-" + number;
                TestLogFile.Insert(_logPath, curl);
                id = id + 1;
            }
        }

        string text = await GetPageText();

        // The curl visits must come in log order: tie-00 before tie-01 before tie-02 ...
        int lastPosition = -1;
        for (int i = 0; i < 40; i++)
        {
            if (i % 4 == 3)
            {
                continue;
            }
            string number = i.ToString("00", System.Globalization.CultureInfo.InvariantCulture);
            int position = text.IndexOf("UserAgent=&quot;curl/tie-" + number + "&quot;", StringComparison.Ordinal);
            Assert.True(position > lastPosition, "curl/tie-" + number + " is out of order");
            lastPosition = position;
        }
    }

    [Fact]
    public async Task Page_ShowsWhichLogFileItReads()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        Assert.Contains("Log file: ", text);
        Assert.Contains(Path.GetFileName(_folder.FolderPath), text);
        Assert.Contains("requestlog.db", text);
    }

    [Fact]
    public async Task Page_ShowsTheGrouping()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        Assert.Contains("cookie, VisitorId=&quot;" + BrowserId + "&quot;", text);
        // Razor's encoder also writes "+" as &#x2B; (it encodes more than < > & " to be safe).
        Assert.Contains("ClientIp &#x2B; UserAgent, ClientIp=null UserAgent=&quot;curl/8.0&quot;", text);
    }

    [Fact]
    public async Task Page_ShowsEveryRow_WithAllSixteenFields()
    {
        TestLogFile.CreateRealTable(_logPath);
        LogRow row = TestLogFile.MakeRow(7);
        row.Path = "/products/1";
        row.StatusCode = 404;
        row.DurationMs = 12.5;
        row.ClientIp = "127.0.0.1";
        row.UserAgent = "agent-x";
        row.Referer = "http://127.0.0.1:5079/";
        row.AcceptLanguage = "sv-SE";
        row.Accept = "text/html";
        row.SecFetchMode = "navigate";
        row.SecFetchDest = "document";
        row.VisitorId = BrowserId;
        row.VisitorCookieSent = false;
        row.UserId = "1";
        TestLogFile.Insert(_logPath, row);

        string text = await GetPageText();

        Assert.Contains("<td>7</td>", text);
        Assert.Contains("<td>&quot;2026-11-23T14:05:09.123Z&quot;</td>", text);
        Assert.Contains("<td>&quot;GET&quot;</td>", text);
        Assert.Contains("<td>&quot;/products/1&quot;</td>", text);
        Assert.Contains("<td>404</td>", text);
        Assert.Contains("<td>12.50</td>", text);
        Assert.Contains("<td>&quot;127.0.0.1&quot;</td>", text);
        Assert.Contains("<td>&quot;agent-x&quot;</td>", text);
        Assert.Contains("<td>&quot;http://127.0.0.1:5079/&quot;</td>", text);
        Assert.Contains("<td>&quot;sv-SE&quot;</td>", text);
        Assert.Contains("<td>&quot;text/html&quot;</td>", text);
        Assert.Contains("<td>&quot;navigate&quot;</td>", text);
        Assert.Contains("<td>&quot;document&quot;</td>", text);
        Assert.Contains("<td>&quot;" + BrowserId + "&quot;</td>", text);
        Assert.Contains("<td>false</td>", text);
        Assert.Contains("<td>&quot;1&quot;</td>", text);
    }

    [Fact]
    public async Task Page_ShowsNullAsNull_AndEmptyAsTwoQuotes()
    {
        TestLogFile.CreateRealTable(_logPath);
        LogRow row = TestLogFile.MakeRow(1);
        row.UserAgent = "";
        TestLogFile.Insert(_logPath, row);

        string text = await GetPageText();

        Assert.Contains("<td>null</td>", text);
        Assert.Contains("<td>&quot;&quot;</td>", text);
    }

    [Fact]
    public async Task EmptyLog_ShowsZeroVisits()
    {
        TestLogFile.CreateRealTable(_logPath);

        string text = await GetPageText();

        Assert.Contains("Visits: 0 (rows: 0)", text);
    }

    [Fact]
    public async Task Head_IsAnswered()
    {
        WriteThreeVisits();
        using HttpClient client = _dashboard.CreateClient();

        HttpResponseMessage response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---- A missing or broken log file ----

    [Fact]
    public async Task MissingFile_Is503_WithAClearMessage_AndNoFileIsCreated()
    {
        HttpResponseMessage response = await GetPage();
        string text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("Could not read the log file", text);
        Assert.Contains("The file does not exist.", text);
        Assert.Empty(_folder.FileNames());
    }

    [Fact]
    public async Task FileThatIsNotADatabase_Is503()
    {
        File.WriteAllText(_logPath, "this is not a database");

        HttpResponseMessage response = await GetPage();
        string text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("Could not read the log file", text);
        Assert.DoesNotContain("Visits:", text);
    }

    [Fact]
    public async Task DatabaseWithoutTheTable_Is503()
    {
        TestLogFile.Execute(_logPath, "CREATE TABLE Other (Id INTEGER)");

        HttpResponseMessage response = await GetPage();
        string text = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("The file has no RequestLog table.", text);
    }

    // ---- Read-only, for real ----

    [Fact]
    public async Task Get_DoesNotChangeTheLogFile_AndCreatesNoOtherFile()
    {
        WriteThreeVisits();
        string before = Sha256Of(_logPath);

        await GetPageText();
        await GetPageText();

        Assert.Equal(before, Sha256Of(_logPath));
        // No -journal, -wal or -shm file next to it.
        Assert.Equal(new List<string> { "requestlog.db" }, _folder.FileNames());
    }

    [Fact]
    public async Task AfterAGet_TheLogCanStillBeWritten()
    {
        // The Shop keeps writing while the dashboard reads. If the page left the file open or locked,
        // this insert would fail.
        WriteThreeVisits();
        await GetPageText();

        TestLogFile.Insert(_logPath, TestLogFile.MakeRow(99));

        string text = await GetPageText();
        Assert.Contains("rows: 7", text);
    }

    [Fact]
    public async Task EveryGet_ReadsTheFileAgain()
    {
        // Nothing is cached: a reload shows what is in the file now.
        TestLogFile.CreateRealTable(_logPath);
        string first = await GetPageText();

        TestLogFile.Insert(_logPath, TestLogFile.MakeRow(1));
        string second = await GetPageText();

        Assert.Contains("Visits: 0 (rows: 0)", first);
        Assert.Contains("Visits: 1 (rows: 1)", second);
    }
}
