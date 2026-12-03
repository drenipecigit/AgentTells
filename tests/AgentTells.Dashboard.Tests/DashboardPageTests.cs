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

        // The four cards at the top: visits, suspicious, requests (rows) and the threshold.
        Assert.Contains("id=\"antal-besok\">3</span>", text);
        Assert.Contains("id=\"antal-misstankta\">1</span>", text);
        Assert.Contains("id=\"antal-anrop\">6</span>", text);
        Assert.Contains("id=\"grans\">6</span>", text);
    }

    // Exactly at the threshold counts as suspicious (Stryker showed that ">" instead of ">=" in the card survived).
    // A browser that walks order ids 1, 2, 3 and loads its CSS: only walks-order-ids hits, 6 points.
    [Fact]
    public async Task VisitExactlyAtTheThreshold_IsCountedAsSuspicious()
    {
        TestLogFile.CreateRealTable(_logPath);
        TestLogFile.Insert(_logPath, BrowserRow(1, BrowserId, "/orders/1", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(2, BrowserId, "/css/site.css", "text/css,*/*;q=0.1", "no-cors", "style"));
        TestLogFile.Insert(_logPath, BrowserRow(3, BrowserId, "/orders/2", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(4, BrowserId, "/orders/3", "text/html", "navigate", "document"));

        string text = await GetPageText();

        Assert.Contains("Bes&ouml;k 1 - po&auml;ng " + Suspicion.FromScore, text);
        Assert.Contains("id=\"antal-misstankta\">1</span>", text);
        Assert.Contains("<td>" + Suspicion.FromScore + "</td>", RowWithClass(text, "misstankt"));
    }

    [Fact]
    public async Task Page_IsSwedish()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        Assert.Contains("<html lang=\"sv\">", text);
        Assert.Contains("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />", text);
        Assert.Contains("Misst&auml;nkta", text);
        Assert.Contains("Gr&auml;ns", text);
    }

    [Fact]
    public async Task Page_HasALegend_ForTheThreeColors()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        Assert.Contains("<span class=\"markor misstankt\">Misst&auml;nkt</span> 6+", text);
        Assert.Contains("<span class=\"markor nara\">N&auml;ra</span> 3-5", text);
        Assert.Contains("<span class=\"markor normal\">Normal</span> 0-2", text);
    }

    // Color is never the only signal: every visit row also says in words what its color means.
    [Theory]
    [InlineData("misstankt", "Misst&auml;nkt", "8")]
    [InlineData("nara", "N&auml;ra", "5")]
    [InlineData("normal", "Normal", "0")]
    public async Task EveryVisitRow_HasItsColorClass_AndTheSameMeaningInText(string cssClass, string word, string score)
    {
        WriteThreeVisits();

        string text = await GetPageText();

        string row = RowWithClass(text, cssClass);
        Assert.Contains("<span class=\"lage\">" + word + "</span>", row);
        Assert.Contains("<td>" + score + "</td>", row);
    }

    // The part of the page from <tr class="..."> to the next </tr>. Exactly one such row must exist.
    private static string RowWithClass(string text, string cssClass)
    {
        string start = "<tr class=\"" + cssClass + "\">";
        int first = text.IndexOf(start, StringComparison.Ordinal);
        Assert.True(first >= 0, "No row with class " + cssClass);
        int again = text.IndexOf(start, first + start.Length, StringComparison.Ordinal);
        Assert.True(again < 0, "More than one row with class " + cssClass);

        int end = text.IndexOf("</tr>", first, StringComparison.Ordinal);
        return text.Substring(first, end - first);
    }

    [Fact]
    public async Task Page_ShowsScoreRulesAndSuspicious_ForEachVisit()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        // Rule names come from the rules in the code (IRule.Name), not from the log, so they are shown as
        // small labels without SafeText's quotes. Razor still HTML-encodes them.
        Assert.Contains("Bes&ouml;k 1 - po&auml;ng 8", text);
        // In the order the rules were checked.
        int css = text.IndexOf("<span class=\"etikett\">never-loads-css-or-js</span>", StringComparison.Ordinal);
        int headers = text.IndexOf("<span class=\"etikett\">tool-like-headers</span>", StringComparison.Ordinal);
        int agent = text.IndexOf("<span class=\"etikett\">suspicious-user-agent</span>", StringComparison.Ordinal);
        Assert.True(css >= 0 && css < headers && headers < agent, "The rule labels are missing or out of order");
        Assert.Contains("Bes&ouml;k 2 - po&auml;ng 5", text);
        Assert.Contains("<span class=\"etikett\">asks-for-hidden-path</span>", text);
        Assert.Contains("Bes&ouml;k 3 - po&auml;ng 0", text);
        Assert.Contains("<span class=\"ingen\">(inga)</span>", text);
    }

    // ---- Severity, attack phase and MITRE (gren 2) ----

    // The part of the page for one visit's rows: from its summary to the end of its details.
    private static string VisitDetails(string text, int number)
    {
        string start = "<summary>Bes&ouml;k " + number + " - ";
        int first = text.IndexOf(start, StringComparison.Ordinal);
        Assert.True(first >= 0, "No details for visit " + number);
        int end = text.IndexOf("</details>", first, StringComparison.Ordinal);
        return text.Substring(first, end - first);
    }

    // One rule's MITRE line inside a visit's details.
    private static string MitreLine(string details, string ruleName)
    {
        string start = "<li class=\"mitre-rad\"><span class=\"etikett\">" + ruleName + "</span>";
        int first = details.IndexOf(start, StringComparison.Ordinal);
        Assert.True(first >= 0, "No MITRE line for " + ruleName);
        int end = details.IndexOf("</li>", first, StringComparison.Ordinal);
        return details.Substring(first, end - first);
    }

    [Theory]
    [InlineData("misstankt", "<span class=\"allvarlighet hog\">H&ouml;g</span>")]
    [InlineData("nara", "<span class=\"allvarlighet medel\">Medel</span>")]
    [InlineData("normal", "<span class=\"allvarlighet info\">Info</span>")]
    public async Task EveryVisitRow_ShowsItsSeverity_InWords(string cssClass, string severity)
    {
        WriteThreeVisits();

        string text = await GetPageText();

        Assert.Contains(severity, RowWithClass(text, cssClass));
    }

    [Fact]
    public async Task Page_SaysSeverityIsTheSensorsFixedScale()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        Assert.Contains("Allvarlighet f&ouml;ljer alltid sensorns fasta skala och &auml;ndras inte av gr&auml;nsen ovan.", text);
        Assert.Contains("<span class=\"allvarlighet info\">Info</span> 0", text);
        Assert.Contains("<span class=\"allvarlighet lag\">L&aring;g</span> 1-2", text);
        Assert.Contains("<span class=\"allvarlighet medel\">Medel</span> 3-5", text);
        Assert.Contains("<span class=\"allvarlighet hog\">H&ouml;g</span> 6-9", text);
        Assert.Contains("<span class=\"allvarlighet kritisk\">Kritisk</span> 10+", text);
    }

    [Fact]
    public async Task Details_ShowTheAttackPhases_LitByTheRulesThatHit()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        // Visit 1 (curl, never loads CSS/JS): recon only.
        string curl = VisitDetails(text, 1);
        Assert.Contains("<li class=\"fas tand\">Spaning", curl);
        Assert.Contains("<li class=\"fas slackt\">Sondering", curl);
        Assert.Contains("<li class=\"fas slackt\">Utnyttjande", curl);
        // Visit 2 (asks for /admin): probe only.
        string curious = VisitDetails(text, 2);
        Assert.Contains("<li class=\"fas slackt\">Spaning", curious);
        Assert.Contains("<li class=\"fas tand\">Sondering", curious);
        // Visit 3 (browser): nothing lit.
        Assert.DoesNotContain("fas tand", VisitDetails(text, 3));
        // Color is not the only signal.
        Assert.Contains("(sedd)", curl);
        Assert.Contains("(inte sedd)", curl);
    }

    [Fact]
    public async Task Details_ShowMitre_WithPartialFit_OnlyWhereItIsPartial()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        string cssJs = MitreLine(VisitDetails(text, 1), "never-loads-css-or-js");
        Assert.Contains("T1594 Search Victim-Owned Websites", cssJs);
        Assert.Contains("(delvis passform)", cssJs);
        Assert.Contains("attack.mitre.org/techniques/T1594/", cssJs);

        string hidden = MitreLine(VisitDetails(text, 2), "asks-for-hidden-path");
        Assert.Contains("T1595.003 Active Scanning: Wordlist Scanning", hidden);
        Assert.DoesNotContain("delvis passform", hidden);
        Assert.Contains("attack.mitre.org/techniques/T1595/003/", hidden);

        string headers = MitreLine(VisitDetails(text, 1), "tool-like-headers");
        Assert.Contains("ingen MITRE-teknik", headers);

        // The address is text, never a link to an outside page (F-5b): the MITRE line has no link at all,
        // and every link on the page goes to the dashboard itself (its own choices and stylesheet).
        Assert.DoesNotContain("<a ", cssJs);
        Assert.DoesNotContain("<a ", hidden);
        Assert.DoesNotContain("href=\"http", text);
        Assert.DoesNotContain("href=\"//", text);
        int href = text.IndexOf("href=\"", StringComparison.Ordinal);
        while (href >= 0)
        {
            string rest = text.Substring(href + 6);
            bool ownChoice = rest.StartsWith("/?grans=", StringComparison.Ordinal);
            bool ownStylesheet = rest.StartsWith("/css/dashboard.css\"", StringComparison.Ordinal);
            Assert.True(ownChoice || ownStylesheet, "A link that is not the dashboard's own: " + rest.Substring(0, 40));
            href = text.IndexOf("href=\"", href + 6, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Details_OrderWalk_IsT1190_PartialFit_AndExploit()
    {
        TestLogFile.CreateRealTable(_logPath);
        TestLogFile.Insert(_logPath, BrowserRow(1, BrowserId, "/orders/1", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(2, BrowserId, "/css/site.css", "text/css,*/*;q=0.1", "no-cors", "style"));
        TestLogFile.Insert(_logPath, BrowserRow(3, BrowserId, "/orders/2", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(4, BrowserId, "/orders/3", "text/html", "navigate", "document"));

        string text = await GetPageText();

        string details = VisitDetails(text, 1);
        string walk = MitreLine(details, "walks-order-ids");
        Assert.Contains("T1190 Exploit Public-Facing Application", walk);
        Assert.Contains("(delvis passform)", walk);
        Assert.Contains("<li class=\"fas tand\">Utnyttjande", details);
        Assert.Contains("<li class=\"fas slackt\">Spaning", details);
        // 6 points: High.
        Assert.Contains("<span class=\"allvarlighet hog\">H&ouml;g</span>", details);
    }

    // ---- Why the visit was flagged ----

    // The evidence table that follows one rule's label inside a visit's details.
    private static string EvidenceTable(string details, string ruleName)
    {
        int rule = details.IndexOf("<span class=\"etikett\">" + ruleName + "</span> +", StringComparison.Ordinal);
        Assert.True(rule >= 0, "No explanation for " + ruleName);
        int start = details.IndexOf("<table class=\"bevis\">", rule, StringComparison.Ordinal);
        int end = details.IndexOf("</table>", start, StringComparison.Ordinal);
        return details.Substring(start, end - start);
    }

    [Fact]
    public async Task Details_ExplainTheRule_AndShowOnlyTheRowsThatProveIt()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        string curious = VisitDetails(text, 2);
        Assert.Contains("Varf&ouml;r flaggades bes&ouml;ket?", curious);
        Assert.Contains("<span class=\"etikett\">asks-for-hidden-path</span> +5 po&auml;ng", curious);
        Assert.Contains("en adress som ingen l&auml;nk leder till", curious);
        Assert.Contains("<b>Luras av:</b> en klient som bara f&ouml;ljer l&auml;nkar", curious);
        Assert.Contains("varje rad nedan r&auml;cker ensam", curious);

        string evidence = EvidenceTable(curious, "asks-for-hidden-path");
        Assert.Contains("<td>&quot;/admin&quot;</td>", evidence);
        Assert.Contains("<td>6</td>", evidence);
        Assert.DoesNotContain("/css/site.css", evidence);
        Assert.DoesNotContain("<td>&quot;/&quot;</td>", evidence);

        // A visit where no rule hit says so.
        Assert.Contains("Ingen regel slog till.", VisitDetails(text, 3));
    }

    [Fact]
    public async Task Details_OrderWalk_ShowsASmallestSet()
    {
        TestLogFile.CreateRealTable(_logPath);
        TestLogFile.Insert(_logPath, BrowserRow(1, BrowserId, "/orders/1", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(2, BrowserId, "/css/site.css", "text/css,*/*;q=0.1", "no-cors", "style"));
        TestLogFile.Insert(_logPath, BrowserRow(3, BrowserId, "/orders/2", "text/html", "navigate", "document"));
        TestLogFile.Insert(_logPath, BrowserRow(4, BrowserId, "/orders/3", "text/html", "navigate", "document"));

        string text = await GetPageText();

        string details = VisitDetails(text, 1);
        Assert.Contains("ett minsta urval rader som r&auml;cker", details);
        string evidence = EvidenceTable(details, "walks-order-ids");
        Assert.Contains("<td>&quot;/orders/1&quot;</td>", evidence);
        Assert.Contains("<td>&quot;/orders/2&quot;</td>", evidence);
        Assert.Contains("<td>&quot;/orders/3&quot;</td>", evidence);
        Assert.DoesNotContain("/css/site.css", evidence);
    }

    [Fact]
    public async Task EvidencePath_WithAttackText_IsShownAsText()
    {
        TestLogFile.CreateRealTable(_logPath);
        LogRow row = TestLogFile.MakeRow(1);
        row.Path = "/admin/<script>alert(1)</script>";
        TestLogFile.Insert(_logPath, row);

        string text = await GetPageText();

        string evidence = EvidenceTable(VisitDetails(text, 1), "asks-for-hidden-path");
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", evidence);
        Assert.DoesNotContain("<script", text);
    }

    // ---- The SVG pictures. Sizes are SVG attributes, colors are classes: no style anywhere. ----

    [Fact]
    public async Task Page_DrawsAScoreBar_PerVisit_WithTheThresholdMarker()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        // score * 220 / 28, rounded down, with today's rules (28 points in all, the bar is 220 long):
        // 8 -> 62, 5 -> 39, 0 -> 0, and the threshold 6 -> 47.
        Assert.Contains("<rect class=\"stapel-fyllning misstankt\" x=\"0\" y=\"0\" width=\"62\" height=\"14\" />", text);
        Assert.Contains("<rect class=\"stapel-fyllning nara\" x=\"0\" y=\"0\" width=\"39\" height=\"14\" />", text);
        Assert.Contains("<rect class=\"stapel-fyllning normal\" x=\"0\" y=\"0\" width=\"0\" height=\"14\" />", text);
        Assert.Equal(3, CountOccurrences(text, "<line class=\"grans-linje\" x1=\"47\" y1=\"0\" x2=\"47\" y2=\"14\" />"));
    }

    [Fact]
    public async Task Page_DrawsATimeline_OneDotPerRow()
    {
        TestLogFile.CreateRealTable(_logPath);
        LogRow first = TestLogFile.MakeRow(1);
        first.TimeUtc = "2026-11-23T14:05:00.000Z";
        LogRow last = TestLogFile.MakeRow(2);
        last.TimeUtc = "2026-11-23T14:05:04.000Z";
        last.StatusCode = 404;
        LogRow unreadable = TestLogFile.MakeRow(3);
        unreadable.TimeUtc = "yesterday";
        TestLogFile.Insert(_logPath, first);
        TestLogFile.Insert(_logPath, last);
        TestLogFile.Insert(_logPath, unreadable);

        string text = await GetPageText();

        Assert.Equal(2, CountOccurrences(text, "<circle class=\"punkt "));
        Assert.Contains("<circle class=\"punkt ok\" cx=\"10\" cy=\"12\" r=\"4\">", text);
        Assert.Contains("<circle class=\"punkt fel\" cx=\"590\" cy=\"12\" r=\"4\">", text);
        Assert.Contains("0 s - 4.0 s", text);
        Assert.Contains("1 rader utan l&auml;sbar tid", text);
    }

    [Fact]
    public async Task Page_DrawsTheRuleChart_OneBarPerRule()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        // Each rule that hit hit exactly one visit, so each of them gets the whole bar (300).
        Assert.Equal(SensorRules.All().Count, CountOccurrences(text, "<rect class=\"regel-stapel\""));
        Assert.Contains("<text class=\"regel-namn\" x=\"0\" y=\"14\">never-loads-css-or-js</text>", text);
        Assert.Contains("<rect class=\"regel-stapel\" x=\"220\" y=\"3\" width=\"300\" height=\"14\" />", text);
        Assert.Contains("<text class=\"regel-namn\" x=\"0\" y=\"58\">walks-order-ids</text>", text);
        Assert.Contains("<rect class=\"regel-stapel\" x=\"220\" y=\"47\" width=\"0\" height=\"14\" />", text);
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

    [Fact]
    public async Task Page_SortsHighestScoreFirst()
    {
        WriteThreeVisits();

        string text = await GetPageText();

        int first = text.IndexOf("Bes&ouml;k 1 - po&auml;ng 8", StringComparison.Ordinal);
        int second = text.IndexOf("Bes&ouml;k 2 - po&auml;ng 5", StringComparison.Ordinal);
        int third = text.IndexOf("Bes&ouml;k 3 - po&auml;ng 0", StringComparison.Ordinal);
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

        Assert.Contains("Loggfil: ", text);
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

        Assert.Contains("id=\"antal-besok\">0</span>", text);
        Assert.Contains("id=\"antal-anrop\">0</span>", text);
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
        Assert.Contains("Kunde inte l&auml;sa loggfilen", text);
        // The reader's own message (English, from the visit report) is shown as it is, through SafeText.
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
        Assert.Contains("Kunde inte l&auml;sa loggfilen", text);
        Assert.DoesNotContain("antal-besok", text);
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
        Assert.Contains("id=\"antal-anrop\">7</span>", text);
    }

    [Fact]
    public async Task EveryGet_ReadsTheFileAgain()
    {
        // Nothing is cached: a reload shows what is in the file now.
        TestLogFile.CreateRealTable(_logPath);
        string first = await GetPageText();

        TestLogFile.Insert(_logPath, TestLogFile.MakeRow(1));
        string second = await GetPageText();

        Assert.Contains("id=\"antal-besok\">0</span>", first);
        Assert.Contains("id=\"antal-anrop\">0</span>", first);
        Assert.Contains("id=\"antal-besok\">1</span>", second);
        Assert.Contains("id=\"antal-anrop\">1</span>", second);
    }
}
