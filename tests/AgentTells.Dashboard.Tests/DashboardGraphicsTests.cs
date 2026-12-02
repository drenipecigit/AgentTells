using AgentTells.Sensor;

namespace AgentTells.Dashboard.Tests;

// The numbers behind the SVG pictures: bar widths, dot positions and the rule chart.
// The page only writes these numbers into SVG attributes. Every number is computed here, never read from the log.
public class DashboardGraphicsTests
{
    // ---- Score bar ----

    [Fact]
    public void MaxScore_IsTheSumOfEveryRulesPoints()
    {
        int sum = 0;
        foreach (IRule rule in SensorRules.All())
        {
            sum = sum + rule.Points;
        }

        Assert.Equal(sum, DashboardGraphics.MaxScore());
        // 22 with six rules; 28 since short-dwell and steady-rhythm (3 points each, plan 22).
        Assert.Equal(28, DashboardGraphics.MaxScore());
    }

    // 220 units for 28 points, rounded down (integer division): score * 220 / 28.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 7)]
    [InlineData(6, 47)]
    [InlineData(8, 62)]
    [InlineData(22, 172)]
    [InlineData(28, 220)]
    public void BarWidth_IsScoreTimes220Over28_RoundedDown_WithTodaysRules(int score, int expected)
    {
        Assert.Equal(expected, DashboardGraphics.BarWidth(score));
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(29, 220)]
    [InlineData(1000, 220)]
    public void BarWidth_StaysInsideTheBar(int score, int expected)
    {
        Assert.Equal(expected, DashboardGraphics.BarWidth(score));
    }

    [Fact]
    public void ThresholdMarker_SitsWhereThatScoreEnds()
    {
        // 6 * 220 / 28 = 47.1 -> 47.
        Assert.Equal(47, DashboardGraphics.BarWidth(Suspicion.FromScore));
    }

    // ---- Time ----

    [Fact]
    public void TryReadTime_ReadsTheShopsFormat_AsUtc()
    {
        DateTime time;
        bool read = DashboardGraphics.TryReadTime("2026-11-23T14:05:09.123Z", out time);

        Assert.True(read);
        Assert.Equal(new DateTime(2026, 11, 23, 14, 5, 9, 123, DateTimeKind.Utc), time);
        Assert.Equal(DateTimeKind.Utc, time.Kind);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2026-11-23T14:05:09Z")]
    [InlineData("2026-11-23T14:05:09.123+02:00")]
    [InlineData("2026-13-23T14:05:09.123Z")]
    [InlineData("<script>alert(1)</script>")]
    public void TryReadTime_RefusesEverythingElse(string? text)
    {
        DateTime time;
        Assert.False(DashboardGraphics.TryReadTime(text, out time));
    }

    // ---- Timeline ----

    private static LogRow Row(long id, string? time, int status)
    {
        LogRow row = new LogRow();
        row.Id = id;
        row.TimeUtc = time!;
        row.StatusCode = status;
        return row;
    }

    [Fact]
    public void TimelineDots_FirstAtTheLeft_LastAtTheRight_OthersInBetween()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-11-23T14:05:00.000Z", 200));
        rows.Add(Row(2, "2026-11-23T14:05:10.000Z", 200));
        rows.Add(Row(3, "2026-11-23T14:05:05.000Z", 200));

        List<TimelineDot> dots = DashboardGraphics.TimelineDots(rows);

        Assert.Equal(3, dots.Count);
        Assert.Equal(10, dots[0].X);
        Assert.Equal(590, dots[1].X);
        Assert.Equal(300, dots[2].X);
        Assert.Same(rows[2], dots[2].Row);
    }

    [Fact]
    public void TimelineDots_AllAtTheSameTime_AreAllAtTheLeft()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-11-23T14:05:00.000Z", 200));
        rows.Add(Row(2, "2026-11-23T14:05:00.000Z", 200));

        List<TimelineDot> dots = DashboardGraphics.TimelineDots(rows);

        Assert.Equal(10, dots[0].X);
        Assert.Equal(10, dots[1].X);
    }

    [Fact]
    public void TimelineDots_LeaveOutRowsWithoutAReadableTime_AndCountThem()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-11-23T14:05:00.000Z", 200));
        rows.Add(Row(2, "not a time", 200));
        rows.Add(Row(3, null, 200));
        rows.Add(Row(4, "2026-11-23T14:05:01.000Z", 200));

        List<TimelineDot> dots = DashboardGraphics.TimelineDots(rows);

        Assert.Equal(2, dots.Count);
        Assert.Equal(1, dots[0].Row.Id);
        Assert.Equal(4, dots[1].Row.Id);
        Assert.Equal(2, DashboardGraphics.UnreadableTimes(rows));
    }

    [Theory]
    [InlineData(200, "ok")]
    [InlineData(304, "ok")]
    [InlineData(399, "ok")]
    [InlineData(400, "fel")]
    [InlineData(404, "fel")]
    [InlineData(500, "fel")]
    public void TimelineDots_ErrorsHaveTheirOwnClass(int status, string expected)
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-11-23T14:05:00.000Z", status));

        Assert.Equal(expected, DashboardGraphics.TimelineDots(rows)[0].Kind);
    }

    [Fact]
    public void SpanText_IsTheTimeBetweenFirstAndLast_InSeconds()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-11-23T14:05:12.500Z", 200));
        rows.Add(Row(2, "2026-11-23T14:05:00.000Z", 200));

        Assert.Equal("12.5 s", DashboardGraphics.SpanText(rows));
    }

    [Fact]
    public void SpanText_NoReadableTime_IsZero()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "x", 200));

        Assert.Equal("0.0 s", DashboardGraphics.SpanText(rows));
        Assert.Empty(DashboardGraphics.TimelineDots(rows));
    }

    // ---- Rule chart ----

    private static VisitResult Result(params string[] rulesHit)
    {
        VisitResult result = new VisitResult();
        foreach (string name in rulesHit)
        {
            result.RulesHit.Add(name);
        }
        return result;
    }

    [Fact]
    public void RuleCounts_OneLinePerRule_InTheSensorsOrder_WithTheNumberOfVisits()
    {
        List<VisitResult> results = new List<VisitResult>();
        results.Add(Result("never-loads-css-or-js", "asks-for-hidden-path"));
        results.Add(Result("asks-for-hidden-path"));
        results.Add(Result());

        List<RuleCount> counts = DashboardGraphics.RuleCounts(results);

        List<IRule> rules = SensorRules.All();
        Assert.Equal(rules.Count, counts.Count);
        for (int i = 0; i < rules.Count; i++)
        {
            Assert.Equal(rules[i].Name, counts[i].Name);
        }
        Assert.Equal(1, counts[0].Count);
        Assert.Equal(2, counts[1].Count);
        Assert.Equal(0, counts[2].Count);
    }

    [Fact]
    public void RuleCounts_TheMostCommonRuleGetsTheWholeBar()
    {
        List<VisitResult> results = new List<VisitResult>();
        results.Add(Result("never-loads-css-or-js", "asks-for-hidden-path"));
        results.Add(Result("asks-for-hidden-path"));
        results.Add(Result("asks-for-hidden-path"));

        List<RuleCount> counts = DashboardGraphics.RuleCounts(results);

        Assert.Equal(100, counts[0].Width);
        Assert.Equal(300, counts[1].Width);
        Assert.Equal(0, counts[2].Width);
    }

    [Fact]
    public void RuleCounts_NoHitsAtAll_AllBarsEmpty()
    {
        List<VisitResult> results = new List<VisitResult>();
        results.Add(Result());

        foreach (RuleCount count in DashboardGraphics.RuleCounts(results))
        {
            Assert.Equal(0, count.Count);
            Assert.Equal(0, count.Width);
        }
    }

    [Fact]
    public void RuleCounts_ARuleNameTwiceInOneVisit_CountsOnce()
    {
        List<VisitResult> results = new List<VisitResult>();
        results.Add(Result("asks-for-hidden-path", "asks-for-hidden-path"));

        Assert.Equal(1, DashboardGraphics.RuleCounts(results)[1].Count);
    }
}
