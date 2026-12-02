namespace AgentTells.Sensor.Tests;

// The one definition of a page load that every time rule uses: a non-static row with a readable time,
// sorted on time and then on Id. All data here is invented.
public class PageLoadsTests
{
    private static LogRow MakeRow(long id, string time, string method, string path, int status)
    {
        LogRow row = new LogRow();
        row.Id = id;
        row.TimeUtc = time;
        row.Method = method;
        row.Path = path;
        row.StatusCode = status;
        return row;
    }

    private static Visit MakeVisit(List<LogRow> rows)
    {
        Visit visit = new Visit();
        visit.Rows = rows;
        return visit;
    }

    [Fact]
    public void NullVisit_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => PageLoads.InTimeOrder(null!));
    }

    [Fact]
    public void RowsNull_GivesAnEmptyList()
    {
        Visit visit = new Visit();
        visit.Rows = null!;

        Assert.Empty(PageLoads.InTimeOrder(visit));
    }

    [Fact]
    public void CopiesTimeIdMethodAndStatus()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(7, "2026-12-01T06:16:39.159Z", "POST", "/login", 302));

        List<PageLoad> loads = PageLoads.InTimeOrder(MakeVisit(rows));

        Assert.Single(loads);
        Assert.Equal(new DateTime(2026, 12, 1, 6, 16, 39, 159, DateTimeKind.Utc), loads[0].Time);
        Assert.Equal(DateTimeKind.Utc, loads[0].Time.Kind);
        Assert.Equal(7, loads[0].Id);
        Assert.Equal("POST", loads[0].Method);
        Assert.Equal(302, loads[0].StatusCode);
    }

    [Fact]
    public void SortsOnTime_NotOnLogOrder()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, "2026-12-01T06:00:03.000Z", "GET", "/c", 200));
        rows.Add(MakeRow(2, "2026-12-01T06:00:01.000Z", "GET", "/a", 200));
        rows.Add(MakeRow(3, "2026-12-01T06:00:02.000Z", "GET", "/b", 200));

        List<PageLoad> loads = PageLoads.InTimeOrder(MakeVisit(rows));

        Assert.Equal(3, loads.Count);
        Assert.Equal(2, loads[0].Id);
        Assert.Equal(3, loads[1].Id);
        Assert.Equal(1, loads[2].Id);
    }

    [Fact]
    public void SameTime_KeepsIdOrder_EvenWhenTheRowsComeInAnotherOrder()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(9, "2026-12-01T06:00:01.000Z", "GET", "/orders", 200));
        rows.Add(MakeRow(8, "2026-12-01T06:00:01.000Z", "POST", "/login", 302));
        rows.Add(MakeRow(10, "2026-12-01T06:00:01.000Z", "GET", "/", 200));

        List<PageLoad> loads = PageLoads.InTimeOrder(MakeVisit(rows));

        Assert.Equal(8, loads[0].Id);
        Assert.Equal(9, loads[1].Id);
        Assert.Equal(10, loads[2].Id);
    }

    [Fact]
    public void StaticFiles_NullPaths_AndUnreadableTimes_AreLeftOut()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, "2026-12-01T06:00:01.000Z", "GET", "/", 200));
        rows.Add(MakeRow(2, "2026-12-01T06:00:01.050Z", "GET", "/css/site.css", 200));
        rows.Add(MakeRow(3, "2026-12-01T06:00:01.060Z", "GET", "/js/site.JS", 200));
        LogRow noPath = MakeRow(4, "2026-12-01T06:00:02.000Z", "GET", "/", 200);
        noPath.Path = null!;
        rows.Add(noPath);
        rows.Add(MakeRow(5, "yesterday", "GET", "/products/1", 200));
        LogRow noTime = MakeRow(6, "", "GET", "/products/2", 200);
        noTime.TimeUtc = null!;
        rows.Add(noTime);
        rows.Add(MakeRow(7, "2026-12-01T06:00:03.000Z", "GET", "/products/3", 404));

        List<PageLoad> loads = PageLoads.InTimeOrder(MakeVisit(rows));

        Assert.Equal(2, loads.Count);
        Assert.Equal(1, loads[0].Id);
        Assert.Equal(7, loads[1].Id);
    }

    [Theory]
    [InlineData("/css/site.css", true)]
    [InlineData("/lib/x.min.MAP", true)]
    [InlineData("/fonts/a.woff2", true)]
    [InlineData("/", false)]
    [InlineData("/products/1", false)]
    [InlineData("/admin", false)]
    public void IsStaticOrUnknown(string path, bool expected)
    {
        Assert.Equal(expected, PageLoads.IsStaticOrUnknown(path));
    }

    [Fact]
    public void IsStaticOrUnknown_NullPath_IsUnknown()
    {
        Assert.True(PageLoads.IsStaticOrUnknown(null));
    }

    [Theory]
    [InlineData("2026-12-01T06:00:01.000+02:00")]
    [InlineData("2026-13-01T06:00:01.000Z")]
    [InlineData("2026-12-01 06:00:01")]
    [InlineData("")]
    public void TryReadTime_OtherFormats_GiveFalse(string text)
    {
        DateTime time;
        Assert.False(PageLoads.TryReadTime(text, out time));
    }

    [Fact]
    public void TryReadTime_Null_GivesFalse()
    {
        DateTime time;
        Assert.False(PageLoads.TryReadTime(null, out time));
    }
}
