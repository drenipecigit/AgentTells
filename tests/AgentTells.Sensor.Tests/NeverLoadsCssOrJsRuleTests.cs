namespace AgentTells.Sensor.Tests;

// The rule hits a visit that got pages but never loaded any CSS or JS.
// All data here is invented. Paths look like the Shop's paths, but nothing is read from a real log.
public class NeverLoadsCssOrJsRuleTests
{
    private static LogRow MakeRow(string method, string path, int status)
    {
        LogRow row = new LogRow();
        row.Method = method;
        row.Path = path;
        row.StatusCode = status;
        row.ClientIp = "127.0.0.1";
        row.UserAgent = "test-agent";
        return row;
    }

    private static LogRow MakeBrowserRow(string path, string secFetchDest)
    {
        LogRow row = MakeRow("GET", path, 200);
        row.SecFetchDest = secFetchDest;
        row.SecFetchMode = "no-cors";
        if (secFetchDest == "document")
        {
            row.SecFetchMode = "navigate";
        }
        return row;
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
        NeverLoadsCssOrJsRule rule = new NeverLoadsCssOrJsRule();
        return rule.IsHit(MakeVisit(rows));
    }

    // ---- Name, points, null ----

    [Fact]
    public void Name_IsNeverLoadsCssOrJs()
    {
        Assert.Equal("never-loads-css-or-js", new NeverLoadsCssOrJsRule().Name);
    }

    [Fact]
    public void Points_IsThree()
    {
        Assert.Equal(3, new NeverLoadsCssOrJsRule().Points);
        Assert.Equal(3, NeverLoadsCssOrJsRule.PointsWhenHit);
    }

    [Fact]
    public void NullVisit_Throws()
    {
        NeverLoadsCssOrJsRule rule = new NeverLoadsCssOrJsRule();

        Assert.Throws<ArgumentNullException>(() => rule.IsHit(null!));
    }

    // ---- Visits that hit ----

    [Fact]
    public void CurlLikeVisit_ThreePagesNoCssOrJs_Hits()
    {
        LogRow first = MakeRow("GET", "/", 200);
        first.Accept = "*/*";
        LogRow second = MakeRow("GET", "/products/1", 200);
        second.Accept = "*/*";
        LogRow third = MakeRow("GET", "/", 200);
        third.Accept = "*/*";

        Assert.True(IsHit(first, second, third));
    }

    [Fact]
    public void OnePage_Hits()
    {
        Assert.True(IsHit(MakeRow("GET", "/", 200)));
    }

    [Fact]
    public void PageAndFavicon_Hits()
    {
        Assert.True(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/favicon.ico", 200)));
    }

    [Fact]
    public void PageAndCssMap_Hits()
    {
        // A .map ends with ".map", not ".css" or ".js". A browser only fetches maps with its developer tools open.
        Assert.True(IsHit(
            MakeRow("GET", "/", 200),
            MakeRow("GET", "/css/site.css.map", 200),
            MakeRow("GET", "/js/site.js.map", 200)));
    }

    [Theory]
    [InlineData(404)]
    [InlineData(500)]
    [InlineData(302)]
    public void PageAndCssThatFailed_Hits(int cssStatus)
    {
        // A made-up CSS path gives 404. It must not count, or "GET /x.css" alone would fool the rule.
        Assert.True(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/x.css", cssStatus)));
    }

    [Fact]
    public void PageWithSecFetchDestStyle_ButNoCssFile_Hits()
    {
        // The header alone does not count: it costs an attacker nothing to send it.
        LogRow page = MakeRow("GET", "/", 200);
        page.SecFetchDest = "style";
        LogRow other = MakeRow("GET", "/products/1", 200);
        other.SecFetchDest = "script";

        Assert.True(IsHit(page, other));
    }

    [Fact]
    public void LowercaseGet_IsAPage_Hits()
    {
        Assert.True(IsHit(MakeRow("get", "/", 200)));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(299)]
    public void StatusBoundaries_200And299_AreAPage_Hits(int status)
    {
        Assert.True(IsHit(MakeRow("GET", "/", status)));
    }

    [Fact]
    public void AllHeadersNull_Hits()
    {
        LogRow row = MakeRow("GET", "/", 200);
        row.ClientIp = null;
        row.UserAgent = null;
        row.Referer = null;
        row.AcceptLanguage = null;
        row.Accept = null;
        row.SecFetchMode = null;
        row.SecFetchDest = null;
        row.VisitorId = null;
        row.VisitorCookieSent = null;
        row.UserId = null;

        Assert.True(IsHit(row));
    }

    [Fact]
    public void DotInAFolderName_IsStillAPage_Hits()
    {
        // Only the last part of the path is checked for a dot.
        Assert.True(IsHit(MakeRow("GET", "/v1.2/products", 200)));
    }

    // ---- Visits that do not hit ----

    [Fact]
    public void BrowserLikeVisit_DoesNotHit()
    {
        Assert.False(IsHit(
            MakeBrowserRow("/", "document"),
            MakeBrowserRow("/css/site.b9sayid5wm.css", "style"),
            MakeBrowserRow("/lib/bootstrap/dist/css/bootstrap.min.css", "style"),
            MakeBrowserRow("/js/site.js", "script"),
            MakeBrowserRow("/products/1", "document"),
            MakeBrowserRow("/css/site.b9sayid5wm.css", "style"),
            MakeBrowserRow("/lib/bootstrap/dist/css/bootstrap.min.css", "style"),
            MakeBrowserRow("/js/site.js", "script")));
    }

    [Fact]
    public void PageAndOnlyCss_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/css/site.css", 200)));
    }

    [Fact]
    public void PageAndOnlyJs_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/js/site.js", 200)));
    }

    [Fact]
    public void PageAndMjs_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/js/module.mjs", 200)));
    }

    [Fact]
    public void UppercaseCss_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/CSS/SITE.CSS", 200)));
        Assert.False(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/js/Site.JS", 200)));
    }

    [Fact]
    public void CssWith304_DoesNotHit()
    {
        // The Shop sends no-cache, so a returning browser asks again and gets 304: it still has the CSS.
        Assert.False(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/css/site.css", 304)));
    }

    // The order in the log does not matter: "anywhere in the visit".
    [Fact]
    public void CssAfterSeveralPages_DoesNotHit()
    {
        Assert.False(IsHit(
            MakeRow("GET", "/", 200),
            MakeRow("GET", "/products/1", 200),
            MakeRow("GET", "/css/site.css", 200)));
    }

    [Fact]
    public void CssBeforeThePage_DoesNotHit()
    {
        Assert.False(IsHit(
            MakeRow("GET", "/css/site.css", 200),
            MakeRow("GET", "/", 200)));
    }

    [Fact]
    public void EmptyVisit_DoesNotHit()
    {
        Assert.False(IsHit());
    }

    [Fact]
    public void Only404s_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("GET", "/admin", 404), MakeRow("GET", "/nothing", 404)));
    }

    [Theory]
    [InlineData(199)]
    [InlineData(300)]
    public void StatusBoundaries_199And300_AreNotAPage(int status)
    {
        Assert.False(IsHit(MakeRow("GET", "/", status)));
    }

    [Fact]
    public void OnlyPost_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("POST", "/account/login", 200)));
    }

    [Fact]
    public void OnlyHead_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("HEAD", "/", 200)));
    }

    [Fact]
    public void OnlyFavicon_DoesNotHit()
    {
        Assert.False(IsHit(MakeRow("GET", "/favicon.ico", 200)));
    }

    [Fact]
    public void EmptyPath_IsNoPage()
    {
        Assert.False(IsHit(MakeRow("GET", "", 200)));
    }

    [Fact]
    public void PathWithoutLeadingSlash_IsNoPage()
    {
        Assert.False(IsHit(MakeRow("GET", "products", 200)));
    }

    [Fact]
    public void NullPath_NeverCrashes_AndIsNoPage()
    {
        // The reader never gives null here, but the property can be set to null in code.
        Assert.False(IsHit(MakeRow("GET", null!, 200)));
    }

    [Fact]
    public void PageAndARowWithNullPath_Hits()
    {
        // A row without a path is not CSS or JS, so it can not hide the page.
        Assert.True(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", null!, 200)));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(299)]
    public void CssStatusBoundaries_200And299_Count(int cssStatus)
    {
        Assert.False(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/css/site.css", cssStatus)));
    }

    [Theory]
    [InlineData(199)]
    [InlineData(300)]
    public void CssStatusBoundaries_199And300_DoNotCount(int cssStatus)
    {
        Assert.True(IsHit(MakeRow("GET", "/", 200), MakeRow("GET", "/css/site.css", cssStatus)));
    }

    [Fact]
    public void NullMethod_NeverCrashes()
    {
        Assert.False(IsHit(MakeRow(null!, "/", 200)));
    }

    [Fact]
    public void RowsNull_DoesNotHit_AndDoesNotCrash()
    {
        Visit visit = new Visit();
        visit.Rows = null!;

        Assert.False(new NeverLoadsCssOrJsRule().IsHit(visit));
    }
}
