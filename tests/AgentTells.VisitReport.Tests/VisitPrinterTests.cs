using System.Globalization;
using AgentTells.Sensor;

namespace AgentTells.VisitReport.Tests;

public class VisitPrinterTests
{
    private const string CookieId = "0123456789abcdef0123456789abcdef";

    private static LogRow CookieRow(long id)
    {
        LogRow row = TestLogFile.MakeRow(id);
        row.VisitorId = CookieId;
        row.VisitorCookieSent = true;
        return row;
    }

    private static LogRow CurlRow(long id)
    {
        LogRow row = TestLogFile.MakeRow(id);
        row.ClientIp = "127.0.0.1";
        row.UserAgent = null;
        row.VisitorId = "ffffffffffffffffffffffffffffff0" + id.ToString(CultureInfo.InvariantCulture);
        row.VisitorCookieSent = false;
        return row;
    }

    // Groups and scores like the program does, then prints.
    private static string PrintRows(List<LogRow> rows, List<IRule> rules)
    {
        List<VisitResult> results = new List<VisitResult>();
        foreach (Visit visit in VisitGrouper.Group(rows))
        {
            results.Add(VisitScorer.Score(visit, rules));
        }

        StringWriter output = new StringWriter();
        VisitPrinter.Print(results, rows.Count, output);
        return output.ToString();
    }

    private static List<string> LinesOf(string text)
    {
        return new List<string>(text.Split('\n'));
    }

    [Fact]
    public void NoVisits_PrintsOnlyTheTotals()
    {
        string text = PrintRows(new List<LogRow>(), new List<IRule>());

        Assert.Equal("Visits: 0 (rows: 0)\n", text);
    }

    // The whole layout, character for character: a blank line before every visit, then the visit.
    [Fact]
    public void OneVisit_TheWholeOutputIsExactlyTheLayout()
    {
        LogRow row = TestLogFile.MakeRow(1);
        row.VisitorId = CookieId;
        row.VisitorCookieSent = true;

        string text = PrintRows(new List<LogRow> { row }, new List<IRule>());

        string expected =
            "Visits: 1 (rows: 1)\n" +
            "\n" +
            "Visit 1 of 1\n" +
            "  Grouped by: cookie, VisitorId=\"" + CookieId + "\"\n" +
            "  Rows: 1\n" +
            "  Score: 0\n" +
            "  Rules hit: (none)\n" +
            "  Suspicious: no\n" +
            "    Id=1 TimeUtc=\"2026-11-23T14:05:09.123Z\" Method=\"GET\" Path=\"/\" StatusCode=200 DurationMs=1.50 " +
            "ClientIp=null UserAgent=null Referer=null AcceptLanguage=null Accept=null SecFetchMode=null " +
            "SecFetchDest=null VisitorId=\"" + CookieId + "\" VisitorCookieSent=true UserId=null\n";
        Assert.Equal(expected, text);
    }

    [Fact]
    public void Totals_AndOneHeaderPerVisit()
    {
        List<LogRow> rows = new List<LogRow> { CookieRow(1), CookieRow(2), CurlRow(3) };

        List<string> lines = LinesOf(PrintRows(rows, new List<IRule>()));

        Assert.Equal("Visits: 2 (rows: 3)", lines[0]);
        Assert.Contains("Visit 1 of 2", lines);
        Assert.Contains("Visit 2 of 2", lines);
        Assert.Contains("  Rows: 2", lines);
        Assert.Contains("  Rows: 1", lines);
    }

    [Fact]
    public void CookieVisit_SaysItWasGroupedByCookie_AndShowsTheId()
    {
        List<string> lines = LinesOf(PrintRows(new List<LogRow> { CookieRow(1) }, new List<IRule>()));

        Assert.Contains("  Grouped by: cookie, VisitorId=\"" + CookieId + "\"", lines);
    }

    [Fact]
    public void IpAndUserAgentVisit_ShowsBoth_AndNullStaysNull()
    {
        List<string> lines = LinesOf(PrintRows(new List<LogRow> { CurlRow(1) }, new List<IRule>()));

        Assert.Contains("  Grouped by: ClientIp + UserAgent, ClientIp=\"127.0.0.1\" UserAgent=null", lines);
    }

    [Fact]
    public void EmptyUserAgent_IsShownAsTwoQuotes_NotAsNull()
    {
        LogRow row = CurlRow(1);
        row.UserAgent = "";

        List<string> lines = LinesOf(PrintRows(new List<LogRow> { row }, new List<IRule>()));

        Assert.Contains("  Grouped by: ClientIp + UserAgent, ClientIp=\"127.0.0.1\" UserAgent=\"\"", lines);
    }

    [Fact]
    public void NoRules_ScoreZero_AndRulesHitNone()
    {
        List<string> lines = LinesOf(PrintRows(new List<LogRow> { CookieRow(1) }, new List<IRule>()));

        Assert.Contains("  Score: 0", lines);
        Assert.Contains("  Rules hit: (none)", lines);
    }

    [Fact]
    public void RulesThatHit_AreAddedUp_AndListedInOrder()
    {
        List<IRule> rules = new List<IRule>
        {
            new FakeRule("fake-a", 5, true),
            new FakeRule("fake-miss", 100, false),
            new FakeRule("fake-b", 3, true),
        };

        List<string> lines = LinesOf(PrintRows(new List<LogRow> { CookieRow(1) }, rules));

        Assert.Contains("  Score: 8", lines);
        Assert.Contains("  Rules hit: \"fake-a\", \"fake-b\"", lines);
        // 8 is at or above the threshold (6).
        Assert.Contains("  Suspicious: yes", lines);
        Assert.DoesNotContain("  Suspicious: no", lines);
    }

    [Fact]
    public void ARow_IsOneLineWithAllSixteenFields()
    {
        LogRow row = new LogRow();
        row.Id = 1;
        row.TimeUtc = "2026-11-23T14:05:09.123Z";
        row.Method = "GET";
        row.Path = "/css/site.css";
        row.StatusCode = 200;
        row.DurationMs = 3.5;
        row.ClientIp = "127.0.0.1";
        row.UserAgent = "test-browser/1.0";
        row.Referer = "http://127.0.0.1/";
        row.AcceptLanguage = "sv-SE";
        row.Accept = "text/css";
        row.SecFetchMode = "no-cors";
        row.SecFetchDest = "style";
        row.VisitorId = CookieId;
        row.VisitorCookieSent = true;
        row.UserId = "1";

        List<string> lines = LinesOf(PrintRows(new List<LogRow> { row }, new List<IRule>()));

        string expected = "    Id=1 TimeUtc=\"2026-11-23T14:05:09.123Z\" Method=\"GET\" Path=\"/css/site.css\" " +
            "StatusCode=200 DurationMs=3.50 ClientIp=\"127.0.0.1\" UserAgent=\"test-browser/1.0\" " +
            "Referer=\"http://127.0.0.1/\" AcceptLanguage=\"sv-SE\" Accept=\"text/css\" SecFetchMode=\"no-cors\" " +
            "SecFetchDest=\"style\" VisitorId=\"" + CookieId + "\" VisitorCookieSent=true UserId=\"1\"";
        Assert.Contains(expected, lines);
    }

    [Fact]
    public void ARowWithNullsAndFalse_ShowsThemAsWords()
    {
        LogRow row = CurlRow(4);

        List<string> lines = LinesOf(PrintRows(new List<LogRow> { row }, new List<IRule>()));

        string expected = "    Id=4 TimeUtc=\"2026-11-23T14:05:09.123Z\" Method=\"GET\" Path=\"/\" " +
            "StatusCode=200 DurationMs=1.50 ClientIp=\"127.0.0.1\" UserAgent=null Referer=null AcceptLanguage=null " +
            "Accept=null SecFetchMode=null SecFetchDest=null VisitorId=\"ffffffffffffffffffffffffffffff04\" " +
            "VisitorCookieSent=false UserId=null";
        Assert.Contains(expected, lines);
    }

    [Fact]
    public void VisitorCookieSentNull_IsShownAsNull()
    {
        LogRow row = TestLogFile.MakeRow(1);

        string text = PrintRows(new List<LogRow> { row }, new List<IRule>());

        Assert.Contains(" VisitorCookieSent=null ", text);
    }

    [Fact]
    public void DurationMs_UsesAPoint_EvenOnASwedishMachine()
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
            LogRow row = CookieRow(1);
            row.DurationMs = 3.5;

            string text = PrintRows(new List<LogRow> { row }, new List<IRule>());

            Assert.Contains(" DurationMs=3.50 ", text);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    // A text that would clear the screen and start a fake line, if it reached a terminal unchanged.
    private static string Attack()
    {
        return (char)0x1B + "[2J" + (char)0x0D + (char)0x0A + "Score: 99";
    }

    private static LogRow AttackRow(bool cookie)
    {
        LogRow row = new LogRow();
        row.Id = 1;
        row.TimeUtc = Attack();
        row.Method = Attack();
        row.Path = Attack();
        row.StatusCode = 200;
        row.DurationMs = 1;
        row.ClientIp = Attack();
        row.UserAgent = Attack();
        row.Referer = Attack();
        row.AcceptLanguage = Attack();
        row.Accept = Attack();
        row.SecFetchMode = Attack();
        row.SecFetchDest = Attack();
        row.VisitorId = Attack();
        row.VisitorCookieSent = cookie;
        row.UserId = Attack();
        return row;
    }

    // Every character must be printable ASCII, except the line breaks the printer writes itself.
    // And the number of lines must be exactly the layout: a value could not add a line.
    // This catches any field (or rule name) that someone forgets to pass through SafeText.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AttackTextInEveryField_NeverReachesTheOutputRaw(bool cookie)
    {
        List<IRule> rules = new List<IRule> { new FakeRule(Attack(), 5, true) };

        string text = PrintRows(new List<LogRow> { AttackRow(cookie) }, rules);

        int lineBreaks = 0;
        foreach (char c in text)
        {
            if (c == '\n')
            {
                lineBreaks = lineBreaks + 1;
            }
            else
            {
                Assert.True(c >= ' ' && c <= '~', "Raw character " + ((int)c).ToString("X4") + " in the output");
            }
        }
        // Totals, blank, "Visit 1 of 1", Grouped by, Rows, Score, Rules hit, Suspicious, one row = 9 lines.
        Assert.Equal(9, lineBreaks);
        Assert.Contains("  Score: 5", LinesOf(text));
        Assert.Contains("  Suspicious: no", LinesOf(text));
        Assert.DoesNotContain("Score: 99\n", text);
    }

    [Fact]
    public void LinesEndWithNewlineOnly_NeverCarriageReturn()
    {
        string text = PrintRows(new List<LogRow> { CookieRow(1) }, new List<IRule>());

        Assert.DoesNotContain("\r", text);
        Assert.EndsWith("\n", text);
    }
}
