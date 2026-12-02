using System.Globalization;

namespace AgentTells.Sensor.Tests;

// The rule counts gaps shorter than 0.5 s between page loads and hits at 5 of them.
// A GET that follows a 3xx answer is a browser following a redirect, not a click, so that gap is skipped.
// All data here is invented.
public class ShortDwellRuleTests
{
    private static readonly DateTime Start = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    // Rounded to whole milliseconds first. Without it, 2 * 0.499 can become 0.99799... s, which the "fff"
    // format cuts to 0.997 - and a gap that should be 0.499 s becomes 0.500 s.
    private static string TimeText(double seconds)
    {
        double milliseconds = Math.Round(seconds * 1000);
        return Start.AddMilliseconds(milliseconds).ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
    }

    private static LogRow MakeRow(long id, double seconds, string method, string path, int status)
    {
        LogRow row = new LogRow();
        row.Id = id;
        row.TimeUtc = TimeText(seconds);
        row.Method = method;
        row.Path = path;
        row.StatusCode = status;
        return row;
    }

    // count GET pages, the first at 0 s, then one every stepSeconds.
    private static List<LogRow> MakePages(int count, double stepSeconds)
    {
        List<LogRow> rows = new List<LogRow>();
        for (int i = 0; i < count; i++)
        {
            string path = "/products/" + (i + 1).ToString(CultureInfo.InvariantCulture);
            rows.Add(MakeRow(i + 1, i * stepSeconds, "GET", path, 200));
        }
        return rows;
    }

    private static bool IsHit(List<LogRow> rows)
    {
        Visit visit = new Visit();
        visit.Rows = rows;
        return new ShortDwellRule().IsHit(visit);
    }

    // ---- Name, points, limits, null ----

    [Fact]
    public void Name_IsShortDwell()
    {
        Assert.Equal("short-dwell", new ShortDwellRule().Name);
    }

    [Fact]
    public void Points_IsThree()
    {
        Assert.Equal(3, new ShortDwellRule().Points);
        Assert.Equal(3, ShortDwellRule.PointsWhenHit);
    }

    [Fact]
    public void Limits_AreFiveGapsUnderHalfASecond()
    {
        Assert.Equal(500, ShortDwellRule.ShortGapMilliseconds);
        Assert.Equal(5, ShortDwellRule.GapLimit);
    }

    [Fact]
    public void NullVisit_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ShortDwellRule().IsHit(null!));
    }

    [Fact]
    public void RowsNull_DoesNotHit()
    {
        Visit visit = new Visit();
        visit.Rows = null!;
        Assert.False(new ShortDwellRule().IsHit(visit));
    }

    [Fact]
    public void EmptyVisit_DoesNotHit()
    {
        Assert.False(IsHit(new List<LogRow>()));
    }

    // ---- How many short gaps ----

    [Fact]
    public void FiveShortGaps_Hits()
    {
        // 6 pages, 0.1 s apart = 5 short gaps.
        Assert.True(IsHit(MakePages(6, 0.1)));
    }

    [Fact]
    public void FourShortGaps_DoesNotHit()
    {
        Assert.False(IsHit(MakePages(5, 0.1)));
    }

    [Fact]
    public void ShortGaps_SpreadOutInASlowVisit_AreAllCounted()
    {
        // Pairs of fast pages, with 10 s between the pairs: 5 short gaps in all.
        List<LogRow> rows = new List<LogRow>();
        for (int i = 0; i < 5; i++)
        {
            rows.Add(MakeRow(2 * i + 1, 10 * i, "GET", "/a", 200));
            rows.Add(MakeRow(2 * i + 2, 10 * i + 0.2, "GET", "/b", 200));
        }
        Assert.True(IsHit(rows));
    }

    [Fact]
    public void GapOfExactlyHalfASecond_IsNotShort()
    {
        Assert.False(IsHit(MakePages(6, 0.5)));
    }

    [Fact]
    public void GapJustUnderHalfASecond_IsShort()
    {
        Assert.True(IsHit(MakePages(6, 0.499)));
    }

    [Fact]
    public void AllPagesAtTheSameMillisecond_Hits()
    {
        Assert.True(IsHit(MakePages(6, 0)));
    }

    [Fact]
    public void SlowHuman_OnePageEverySecond_DoesNotHit()
    {
        Assert.False(IsHit(MakePages(30, 1.0)));
    }

    [Fact]
    public void RowsInReverseLogOrder_AreSortedOnTime()
    {
        // The times are 0, 0.1, ... but the log order is backwards. Sorted, they are 5 short gaps.
        List<LogRow> rows = MakePages(6, 0.1);
        rows.Reverse();
        Assert.True(IsHit(rows));
    }

    [Fact]
    public void NotFoundAndOtherMethods_AreCounted()
    {
        // A scanner that only gets 404s, with POST and HEAD too.
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, 0.0, "GET", "/.env", 404));
        rows.Add(MakeRow(2, 0.1, "POST", "/login", 400));
        rows.Add(MakeRow(3, 0.2, "HEAD", "/admin", 404));
        rows.Add(MakeRow(4, 0.3, "GET", "/wp-admin", 404));
        rows.Add(MakeRow(5, 0.4, "GET", "/.git/config", 404));
        rows.Add(MakeRow(6, 0.5, "GET", "/flag", 404));
        Assert.True(IsHit(rows));
    }

    // ---- What is not a page load ----

    [Fact]
    public void BrowserLoadingStaticFiles_RightAfterEachPage_DoesNotHit()
    {
        // 3 pages, 2 s apart, each followed by 6 CSS/JS files 0.05 s later. Only pages are counted.
        List<LogRow> rows = new List<LogRow>();
        long id = 1;
        for (int page = 0; page < 3; page++)
        {
            double at = page * 2.0;
            rows.Add(MakeRow(id, at, "GET", "/products/1", 200));
            id = id + 1;
            for (int file = 0; file < 3; file++)
            {
                rows.Add(MakeRow(id, at + 0.05, "GET", "/css/site.css", 200));
                id = id + 1;
                rows.Add(MakeRow(id, at + 0.06, "GET", "/js/site.js", 200));
                id = id + 1;
            }
        }
        Assert.False(IsHit(rows));
    }

    [Fact]
    public void UnreadableTimes_AreNotCounted_AndNeverCrash()
    {
        List<LogRow> rows = MakePages(6, 0.1);
        rows[5].TimeUtc = "yesterday";
        Assert.False(IsHit(rows));
    }

    [Fact]
    public void NullPathsAndTimes_NeverCrash()
    {
        List<LogRow> rows = MakePages(6, 0.1);
        rows[2].Path = null!;
        rows[3].TimeUtc = null!;
        Assert.False(IsHit(rows));
    }

    // ---- Redirects ----

    [Theory]
    [InlineData(300)]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(303)]
    [InlineData(307)]
    [InlineData(399)]
    public void GetRightAfterA3xx_IsNotCounted(int redirectStatus)
    {
        // 4 short gaps between normal pages, plus one GET that follows a redirect 0.05 s later.
        List<LogRow> rows = MakePages(5, 0.1);
        rows.Add(MakeRow(6, 5.0, "POST", "/login", redirectStatus));
        rows.Add(MakeRow(7, 5.05, "GET", "/orders", 200));
        Assert.False(IsHit(rows));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(299)]
    [InlineData(400)]
    [InlineData(404)]
    public void GetRightAfterANon3xx_IsCounted(int status)
    {
        List<LogRow> rows = MakePages(5, 0.1);
        rows.Add(MakeRow(6, 5.0, "POST", "/login", status));
        rows.Add(MakeRow(7, 5.05, "GET", "/orders", 200));
        Assert.True(IsHit(rows));
    }

    [Fact]
    public void PostRightAfterA3xx_IsCounted()
    {
        // Only a GET can be a browser following a redirect.
        List<LogRow> rows = MakePages(5, 0.1);
        rows.Add(MakeRow(6, 5.0, "GET", "/old", 302));
        rows.Add(MakeRow(7, 5.05, "POST", "/login", 200));
        Assert.True(IsHit(rows));
    }

    [Fact]
    public void LowerCaseGet_AfterA3xx_IsAlsoARedirectFollower()
    {
        List<LogRow> rows = MakePages(5, 0.1);
        rows.Add(MakeRow(6, 5.0, "POST", "/login", 302));
        rows.Add(MakeRow(7, 5.05, "get", "/orders", 200));
        Assert.False(IsHit(rows));
    }

    [Fact]
    public void OnlyTheGapIntoTheFollower_IsSkipped_NotTheGapAfterIt()
    {
        // 4 short gaps, then POST 302 -> GET (skipped) -> a fast click 0.1 s later (counted): 5.
        List<LogRow> rows = MakePages(5, 0.1);
        rows.Add(MakeRow(6, 5.0, "POST", "/login", 302));
        rows.Add(MakeRow(7, 5.05, "GET", "/orders", 200));
        rows.Add(MakeRow(8, 5.15, "GET", "/orders/1", 200));
        Assert.True(IsHit(rows));
    }

    [Fact]
    public void HumanWhoLogsInAndOutFiveTimes_IsNotAFalseAlarm()
    {
        // Synthetic: a person who logs in and out, reading for 3-4 s in between. Every POST answers 302 and
        // the browser follows it within 0.05 s. That is 5 very short gaps, and none of them is a click.
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, 0.0, "GET", "/login", 200));
        rows.Add(MakeRow(2, 3.0, "POST", "/login", 302));
        rows.Add(MakeRow(3, 3.04, "GET", "/orders", 200));
        rows.Add(MakeRow(4, 7.0, "POST", "/logout", 302));
        rows.Add(MakeRow(5, 7.05, "GET", "/", 200));
        rows.Add(MakeRow(6, 10.0, "GET", "/login", 200));
        rows.Add(MakeRow(7, 13.0, "POST", "/login", 302));
        rows.Add(MakeRow(8, 13.04, "GET", "/orders", 200));
        rows.Add(MakeRow(9, 17.0, "POST", "/logout", 302));
        rows.Add(MakeRow(10, 17.04, "GET", "/", 200));
        rows.Add(MakeRow(11, 20.0, "GET", "/login", 200));
        rows.Add(MakeRow(12, 23.0, "POST", "/login", 302));
        rows.Add(MakeRow(13, 23.05, "GET", "/orders", 200));
        Assert.False(IsHit(rows));
    }
}
