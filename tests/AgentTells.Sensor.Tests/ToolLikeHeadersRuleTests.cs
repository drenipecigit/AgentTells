namespace AgentTells.Sensor.Tests;

// The rule hits a visit with at least one request that has tool-like headers:
// Accept is "*/*", empty or not sent, AND neither Sec-Fetch-Mode nor Sec-Fetch-Dest was sent.
// curl, wget and python-requests send "Accept: */*"; .NET HttpClient and Go send no Accept at all.
// None of them send Sec-Fetch-*. A browser always sends a browser Accept or Sec-Fetch-* (or both).
// All data here is invented.
public class ToolLikeHeadersRuleTests
{
    private static LogRow MakeRow(string? accept, string? secFetchMode, string? secFetchDest)
    {
        LogRow row = new LogRow();
        row.Method = "GET";
        row.Path = "/";
        row.StatusCode = 200;
        row.ClientIp = "127.0.0.1";
        row.UserAgent = "test-agent";
        row.Accept = accept;
        row.SecFetchMode = secFetchMode;
        row.SecFetchDest = secFetchDest;
        return row;
    }

    private static LogRow BrowserPage()
    {
        return MakeRow("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8", "navigate", "document");
    }

    private static LogRow BrowserCss()
    {
        return MakeRow("text/css,*/*;q=0.1", "no-cors", "style");
    }

    private static Visit MakeVisit(params LogRow[] rows)
    {
        Visit visit = new Visit();
        visit.GroupedByCookie = false;
        visit.ClientIp = "127.0.0.1";
        visit.UserAgent = "test-agent";
        foreach (LogRow row in rows)
        {
            visit.Rows.Add(row);
        }
        return visit;
    }

    private static bool IsHit(params LogRow[] rows)
    {
        ToolLikeHeadersRule rule = new ToolLikeHeadersRule();
        return rule.IsHit(MakeVisit(rows));
    }

    // ---- Name, points, null ----

    [Fact]
    public void Name_IsToolLikeHeaders()
    {
        Assert.Equal("tool-like-headers", new ToolLikeHeadersRule().Name);
    }

    [Fact]
    public void Points_IsThree()
    {
        Assert.Equal(3, new ToolLikeHeadersRule().Points);
        Assert.Equal(3, ToolLikeHeadersRule.PointsWhenHit);
    }

    [Fact]
    public void NullVisit_Throws()
    {
        ToolLikeHeadersRule rule = new ToolLikeHeadersRule();

        Assert.Throws<ArgumentNullException>(() => rule.IsHit(null!));
    }

    // ---- Visits that hit ----

    [Fact]
    public void CurlLike_AcceptStarStar_NoSecFetch_Hits()
    {
        Assert.True(IsHit(MakeRow("*/*", null, null)));
    }

    [Fact]
    public void HttpClientLike_NoAcceptAtAll_Hits()
    {
        Assert.True(IsHit(MakeRow(null, null, null)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" */* ")]
    public void EmptyOrPaddedAccept_Hits(string accept)
    {
        Assert.True(IsHit(MakeRow(accept, null, null)));
    }

    [Fact]
    public void SecFetchSentEmpty_CountsAsNotSent_Hits()
    {
        Assert.True(IsHit(MakeRow("*/*", "", "")));
    }

    [Fact]
    public void OneToolRow_AmongBrowserRows_Hits()
    {
        Assert.True(IsHit(BrowserPage(), BrowserCss(), MakeRow("*/*", null, null)));
    }

    [Fact]
    public void ScannerWithOnly404s_Hits()
    {
        // Any status counts, so a scanner that only gets 404s is seen too.
        LogRow probe = MakeRow("*/*", null, null);
        probe.Path = "/admin";
        probe.StatusCode = 404;

        Assert.True(IsHit(probe));
    }

    [Fact]
    public void OtherMethod_Hits()
    {
        LogRow post = MakeRow(null, null, null);
        post.Method = "POST";

        Assert.True(IsHit(post));
    }

    // ---- Protection tests: visits that must NOT hit ----

    [Fact]
    public void BrowserPageAndCss_DoesNotHit()
    {
        Assert.False(IsHit(BrowserPage(), BrowserCss()));
    }

    [Fact]
    public void ScriptFetch_StarStarButCorsMode_DoesNotHit()
    {
        // fetch() in a page sends "Accept: */*", but also Sec-Fetch-Mode: cors and Sec-Fetch-Dest: empty.
        Assert.False(IsHit(MakeRow("*/*", "cors", "empty")));
    }

    [Fact]
    public void StarStar_WithOnlySecFetchMode_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("*/*", "no-cors", null)));
    }

    [Fact]
    public void StarStar_WithOnlySecFetchDest_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("*/*", null, "image")));
    }

    [Fact]
    public void NoAccept_WithSecFetch_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow(null, "navigate", "document")));
    }

    [Theory]
    [InlineData("text/html")]
    [InlineData("*/*;q=0.8")]
    [InlineData("*/*, text/html")]
    [InlineData("application/json")]
    public void OtherAccept_WithoutSecFetch_DoesNotHit(string accept)
    {
        // Only exactly "*/*" (or nothing) is tool-like. "*/*;q=0.8" is a known way around the rule.
        Assert.False(IsHit(MakeRow(accept, null, null)));
    }

    [Fact]
    public void EmptyVisit_DoesNotHit()
    {
        Assert.False(IsHit());
    }

    [Fact]
    public void RowsNull_DoesNotHit()
    {
        ToolLikeHeadersRule rule = new ToolLikeHeadersRule();
        Visit visit = MakeVisit();
        visit.Rows = null!;

        Assert.False(rule.IsHit(visit));
    }
}
