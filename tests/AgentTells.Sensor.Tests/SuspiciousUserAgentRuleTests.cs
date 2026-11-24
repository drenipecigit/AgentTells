namespace AgentTells.Sensor.Tests;

// The rule hits a visit with at least one request whose User-Agent names a tool or a headless browser
// (curl, python-requests, HeadlessChrome, ...), or that sent no User-Agent, or an empty one.
// All data here is invented. The tool User-Agents look like what those tools really send.
public class SuspiciousUserAgentRuleTests
{
    private const string Chrome =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
    private const string Firefox =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:133.0) Gecko/20100101 Firefox/133.0";
    private const string Safari =
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Safari/605.1.15";
    private const string Edge =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 Edg/131.0.0.0";
    private const string AndroidChrome =
        "Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Mobile Safari/537.36";

    private static LogRow MakeRow(string? userAgent)
    {
        LogRow row = new LogRow();
        row.Method = "GET";
        row.Path = "/";
        row.StatusCode = 200;
        row.ClientIp = "127.0.0.1";
        row.UserAgent = userAgent;
        return row;
    }

    private static Visit MakeVisit(params LogRow[] rows)
    {
        Visit visit = new Visit();
        visit.GroupedByCookie = true;
        visit.VisitorId = "0123456789abcdef0123456789abcdef";
        foreach (LogRow row in rows)
        {
            visit.Rows.Add(row);
        }
        return visit;
    }

    private static bool IsHit(params LogRow[] rows)
    {
        SuspiciousUserAgentRule rule = new SuspiciousUserAgentRule();
        return rule.IsHit(MakeVisit(rows));
    }

    // ---- Name, points, null ----

    [Fact]
    public void Name_IsSuspiciousUserAgent()
    {
        Assert.Equal("suspicious-user-agent", new SuspiciousUserAgentRule().Name);
    }

    [Fact]
    public void Points_IsTwo()
    {
        Assert.Equal(2, new SuspiciousUserAgentRule().Points);
        Assert.Equal(2, SuspiciousUserAgentRule.PointsWhenHit);
    }

    [Fact]
    public void NullVisit_Throws()
    {
        SuspiciousUserAgentRule rule = new SuspiciousUserAgentRule();

        Assert.Throws<ArgumentNullException>(() => rule.IsHit(null!));
    }

    // ---- Visits that hit ----

    // One line per list entry. Each line matches only its own entry, so removing an entry turns
    // exactly its line red.
    [Theory]
    [InlineData("curl/8.5.0")]
    [InlineData("Wget/1.21.4")]
    [InlineData("python-requests/2.32.3")]
    [InlineData("Python-urllib/3.12")]
    [InlineData("Python/3.12 aiohttp/3.9.5")]
    [InlineData("python-httpx/0.27.0")]
    [InlineData("Go-http-client/1.1")]
    [InlineData("Java/17.0.2")]
    [InlineData("okhttp/4.12.0")]
    [InlineData("libwww-perl/6.72")]
    [InlineData("node-fetch/1.0 (+https://github.com/bitinn/node-fetch)")]
    [InlineData("axios/1.7.2")]
    [InlineData("Scrapy/2.11.2 (+https://scrapy.org)")]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/131.0.0.0 Safari/537.36")]
    [InlineData("Mozilla/5.0 (Unknown; Linux x86_64) AppleWebKit/538.1 (KHTML, like Gecko) PhantomJS/2.1.1 Safari/538.1")]
    public void ToolUserAgent_Hits(string userAgent)
    {
        Assert.True(IsHit(MakeRow(userAgent)));
    }

    [Theory]
    [InlineData("CURL/8.5.0")]
    [InlineData("Curl/8.5.0")]
    [InlineData("GO-HTTP-CLIENT/1.1")]
    public void AnyCase_Hits(string userAgent)
    {
        Assert.True(IsHit(MakeRow(userAgent)));
    }

    [Fact]
    public void NoUserAgent_Hits()
    {
        Assert.True(IsHit(MakeRow(null)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void EmptyUserAgent_Hits(string userAgent)
    {
        Assert.True(IsHit(MakeRow(userAgent)));
    }

    [Fact]
    public void OneToolRow_AmongBrowserRows_Hits()
    {
        // A cookie visit can hold rows with different User-Agents. One is enough.
        Assert.True(IsHit(MakeRow(Chrome), MakeRow(Chrome), MakeRow("curl/8.5.0")));
    }

    [Fact]
    public void KnownFalseHit_CurlInsideAnotherWord_Hits()
    {
        // Not wanted, but how substring matching works: "curly" contains "curl". Written down, not hidden.
        Assert.True(IsHit(MakeRow("Mozilla/5.0 CurlyBrowser/1.0")));
    }

    // ---- Protection tests: visits that must NOT hit ----

    [Theory]
    [InlineData(Chrome)]
    [InlineData(Firefox)]
    [InlineData(Safari)]
    [InlineData(Edge)]
    [InlineData(AndroidChrome)]
    public void BrowserUserAgent_DoesNotHit(string userAgent)
    {
        Assert.False(IsHit(MakeRow(userAgent), MakeRow(userAgent)));
    }

    [Fact]
    public void UnknownName_DoesNotHit()
    {
        // A made-up name is not on the list. Every tool can send any User-Agent.
        Assert.False(IsHit(MakeRow("my-own-agent/1.0")));
    }

    [Fact]
    public void EmptyVisit_DoesNotHit()
    {
        Assert.False(IsHit());
    }

    [Fact]
    public void RowsNull_DoesNotHit()
    {
        SuspiciousUserAgentRule rule = new SuspiciousUserAgentRule();
        Visit visit = MakeVisit();
        visit.Rows = null!;

        Assert.False(rule.IsHit(visit));
    }
}
