using System.Globalization;

namespace AgentTells.Sensor.Tests;

// The rule hits a visit that asks for 10 or more non-static addresses within 5 seconds.
// Static files (CSS, JS, images, fonts) are not counted: a browser loads many of them at once.
// The time is the row's TimeUtc text. A time that can not be read is not counted, and never crashes.
// All data here is invented.
public class TooFastRuleTests
{
    // Every test visit starts at this time.
    private static readonly DateTime Start = new DateTime(2026, 11, 24, 10, 0, 0, DateTimeKind.Utc);

    private static string TimeText(DateTime time)
    {
        return time.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
    }

    private static LogRow MakeRow(string path, string timeUtc)
    {
        LogRow row = new LogRow();
        row.Method = "GET";
        row.Path = path;
        row.StatusCode = 200;
        row.TimeUtc = timeUtc;
        row.ClientIp = "127.0.0.1";
        row.UserAgent = "test-agent";
        return row;
    }

    // count rows on "/products/1", "/products/2", ..., one every stepMs milliseconds.
    private static List<LogRow> MakePages(int count, double stepMs)
    {
        List<LogRow> rows = new List<LogRow>();
        for (int i = 0; i < count; i++)
        {
            DateTime time = Start.AddMilliseconds(i * stepMs);
            string path = "/products/" + (i + 1).ToString(CultureInfo.InvariantCulture);
            rows.Add(MakeRow(path, TimeText(time)));
        }
        return rows;
    }

    private static bool IsHit(List<LogRow> rows)
    {
        Visit visit = new Visit();
        visit.GroupedByCookie = false;
        visit.ClientIp = "127.0.0.1";
        visit.UserAgent = "test-agent";
        foreach (LogRow row in rows)
        {
            visit.Rows.Add(row);
        }
        TooFastRule rule = new TooFastRule();
        return rule.IsHit(visit);
    }

    // ---- Name, points, limits, null ----

    [Fact]
    public void Name_IsTooFast()
    {
        Assert.Equal("too-fast", new TooFastRule().Name);
    }

    [Fact]
    public void Points_IsThree()
    {
        Assert.Equal(3, new TooFastRule().Points);
        Assert.Equal(3, TooFastRule.PointsWhenHit);
    }

    [Fact]
    public void Limits_AreTenRowsInFiveSeconds()
    {
        Assert.Equal(10, TooFastRule.RowLimit);
        Assert.Equal(5, TooFastRule.WindowSeconds);
    }

    [Fact]
    public void NullVisit_Throws()
    {
        TooFastRule rule = new TooFastRule();

        Assert.Throws<ArgumentNullException>(() => rule.IsHit(null!));
    }

    // ---- Visits that hit ----

    [Fact]
    public void TenPages_AtTheSameMillisecond_Hits()
    {
        Assert.True(IsHit(MakePages(10, 0)));
    }

    [Fact]
    public void TenPages_InOneSecond_Hits()
    {
        Assert.True(IsHit(MakePages(10, 100)));
    }

    [Fact]
    public void TenPages_ExactlyFiveSecondsFromFirstToLast_Hits()
    {
        // 9 steps of 555.555... ms would not be exact, so: 9 rows at the start, the 10th exactly 5 s later.
        List<LogRow> rows = MakePages(9, 0);
        rows.Add(MakeRow("/privacy", TimeText(Start.AddSeconds(5))));

        Assert.True(IsHit(rows));
    }

    [Fact]
    public void FastPart_InsideASlowVisit_Hits()
    {
        // Slow at first, then 10 pages in 1 second. Only some 10 rows in a row need to be fast.
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow("/", TimeText(Start.AddMinutes(-10))));
        rows.Add(MakeRow("/privacy", TimeText(Start.AddMinutes(-5))));
        rows.AddRange(MakePages(10, 100));

        Assert.True(IsHit(rows));
    }

    [Fact]
    public void TenPages_InReverseLogOrder_Hits()
    {
        // Id order is not time order: the rule sorts by time itself.
        List<LogRow> rows = MakePages(10, 100);
        rows.Reverse();

        Assert.True(IsHit(rows));
    }

    [Fact]
    public void ScannerWith404s_AndOtherMethods_Hits()
    {
        // Any status and any method count: a scanner that only gets 404s is counted too.
        List<LogRow> rows = MakePages(10, 50);
        foreach (LogRow row in rows)
        {
            row.StatusCode = 404;
            row.Method = "POST";
        }

        Assert.True(IsHit(rows));
    }

    [Fact]
    public void HiddenPathProbes_AreCounted()
    {
        // "/.env" and "/wp-login.php" have a dot, but they are not static files.
        string[] probes =
        {
            "/admin", "/.env", "/wp-login.php", "/.git/config", "/xmlrpc.php",
            "/phpmyadmin", "/server-status", "/config.php", "/administrator", "/wp-admin",
        };
        List<LogRow> rows = new List<LogRow>();
        foreach (string probe in probes)
        {
            rows.Add(MakeRow(probe, TimeText(Start)));
        }

        Assert.True(IsHit(rows));
    }

    [Fact]
    public void FarApartExtremeTimes_NeverCrash_AndFastPartStillHits()
    {
        List<LogRow> rows = MakePages(10, 10);
        rows.Add(MakeRow("/", "0001-01-01T00:00:00.000Z"));
        rows.Add(MakeRow("/", "9999-12-31T23:59:59.999Z"));

        Assert.True(IsHit(rows));
    }

    // ---- Protection tests: visits that must NOT hit ----

    [Fact]
    public void NinePages_InOneMillisecond_DoesNotHit()
    {
        Assert.False(IsHit(MakePages(9, 0)));
    }

    [Fact]
    public void TenPages_JustOverFiveSeconds_DoesNotHit()
    {
        List<LogRow> rows = MakePages(9, 0);
        rows.Add(MakeRow("/privacy", TimeText(Start.AddMilliseconds(5001))));

        Assert.False(IsHit(rows));
    }

    [Fact]
    public void SlowVisit_OnePagePerTenSeconds_DoesNotHit()
    {
        Assert.False(IsHit(MakePages(30, 10000)));
    }

    [Fact]
    public void SlowVisit_InReverseLogOrder_DoesNotHit()
    {
        // Without sorting, "last - first" would be negative here and look fast.
        List<LogRow> rows = MakePages(10, 10000);
        rows.Reverse();

        Assert.False(IsHit(rows));
    }

    [Fact]
    public void BrowserLoadingStaticFiles_DoesNotHit()
    {
        // One page, then many CSS/JS/image files in 0.1 s: what every browser does.
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow("/", TimeText(Start)));
        string[] files =
        {
            "/css/site.css", "/lib/bootstrap/dist/css/bootstrap.min.css", "/js/site.js",
            "/lib/jquery/dist/jquery.min.js", "/lib/bootstrap/dist/js/bootstrap.bundle.min.js",
            "/favicon.ico", "/AgentTells.Shop.styles.css", "/img/logo.png", "/fonts/a.woff2", "/app.mjs",
        };
        foreach (string file in files)
        {
            rows.Add(MakeRow(file, TimeText(Start.AddMilliseconds(50))));
        }

        Assert.False(IsHit(rows));
    }

    [Fact]
    public void NinePagesAndOneCss_DoesNotHit()
    {
        List<LogRow> rows = MakePages(9, 0);
        rows.Add(MakeRow("/css/site.css", TimeText(Start)));

        Assert.False(IsHit(rows));
    }

    // One line per static ending, each also in upper case. Removing an ending turns its lines red.
    [Theory]
    [InlineData(".css")]
    [InlineData(".js")]
    [InlineData(".mjs")]
    [InlineData(".map")]
    [InlineData(".ico")]
    [InlineData(".png")]
    [InlineData(".jpg")]
    [InlineData(".jpeg")]
    [InlineData(".gif")]
    [InlineData(".svg")]
    [InlineData(".webp")]
    [InlineData(".woff")]
    [InlineData(".woff2")]
    [InlineData(".ttf")]
    public void TenStaticFiles_DoNotHit(string ending)
    {
        Assert.False(IsHit(MakeStaticFiles(ending)));
        // All ten in upper case too. Mixing cases in one visit would hide a case bug: only half would count.
        Assert.False(IsHit(MakeStaticFiles(ending.ToUpperInvariant())));
    }

    private static List<LogRow> MakeStaticFiles(string ending)
    {
        List<LogRow> rows = new List<LogRow>();
        for (int i = 0; i < 10; i++)
        {
            string number = i.ToString(CultureInfo.InvariantCulture);
            rows.Add(MakeRow("/files/a" + number + ending, TimeText(Start)));
        }
        return rows;
    }

    [Theory]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("2026-13-01T00:00:00.000Z")]
    [InlineData("2026-11-24T10:00:00.000+02:00")]
    [InlineData("2026-11-24 10:00:00")]
    [InlineData("2026-11-24T10:00:00Z")]
    [InlineData("2026-11-24T25:00:00.000Z")]
    public void UnreadableTimes_AreNotCounted_AndNeverCrash(string timeUtc)
    {
        List<LogRow> rows = new List<LogRow>();
        for (int i = 0; i < 10; i++)
        {
            rows.Add(MakeRow("/products/1", timeUtc));
        }

        Assert.False(IsHit(rows));
    }

    [Fact]
    public void NinePagesAndOneUnreadableTime_DoesNotHit()
    {
        List<LogRow> rows = MakePages(9, 0);
        rows.Add(MakeRow("/privacy", "garbage"));

        Assert.False(IsHit(rows));
    }

    [Fact]
    public void NullTimes_NeverCrash_AndDoNotHit()
    {
        List<LogRow> rows = MakePages(10, 0);
        foreach (LogRow row in rows)
        {
            row.TimeUtc = null!;
        }

        Assert.False(IsHit(rows));
    }

    [Fact]
    public void NullPaths_NeverCrash_AndDoNotHit()
    {
        List<LogRow> rows = MakePages(10, 0);
        foreach (LogRow row in rows)
        {
            row.Path = null!;
        }

        Assert.False(IsHit(rows));
    }

    [Fact]
    public void EmptyVisit_DoesNotHit()
    {
        Assert.False(IsHit(new List<LogRow>()));
    }

    [Fact]
    public void RowsNull_DoesNotHit()
    {
        TooFastRule rule = new TooFastRule();
        Visit visit = new Visit();
        visit.Rows = null!;

        Assert.False(rule.IsHit(visit));
    }
}
