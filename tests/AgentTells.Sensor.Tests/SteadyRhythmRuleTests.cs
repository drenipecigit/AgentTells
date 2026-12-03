using System.Globalization;

namespace AgentTells.Sensor.Tests;

// The rule hits a visit whose gaps between page loads are almost all the same: at least 10 gaps, a median of
// 0.5 s or more, and a coefficient of variation (CV = sample sd / mean) below 0.1. All data here is invented.
public class SteadyRhythmRuleTests
{
    private static readonly DateTime Start = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    // Rounded to whole milliseconds first, so a gap of 0.499 s stays 0.499 s after the "fff" format.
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

    // One GET page at 0 s, then one more page after each gap, in this order.
    private static List<LogRow> PagesWithGaps(double[] gaps)
    {
        List<LogRow> rows = new List<LogRow>();
        double at = 0;
        rows.Add(MakeRow(1, at, "GET", "/products/1", 200));
        for (int i = 0; i < gaps.Length; i++)
        {
            at = at + gaps[i];
            string path = "/products/" + (i + 2).ToString(CultureInfo.InvariantCulture);
            rows.Add(MakeRow(i + 2, at, "GET", path, 200));
        }
        return rows;
    }

    // count gaps, all of the same length.
    private static double[] SameGaps(int count, double seconds)
    {
        double[] gaps = new double[count];
        for (int i = 0; i < count; i++)
        {
            gaps[i] = seconds;
        }
        return gaps;
    }

    private static bool IsHit(List<LogRow> rows)
    {
        Visit visit = new Visit();
        visit.Rows = rows;
        return new SteadyRhythmRule().IsHit(visit);
    }

    // ---- Name, points, limits, null ----

    [Fact]
    public void Name_IsSteadyRhythm()
    {
        Assert.Equal("steady-rhythm", new SteadyRhythmRule().Name);
    }

    [Fact]
    public void Points_IsThree()
    {
        Assert.Equal(3, new SteadyRhythmRule().Points);
        Assert.Equal(3, SteadyRhythmRule.PointsWhenHit);
    }

    [Fact]
    public void Limits_AreTenGaps_HalfASecondMedian_CvUnderOneTenth()
    {
        Assert.Equal(10, SteadyRhythmRule.MinimumGaps);
        Assert.Equal(0.5, SteadyRhythmRule.MinimumMedianSeconds);
        Assert.Equal(0.1, SteadyRhythmRule.CvLimit);
    }

    [Fact]
    public void NullVisit_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new SteadyRhythmRule().IsHit(null!));
    }

    [Fact]
    public void RowsNull_DoesNotHit()
    {
        Visit visit = new Visit();
        visit.Rows = null!;
        Assert.False(new SteadyRhythmRule().IsHit(visit));
    }

    [Fact]
    public void EmptyVisit_DoesNotHit()
    {
        Assert.False(IsHit(new List<LogRow>()));
    }

    // ---- Enough gaps ----

    [Fact]
    public void TenGapsOfOneSecond_Hits()
    {
        Assert.True(IsHit(PagesWithGaps(SameGaps(10, 1.0))));
    }

    [Fact]
    public void NineGapsOfOneSecond_DoesNotHit()
    {
        Assert.False(IsHit(PagesWithGaps(SameGaps(9, 1.0))));
    }

    [Fact]
    public void ManyGapsOfTwoSeconds_Hits()
    {
        Assert.True(IsHit(PagesWithGaps(SameGaps(30, 2.0))));
    }

    // ---- The median: fast bursts are too-fast's job ----

    [Fact]
    public void MedianOfExactlyHalfASecond_Hits()
    {
        Assert.True(IsHit(PagesWithGaps(SameGaps(10, 0.5))));
    }

    [Fact]
    public void MedianJustUnderHalfASecond_DoesNotHit()
    {
        Assert.False(IsHit(PagesWithGaps(SameGaps(10, 0.499))));
    }

    [Fact]
    public void AllPagesAtTheSameMillisecond_DoesNotHit_AndNeverDividesByZero()
    {
        Assert.False(IsHit(PagesWithGaps(SameGaps(12, 0))));
    }

    [Fact]
    public void EvenCount_MedianIsTheMeanOfTheTwoMiddleGaps_ReachesTheLimit()
    {
        // Ten gaps, five of 0.48 s and five of 0.52 s, mixed. Median = (0.48 + 0.52) / 2 = 0.50. CV is about 0.04.
        double[] gaps = { 0.48, 0.52, 0.48, 0.52, 0.48, 0.52, 0.48, 0.52, 0.48, 0.52 };
        Assert.True(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void EvenCount_MedianIsTheMeanOfTheTwoMiddleGaps_UnderTheLimit()
    {
        // Median = (0.47 + 0.52) / 2 = 0.495, so no hit. Taking only the upper middle gap (0.52) would hit.
        double[] gaps = { 0.52, 0.47, 0.52, 0.47, 0.52, 0.47, 0.52, 0.47, 0.52, 0.47 };
        Assert.False(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void OddCount_MedianIsTheMiddleGap_UnderTheLimit()
    {
        // Eleven gaps: six of 0.49 s and five of 0.52 s. Sorted, the middle one is 0.49. The mean is 0.504.
        double[] gaps = { 0.52, 0.49, 0.52, 0.49, 0.52, 0.49, 0.52, 0.49, 0.52, 0.49, 0.49 };
        Assert.False(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void OddCount_MedianIsTheMiddleGap_OverTheLimit()
    {
        // Eleven gaps: five of 0.49 s and six of 0.52 s. Sorted, the middle one is 0.52.
        double[] gaps = { 0.49, 0.52, 0.49, 0.52, 0.49, 0.52, 0.49, 0.52, 0.49, 0.52, 0.52 };
        Assert.True(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void OddCount_UsesOnlyTheMiddleGap_NotTheMeanOfTwo()
    {
        // Eleven gaps: five of 0.47 s and six of 0.52 s. Sorted, the middle one is 0.52 (hit). The mean of the
        // two gaps around the middle would be 0.495 (no hit). (Stryker mutant 297 survived without this.)
        double[] gaps = { 0.47, 0.52, 0.47, 0.52, 0.47, 0.52, 0.47, 0.52, 0.47, 0.52, 0.52 };
        Assert.True(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void Median_IsTakenFromTheSortedGaps_NotFromTheTimeOrder()
    {
        // Eleven gaps: six of 0.49 s and five of 0.52 s. In time order the middle gap (number 6) is 0.52 (hit),
        // but sorted the middle one is 0.49 (no hit). (Stryker mutant 291 survived without this.)
        double[] gaps = { 0.49, 0.49, 0.49, 0.49, 0.49, 0.52, 0.49, 0.52, 0.52, 0.52, 0.52 };
        Assert.False(IsHit(PagesWithGaps(gaps)));
    }

    // ---- The spread (CV) ----

    [Fact]
    public void CvIsRelativeToTheMean_AFiveSecondBeatWithSmallSpread_Hits()
    {
        // 4.6 and 5.4 in turn: mean 5.0, sample sd 0.42, CV 0.084. The sd alone (0.42) is far over 0.1,
        // so the rule must divide by the mean. (Stryker mutant 283, sd * mean, survived without this.)
        double[] gaps = { 4.6, 5.4, 4.6, 5.4, 4.6, 5.4, 4.6, 5.4, 4.6, 5.4 };
        Assert.True(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void CvJustUnderOneTenth_Hits()
    {
        // 0.91 and 1.09 in turn: mean 1.00, sample sd = sqrt(10 * 0.0081 / 9) = 0.0949, CV 0.095.
        double[] gaps = { 0.91, 1.09, 0.91, 1.09, 0.91, 1.09, 0.91, 1.09, 0.91, 1.09 };
        Assert.True(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void CvJustOverOneTenth_DoesNotHit()
    {
        // 0.90 and 1.10 in turn: mean 1.00, sample sd = sqrt(10 * 0.01 / 9) = 0.1054, CV 0.105.
        // (With the population sd, n instead of n - 1, it would be exactly 0.100 - still no hit.)
        double[] gaps = { 0.90, 1.10, 0.90, 1.10, 0.90, 1.10, 0.90, 1.10, 0.90, 1.10 };
        Assert.False(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void CvUsesTheSampleSd_NotThePopulationSd()
    {
        // 0.905 and 1.095 in turn: population sd 0.095 (CV 0.095), sample sd sqrt(10 * 0.009025 / 9) = 0.1001
        // (CV 0.1001). Only the sample sd keeps this just over the limit.
        double[] gaps = { 0.905, 1.095, 0.905, 1.095, 0.905, 1.095, 0.905, 1.095, 0.905, 1.095 };
        Assert.False(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void HumanLikeSpread_DoesNotHit()
    {
        double[] gaps = { 1.9, 2.5, 1.0, 1.2, 3.1, 1.1, 1.1, 0.9, 2.2, 1.1, 1.6, 0.8, 0.9 };
        Assert.False(IsHit(PagesWithGaps(gaps)));
    }

    [Fact]
    public void ScriptWithOneLongPause_DoesNotHit()
    {
        // Known limit: a single long pause raises the CV a lot. A script with random pauses beats the rule.
        double[] gaps = { 1, 1, 1, 1, 1, 10, 1, 1, 1, 1, 1 };
        Assert.False(IsHit(PagesWithGaps(gaps)));
    }

    // ---- What is not a page load ----

    [Fact]
    public void StaticFilesBetweenThePages_AreNotCounted()
    {
        // A steady script that also loads a CSS file right after every page. Only the pages count.
        List<LogRow> rows = new List<LogRow>();
        for (int i = 0; i < 11; i++)
        {
            rows.Add(MakeRow(2 * i + 1, i * 1.0, "GET", "/products/1", 200));
            rows.Add(MakeRow(2 * i + 2, i * 1.0 + 0.05, "GET", "/css/site.css", 200));
        }
        Assert.True(IsHit(rows));
    }

    [Fact]
    public void RowsInReverseLogOrder_AreSortedOnTime()
    {
        List<LogRow> rows = PagesWithGaps(SameGaps(10, 1.0));
        rows.Reverse();
        Assert.True(IsHit(rows));
    }

    [Fact]
    public void UnreadableTime_IsNotCounted_AndNeverCrashes()
    {
        // 11 pages, one with a time that can not be read: 10 pages = 9 gaps, too few.
        List<LogRow> rows = PagesWithGaps(SameGaps(10, 1.0));
        rows[10].TimeUtc = "yesterday";
        Assert.False(IsHit(rows));
    }

    [Fact]
    public void RedirectGaps_AreCounted_AndBreakTheRhythm()
    {
        // No redirect exception here: a redirect gap only makes the rhythm less steady, never more.
        List<LogRow> rows = PagesWithGaps(SameGaps(10, 1.0));
        rows.Add(MakeRow(20, 11.0, "POST", "/login", 302));
        rows.Add(MakeRow(21, 11.05, "GET", "/orders", 200));
        Assert.False(IsHit(rows));
    }
}
