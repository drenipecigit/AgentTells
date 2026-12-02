using System.Net;
using AgentTells.Sensor;
using AgentTells.VisitReport;

namespace AgentTells.Dashboard.Tests;

// The page with its choices (?grans=, ?visa=, ?live=) and with things a browser sends that the page must
// ignore (a cookie). All data here is invented.
//
// Four visits, shown highest score first:
//   Besok 1: curl, 8 points          Besok 2: an order walker in a browser, exactly 6
//   Besok 3: a curious human, 5      Besok 4: a browser, 0
public class DashboardQueryPageTests : IDisposable
{
    private const string ChromeUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/159.0.0.0 Safari/537.36";
    private const string BrowserId = "0123456789abcdef0123456789abcdef";
    private const string CuriousId = "fedcba9876543210fedcba9876543210";
    private const string WalkerId = "aaaaaaaaaaaaaaaabbbbbbbbbbbbbbbb";

    // A text that must never reach the answer, neither raw nor encoded.
    private const string Marker = "zzqq<b>";

    private readonly TestFolder _folder = new TestFolder();
    private readonly string _logPath;
    private readonly TestDashboard _dashboard;

    public DashboardQueryPageTests()
    {
        _logPath = _folder.PathOf("requestlog.db");
        _dashboard = new TestDashboard(_logPath);
        WriteFourVisits();
    }

    public void Dispose()
    {
        _dashboard.Dispose();
        _folder.Dispose();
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

    private void WriteFourVisits()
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

        TestLogFile.Insert(_logPath, BrowserRow(7, WalkerId, "/orders/1", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(8, WalkerId, "/css/site.css", "text/css,*/*;q=0.1", "no-cors", "style"));
        TestLogFile.Insert(_logPath, BrowserRow(9, WalkerId, "/orders/2", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(10, WalkerId, "/orders/3", "text/html", "navigate", "document"));
    }

    private async Task<HttpResponseMessage> Get(string address)
    {
        using HttpClient client = _dashboard.CreateClient();
        return await client.GetAsync(address);
    }

    private async Task<string> GetText(string address)
    {
        HttpResponseMessage response = await Get(address);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    private static int CountOccurrences(string text, string part)
    {
        int count = 0;
        int start = text.IndexOf(part, StringComparison.Ordinal);
        while (start >= 0)
        {
            count = count + 1;
            start = text.IndexOf(part, start + part.Length, StringComparison.Ordinal);
        }
        return count;
    }

    // The visit table row (from <tr class="..."> to </tr>) whose first cell is this visit number.
    private static string VisitRow(string text, int number)
    {
        int start = text.IndexOf("<tr class=\"", StringComparison.Ordinal);
        while (start >= 0)
        {
            int end = text.IndexOf("</tr>", start, StringComparison.Ordinal);
            string row = text.Substring(start, end - start);
            int firstCell = row.IndexOf("<td>", StringComparison.Ordinal);
            if (row.Substring(firstCell).StartsWith("<td>" + number + "</td>", StringComparison.Ordinal))
            {
                return row;
            }
            start = text.IndexOf("<tr class=\"", end, StringComparison.Ordinal);
        }
        Assert.Fail("No table row for visit " + number);
        return "";
    }

    // ---- The what-if threshold ----

    [Fact]
    public async Task NoChoice_IsTheSensorsThreshold()
    {
        string text = await GetText("/");

        Assert.Contains("id=\"grans\">6</span>", text);
        Assert.Contains("id=\"antal-misstankta\">2</span>", text);
        Assert.Contains("Gr&auml;ns: 6 (sensorns gr&auml;ns: 6) - bara visning.", text);
        Assert.DoesNotContain("http-equiv", text);
    }

    // Decision F-7: the chosen threshold changes color, card, filter and marker - never the severity.
    [Fact]
    public async Task Threshold10_Score6_IsNormal_ButSeverityStaysHigh()
    {
        string text = await GetText("/?grans=10");

        string walker = VisitRow(text, 2);
        Assert.StartsWith("<tr class=\"normal\">", walker);
        Assert.Contains("<span class=\"lage\">Normal</span>", walker);
        Assert.Contains("<span class=\"allvarlighet hog\">H&ouml;g</span>", walker);
        Assert.Contains("Allvarlighet f&ouml;ljer alltid sensorns fasta skala och &auml;ndras inte av gr&auml;nsen ovan.", text);

        Assert.Contains("id=\"grans\">10</span>", text);
        Assert.Contains("id=\"antal-misstankta\">0</span>", text);
        Assert.Contains("Gr&auml;ns: 10 (sensorns gr&auml;ns: 6) - bara visning.", text);
        // curl's 8 is now "near" (7-9).
        Assert.StartsWith("<tr class=\"nara\">", VisitRow(text, 1));
        // The marker moves: 10 points of 28 on a 220 long bar = 78 (the threshold 6 would be 47).
        Assert.Contains("<line class=\"grans-linje\" x1=\"78\" y1=\"0\" x2=\"78\" y2=\"14\" />", text);
        Assert.DoesNotContain("x1=\"47\"", text);
        // The legend follows too.
        Assert.Contains("<span class=\"markor nara\">N&auml;ra</span> 7-9", text);
    }

    [Fact]
    public async Task Threshold5_MakesTheCuriousHumanSuspicious()
    {
        string text = await GetText("/?grans=5");

        Assert.Contains("id=\"antal-misstankta\">3</span>", text);
        Assert.StartsWith("<tr class=\"misstankt\">", VisitRow(text, 3));
        // Severity of 5 is still Medium.
        Assert.Contains("<span class=\"allvarlighet medel\">Medel</span>", VisitRow(text, 3));
    }

    [Theory]
    [InlineData("5", "3")]
    [InlineData("6", "2")]
    [InlineData("8", "1")]
    [InlineData("10", "0")]
    public async Task EveryThresholdChoice_CountsTheSuspicious(string threshold, string expected)
    {
        string text = await GetText("/?grans=" + threshold);

        Assert.Contains("id=\"grans\">" + threshold + "</span>", text);
        Assert.Contains("id=\"antal-misstankta\">" + expected + "</span>", text);
    }

    // At the sensor's own threshold the page agrees exactly with the sensor (VisitResult.IsSuspicious).
    [Fact]
    public async Task Threshold6_GivesTheSameSuspiciousAsTheSensor()
    {
        int sensorCount = 0;
        foreach (Visit visit in VisitGrouper.Group(LogFileReader.ReadAll(_logPath)))
        {
            if (VisitScorer.Score(visit, SensorRules.All()).IsSuspicious)
            {
                sensorCount = sensorCount + 1;
            }
        }

        string text = await GetText("/?grans=6&visa=misstankta");

        Assert.Equal(2, sensorCount);
        Assert.Contains("id=\"antal-misstankta\">" + sensorCount + "</span>", text);
        Assert.Equal(sensorCount, CountOccurrences(text, "<tr class=\"misstankt\">"));
    }

    [Theory]
    [InlineData("7")]
    [InlineData("06")]
    [InlineData(" 6")]
    [InlineData("6 ")]
    [InlineData("08")]
    [InlineData("+8")]
    [InlineData("-1")]
    [InlineData("999999999999")]
    [InlineData("<script>")]
    [InlineData("MISSTANKTA")]
    [InlineData("")]
    public async Task AnyOtherThreshold_IsTheDefault(string value)
    {
        string text = await GetText("/?grans=" + Uri.EscapeDataString(value));

        Assert.Contains("id=\"grans\">6</span>", text);
        Assert.Contains("id=\"antal-misstankta\">2</span>", text);
        Assert.DoesNotContain("<script", text);
        Assert.DoesNotContain("&lt;script", text);
    }

    [Theory]
    [InlineData("/?grans=5&grans=8")]
    [InlineData("/?grans=8&grans=8")]
    public async Task ThresholdTwice_IsTheDefault(string address)
    {
        string text = await GetText(address);

        Assert.Contains("id=\"grans\">6</span>", text);
    }

    // ---- The marker never reaches the answer ----

    [Theory]
    [InlineData("grans")]
    [InlineData("visa")]
    [InlineData("live")]
    [InlineData("other")]
    public async Task AMarkerInAnyParameter_IsNeverInTheAnswer(string name)
    {
        string text = await GetText("/?" + name + "=" + Uri.EscapeDataString(Marker));

        Assert.DoesNotContain("zzqq", text);
    }

    [Fact]
    public async Task AMarkerInEveryParameterAtOnce_IsNeverInTheAnswer()
    {
        string value = Uri.EscapeDataString(Marker);
        string text = await GetText("/?grans=" + value + "&visa=" + value + "&live=" + value);

        Assert.DoesNotContain("zzqq", text);
        Assert.Contains("id=\"grans\">6</span>", text);
    }

    // ---- The filter ----

    [Fact]
    public async Task FilterSuspicious_ListsOnlyTheSuspicious_WithTheirOwnNumbers()
    {
        string text = await GetText("/?visa=misstankta");

        Assert.Contains("<summary>Bes&ouml;k 1 - ", text);
        Assert.Contains("<summary>Bes&ouml;k 2 - ", text);
        Assert.DoesNotContain("<summary>Bes&ouml;k 3 - ", text);
        Assert.DoesNotContain("<summary>Bes&ouml;k 4 - ", text);
        Assert.Equal(2, CountOccurrences(text, "<tr class=\""));
        // The cards still count every visit.
        Assert.Contains("id=\"antal-besok\">4</span>", text);
        Assert.Contains("id=\"antal-misstankta\">2</span>", text);
    }

    [Fact]
    public async Task FilterNotSuspicious_ListsNearAndNormal()
    {
        string text = await GetText("/?visa=normala");

        Assert.DoesNotContain("<summary>Bes&ouml;k 1 - ", text);
        Assert.DoesNotContain("<summary>Bes&ouml;k 2 - ", text);
        Assert.Contains("<summary>Bes&ouml;k 3 - ", text);
        Assert.Contains("<summary>Bes&ouml;k 4 - ", text);
        Assert.Equal(2, CountOccurrences(text, "<tr class=\""));
    }

    [Fact]
    public async Task FilterAndThreshold_Together()
    {
        string text = await GetText("/?grans=8&visa=misstankta");

        Assert.Contains("<summary>Bes&ouml;k 1 - ", text);
        Assert.DoesNotContain("<summary>Bes&ouml;k 2 - ", text);
        Assert.Equal(1, CountOccurrences(text, "<tr class=\""));
    }

    [Fact]
    public async Task FilterThatHidesEverything_SaysSo()
    {
        string text = await GetText("/?grans=10&visa=misstankta");

        Assert.Equal(0, CountOccurrences(text, "<tr class=\""));
        Assert.Contains("Inga bes&ouml;k att visa med det h&auml;r filtret.", text);
    }

    [Theory]
    [InlineData("/?visa=MISSTANKTA")]
    [InlineData("/?visa=misstankta&visa=normala")]
    [InlineData("/?visa=")]
    public async Task AnyOtherFilter_ListsAll(string address)
    {
        string text = await GetText(address);

        Assert.Equal(4, CountOccurrences(text, "<tr class=\""));
    }

    // ---- The links ----

    [Fact]
    public async Task Links_KeepTheOtherChoices_AndMarkTheActiveOne()
    {
        string text = await GetText("/?grans=8&visa=misstankta");

        // Razor writes "&" in an attribute as "&amp;".
        Assert.Contains("<a class=\"val aktiv\" href=\"/?grans=8&amp;visa=misstankta\">8</a>", text);
        Assert.Contains("<a class=\"val\" href=\"/?grans=10&amp;visa=misstankta\">10</a>", text);
        Assert.Contains("<a class=\"val aktiv\" href=\"/?grans=8&amp;visa=misstankta\">Misst&auml;nkta</a>", text);
        Assert.Contains("<a class=\"val\" href=\"/?grans=8&amp;visa=normala\">Inte misst&auml;nkta</a>", text);
        Assert.Contains("<a class=\"val\" href=\"/?grans=8&amp;visa=misstankta&amp;live=1\">P&aring;</a>", text);
        Assert.Contains("<a class=\"val aktiv\" href=\"/?grans=8&amp;visa=misstankta\">Av</a>", text);
        // Exactly three active links (8, Misstankta, Av), all pointing at the page as it is now.
        Assert.Equal(3, CountOccurrences(text, "class=\"val aktiv\""));
        Assert.Equal(3, CountOccurrences(text, "class=\"val aktiv\" href=\"/?grans=8&amp;visa=misstankta\""));
        // No forms: links only.
        Assert.DoesNotContain("<form", text);
    }

    // ---- Live mode ----

    [Fact]
    public async Task Live1_ReloadsEvery10Seconds_AndTheLinksKeepIt()
    {
        string text = await GetText("/?live=1");

        Assert.Equal(1, CountOccurrences(text, "<meta http-equiv=\"refresh\" content=\"10\" />"));
        Assert.Contains("<a class=\"val\" href=\"/?grans=5&amp;visa=alla&amp;live=1\">5</a>", text);
        Assert.Contains("<a class=\"val\" href=\"/?grans=10&amp;visa=alla&amp;live=1\">10</a>", text);
        Assert.Contains("Laddar om var 10:e sekund.", text);
    }

    [Theory]
    [InlineData("/?live=true")]
    [InlineData("/?live=0")]
    [InlineData("/?live=1&live=1")]
    [InlineData("/?live=")]
    public async Task AnyOtherLive_DoesNotReload(string address)
    {
        string text = await GetText(address);

        Assert.DoesNotContain("http-equiv", text);
    }

    // ---- Methods with choices ----

    [Fact]
    public async Task Head_WithChoices_Is200()
    {
        using HttpClient client = _dashboard.CreateClient();

        HttpResponseMessage response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/?grans=8&visa=misstankta&live=1"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Post_WithChoices_Is405()
    {
        using HttpClient client = _dashboard.CreateClient();

        HttpResponseMessage response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Post, "/?grans=8&visa=misstankta&live=1"));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    // ---- A cookie changes nothing ----

    // The Shop's cookie AgentTells.Visitor is also sent to the dashboard (cookies do not separate by port,
    // so 127.0.0.1:5079 and :5080 share them - report 17). The dashboard must ignore every cookie.
    [Theory]
    [InlineData("/")]
    [InlineData("/?grans=8&visa=misstankta&live=1")]
    public async Task AnIncomingCookie_DoesNotChangeTheAnswer(string address)
    {
        using HttpClient client = _dashboard.CreateClient();
        HttpResponseMessage without = await client.GetAsync(address);
        HttpRequestMessage withCookie = new HttpRequestMessage(HttpMethod.Get, address);
        withCookie.Headers.Add("Cookie", "AgentTells.Visitor=" + BrowserId + "; other=<script>zzqq</script>");
        HttpResponseMessage with = await client.SendAsync(withCookie);

        Assert.Equal(without.StatusCode, with.StatusCode);
        byte[] withoutBody = await without.Content.ReadAsByteArrayAsync();
        byte[] withBody = await with.Content.ReadAsByteArrayAsync();
        Assert.Equal(withoutBody, withBody);
        Assert.False(with.Headers.Contains("Set-Cookie"));
        Assert.DoesNotContain("zzqq", await with.Content.ReadAsStringAsync());
    }
}
