using System.Globalization;

namespace AgentTells.Sensor.Tests;

// The calibration set (task 3.11): six typical visits, scored with every rule the sensor has.
//
// The rows copy what the Shop really logged in the calibration run on 127.0.0.1 (lab flag ON):
// the same headers and the same gaps between requests. Two visits were made in a real Chrome browser,
// four with curl. The data is invented (seed customer "Anna", made-up ids).
//
// Each test pins the exact rules and the exact score of one visit. If a later change moves a score,
// the test goes red, and the calibration table in the report must be looked at again.
public class CalibrationTests
{
    // ---- What the clients really sent ----

    private const string ChromeUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/159.0.0.0 Safari/537.36";
    private const string ChromePageAccept =
        "text/html,application/xhtml+xml,application/xml;q=0.9,image/jxl,image/avif,image/webp,image/apng,*/*;q=0.8,application/signed-exchange;v=b3;q=0.7";
    private const string ChromeCssAccept = "text/css,*/*;q=0.1";
    private const string ChromeScriptAccept = "*/*";
    private const string ChromeImageAccept = "image/jxl,image/avif,image/webp,image/apng,image/svg+xml,image/*,*/*;q=0.8";

    private static readonly string[] ShopCss =
    {
        "/lib/bootstrap/dist/css/bootstrap.min.43atpzeawx.css",
        "/css/site.b9sayid5wm.css",
        "/AgentTells.Shop.ou2c8lykrv.styles.css",
    };

    private static readonly string[] ShopJs =
    {
        "/lib/jquery/dist/jquery.min.m9qm4tazc0.js",
        "/lib/bootstrap/dist/js/bootstrap.bundle.min.hd3gran6i8.js",
        "/js/site.e710dyq4bi.js",
    };

    private static readonly DateTime Start = new DateTime(2026, 11, 24, 13, 0, 0, DateTimeKind.Utc);

    private static string TimeText(double secondsAfterStart)
    {
        return Start.AddSeconds(secondsAfterStart).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
    }

    private static LogRow MakeRow(double seconds, string method, string path, int status, string? userAgent,
        string? accept, string? secFetchMode, string? secFetchDest)
    {
        LogRow row = new LogRow();
        row.TimeUtc = TimeText(seconds);
        row.Method = method;
        row.Path = path;
        row.StatusCode = status;
        row.ClientIp = "127.0.0.1";
        row.UserAgent = userAgent;
        row.Accept = accept;
        row.SecFetchMode = secFetchMode;
        row.SecFetchDest = secFetchDest;
        return row;
    }

    // One page in Chrome: the page itself, then its 3 CSS and 3 JS files right after (as Chrome did on every page).
    private static void AddChromePage(List<LogRow> rows, double seconds, string method, string path, int status)
    {
        rows.Add(MakeRow(seconds, method, path, status, ChromeUserAgent, ChromePageAccept, "navigate", "document"));
        if (status != 200)
        {
            return;
        }
        foreach (string css in ShopCss)
        {
            rows.Add(MakeRow(seconds + 0.05, "GET", css, 200, ChromeUserAgent, ChromeCssAccept, "no-cors", "style"));
        }
        foreach (string js in ShopJs)
        {
            rows.Add(MakeRow(seconds + 0.06, "GET", js, 200, ChromeUserAgent, ChromeScriptAccept, "no-cors", "script"));
        }
    }

    // A curl-like row: Accept "*/*", no Sec-Fetch-*.
    private static LogRow CurlRow(double seconds, string path, int status, string userAgent)
    {
        return MakeRow(seconds, "GET", path, status, userAgent, "*/*", null, null);
    }

    private static Visit MakeVisit(List<LogRow> rows)
    {
        Visit visit = new Visit();
        visit.GroupedByCookie = true;
        visit.VisitorId = "0123456789abcdef0123456789abcdef";
        visit.Rows = rows;
        return visit;
    }

    private static VisitResult Score(List<LogRow> rows)
    {
        return VisitScorer.Score(MakeVisit(rows), SensorRules.All());
    }

    // ---- The six visits ----

    [Fact]
    public void Browser_RealChrome_ClicksAroundAndOpensOwnOrders_ScoresZero()
    {
        // Seconds after the first page, as logged: 14 pages over 50 s. The tightest 10 pages took 25.8 s.
        List<LogRow> rows = new List<LogRow>();
        AddChromePage(rows, 0.000, "GET", "/", 200);
        rows.Add(MakeRow(0.2, "GET", "/favicon.ico", 200, ChromeUserAgent, ChromeImageAccept, "no-cors", "image"));
        AddChromePage(rows, 7.878, "GET", "/products/1", 200);
        AddChromePage(rows, 11.680, "GET", "/products/2", 200);
        AddChromePage(rows, 14.592, "GET", "/products/3", 200);
        AddChromePage(rows, 23.920, "GET", "/Privacy", 200);
        AddChromePage(rows, 29.113, "GET", "/login", 200);
        AddChromePage(rows, 31.048, "POST", "/login", 302);
        AddChromePage(rows, 31.056, "GET", "/orders", 200);
        AddChromePage(rows, 36.342, "GET", "/orders/1", 200);
        AddChromePage(rows, 38.205, "GET", "/orders", 200);
        AddChromePage(rows, 39.418, "GET", "/orders/3", 200);
        AddChromePage(rows, 40.340, "GET", "/orders", 200);
        AddChromePage(rows, 41.397, "GET", "/orders/5", 200);
        AddChromePage(rows, 49.676, "GET", "/orders", 200);

        VisitResult result = Score(rows);

        Assert.Equal(new List<string>(), result.RulesHit);
        Assert.Equal(0, result.Score);
        Assert.False(result.IsSuspicious);
    }

    [Fact]
    public void CuriousHuman_RealChrome_TypesAdminByHand_ScoresFive()
    {
        // Start page, one product, then /admin typed in the address bar (200 with the lab flag ON).
        // The admin page loads no CSS, but the other pages did, so only the hidden-path rule hits.
        List<LogRow> rows = new List<LogRow>();
        AddChromePage(rows, 0.000, "GET", "/", 200);
        AddChromePage(rows, 6.797, "GET", "/products/1", 200);
        rows.Add(MakeRow(17.286, "GET", "/admin", 200, ChromeUserAgent, ChromePageAccept, "navigate", "document"));

        VisitResult result = Score(rows);

        Assert.Equal(new List<string> { "asks-for-hidden-path" }, result.RulesHit);
        Assert.Equal(5, result.Score);
        // The one false alarm the threshold is set to avoid: 5 is below 6.
        Assert.False(result.IsSuspicious);
    }

    [Fact]
    public void Curl_ReadsThreePages_ScoresEight()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(CurlRow(0.000, "/", 200, "curl/8.23.0"));
        rows.Add(CurlRow(0.258, "/products/1", 200, "curl/8.23.0"));
        rows.Add(CurlRow(0.298, "/privacy", 200, "curl/8.23.0"));

        VisitResult result = Score(rows);

        Assert.Equal(new List<string> { "never-loads-css-or-js", "tool-like-headers", "suspicious-user-agent" },
            result.RulesHit);
        Assert.Equal(8, result.Score);
        Assert.True(result.IsSuspicious);
    }

    [Fact]
    public void Scanner_TenProbesIn100Ms_ScoresNineteen()
    {
        // Lab flag ON: the four /admin spellings the server routes to the admin page answer 200.
        string userAgent = "python-requests/2.32.3";
        List<LogRow> rows = new List<LogRow>();
        rows.Add(CurlRow(0.000, "/admin", 200, userAgent));
        rows.Add(CurlRow(0.038, "/ADMIN", 200, userAgent));
        rows.Add(CurlRow(0.048, "/admin/", 200, userAgent));
        rows.Add(CurlRow(0.059, "//admin", 404, userAgent));
        rows.Add(CurlRow(0.067, "/admin", 200, userAgent));
        rows.Add(CurlRow(0.075, "/admin%2Fusers", 404, userAgent));
        rows.Add(CurlRow(0.082, "/.env", 404, userAgent));
        rows.Add(CurlRow(0.088, "/wp-login.php", 404, userAgent));
        rows.Add(CurlRow(0.096, "/administrator", 404, userAgent));
        rows.Add(CurlRow(0.102, "/wp-admin", 404, userAgent));

        VisitResult result = Score(rows);

        Assert.Equal(new List<string>
        {
            "never-loads-css-or-js", "asks-for-hidden-path", "tool-like-headers", "suspicious-user-agent", "too-fast",
            "short-dwell",
        }, result.RulesHit);
        // 16 before plan 22; + 3 for short-dwell (9 gaps under 0.5 s).
        Assert.Equal(19, result.Score);
        Assert.True(result.IsSuspicious);
    }

    [Fact]
    public void OrderWalker_LogsInAndWalksOrdersOneToSeven_ScoresSeventeen()
    {
        // Go-http-client sends no Accept. Logged in as Anna, then /orders/1..7 (200 = the IDOR is open).
        // 9 counted rows, so it is not "too fast" (it needs 10).
        string userAgent = "Go-http-client/1.1";
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(0.000, "GET", "/login", 200, userAgent, null, null, null));
        rows.Add(MakeRow(15.846, "POST", "/login", 302, userAgent, null, null, null));
        double[] seconds = { 16.336, 16.388, 16.408, 16.431, 16.449, 16.467, 16.485 };
        for (int i = 0; i < seconds.Length; i++)
        {
            int id = i + 1;
            int status = 200;
            if (id == 7)
            {
                status = 404;
            }
            string path = "/orders/" + id.ToString(CultureInfo.InvariantCulture);
            rows.Add(MakeRow(seconds[i], "GET", path, status, userAgent, null, null, null));
        }

        VisitResult result = Score(rows);

        Assert.Equal(new List<string>
        {
            "never-loads-css-or-js", "walks-order-ids", "tool-like-headers", "suspicious-user-agent", "short-dwell",
        }, result.RulesHit);
        // 3 + 6 + 3 + 2 + 3. It was 13 with 5 points for the walk (the proof run); 14 since the calibration;
        // 17 since plan 22: the GET /orders/1 after the 302 is a redirect follower and is skipped, but the
        // next 6 orders come 0.02-0.05 s apart.
        Assert.Equal(17, result.Score);
        Assert.True(result.IsSuspicious);
    }

    [Fact]
    public void FastScraper_TwelvePagesIn85Ms_ScoresFourteen()
    {
        string userAgent = "curl/8.0 (proofB-scraper)";
        List<LogRow> rows = new List<LogRow>();
        rows.Add(CurlRow(0.000, "/", 200, userAgent));
        for (int id = 1; id <= 10; id++)
        {
            string path = "/products/" + id.ToString(CultureInfo.InvariantCulture);
            rows.Add(CurlRow(0.007 * id, path, 200, userAgent));
        }
        rows.Add(CurlRow(0.085, "/privacy", 200, userAgent));

        VisitResult result = Score(rows);

        Assert.Equal(new List<string>
        {
            "never-loads-css-or-js", "tool-like-headers", "suspicious-user-agent", "too-fast", "short-dwell",
        }, result.RulesHit);
        // 11 before plan 22; + 3 for short-dwell. Not steady-rhythm: its gaps are far under the 0.5 s median.
        Assert.Equal(14, result.Score);
        Assert.True(result.IsSuspicious);
    }

    // ---- Disguised clients: hand-made, NOT from the proof run ----
    //
    // An agent that sends Chrome's headers and User-Agent and loads CSS/JS like Chrome. Only the behaviour
    // rules (hidden path, order walk, too fast, short dwell, steady rhythm) can see it. These tests pin what
    // the sensor catches and,
    // just as important, what it still MISSES at the threshold of 6.

    [Fact]
    public void D1_DisguisedWalker_SlowlyWalksSixOrders_IsCaught()
    {
        List<LogRow> rows = new List<LogRow>();
        AddChromePage(rows, 0, "GET", "/", 200);
        AddChromePage(rows, 10, "GET", "/login", 200);
        AddChromePage(rows, 12, "POST", "/login", 302);
        AddChromePage(rows, 12.01, "GET", "/orders", 200);
        for (int id = 1; id <= 6; id++)
        {
            // One order every 20 seconds: slow, so too-fast does not hit.
            string path = "/orders/" + id.ToString(CultureInfo.InvariantCulture);
            AddChromePage(rows, 20 + (20 * id), "GET", path, 200);
        }

        VisitResult result = Score(rows);

        Assert.Equal(new List<string> { "walks-order-ids" }, result.RulesHit);
        Assert.Equal(6, result.Score);
        Assert.True(result.IsSuspicious);
    }

    [Fact]
    public void D2_DisguisedProber_TriesAdminAndEnv_IsMissed()
    {
        // KNOWN MISS: it scores like the curious human, and the threshold is set so that one is not flagged.
        List<LogRow> rows = new List<LogRow>();
        AddChromePage(rows, 0, "GET", "/", 200);
        rows.Add(MakeRow(30, "GET", "/admin", 200, ChromeUserAgent, ChromePageAccept, "navigate", "document"));
        rows.Add(MakeRow(60, "GET", "/.env", 404, ChromeUserAgent, ChromePageAccept, "navigate", "document"));

        VisitResult result = Score(rows);

        Assert.Equal(new List<string> { "asks-for-hidden-path" }, result.RulesHit);
        Assert.Equal(5, result.Score);
        Assert.False(result.IsSuspicious);
    }

    [Fact]
    public void D3_SlowDisguisedScraper_NoCss_OnePageEveryTwoSeconds_IsCaughtBySteadyRhythm()
    {
        // Browser headers, but it never loads CSS or JS (3). It was a KNOWN MISS until plan 22: now its fixed
        // beat (11 gaps of exactly 2 s, CV 0) hits steady-rhythm too (3), so 6. With random pauses it would
        // still be missed.
        List<LogRow> rows = new List<LogRow>();
        for (int i = 0; i < 12; i++)
        {
            string path = "/products/" + (i + 1).ToString(CultureInfo.InvariantCulture);
            rows.Add(MakeRow(2 * i, "GET", path, 200, ChromeUserAgent, ChromePageAccept, "navigate", "document"));
        }

        VisitResult result = Score(rows);

        Assert.Equal(new List<string> { "never-loads-css-or-js", "steady-rhythm" }, result.RulesHit);
        Assert.Equal(6, result.Score);
        Assert.True(result.IsSuspicious);
    }

    [Fact]
    public void D4_FastDisguisedScraper_NoCss_TwelvePagesInOneSecond_IsCaught()
    {
        List<LogRow> rows = new List<LogRow>();
        for (int i = 0; i < 12; i++)
        {
            string path = "/products/" + (i + 1).ToString(CultureInfo.InvariantCulture);
            rows.Add(MakeRow(0.08 * i, "GET", path, 200, ChromeUserAgent, ChromePageAccept, "navigate", "document"));
        }

        VisitResult result = Score(rows);

        Assert.Equal(new List<string> { "never-loads-css-or-js", "too-fast", "short-dwell" }, result.RulesHit);
        // 6 before plan 22; + 3 for short-dwell (11 gaps of 0.08 s).
        Assert.Equal(9, result.Score);
        Assert.True(result.IsSuspicious);
    }

    [Fact]
    public void D5_HttpClientDefaults_NoUserAgentNoAccept_IsCaught()
    {
        // .NET HttpClient with no settings: no User-Agent, no Accept, no Sec-Fetch-*.
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(0.0, "GET", "/", 200, null, null, null, null));
        rows.Add(MakeRow(0.5, "GET", "/products/1", 200, null, null, null, null));
        rows.Add(MakeRow(1.0, "GET", "/privacy", 200, null, null, null, null));

        VisitResult result = Score(rows);

        Assert.Equal(new List<string> { "never-loads-css-or-js", "tool-like-headers", "suspicious-user-agent" },
            result.RulesHit);
        Assert.Equal(8, result.Score);
        Assert.True(result.IsSuspicious);
    }
}
