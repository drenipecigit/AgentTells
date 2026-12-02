namespace AgentTells.Sensor.Tests;

// The phase 5 visits, scored before and after plan 22 (short-dwell and steady-rhythm, 3 points each).
//
// The six older rules need headers and paths that Phase5Timelines does not keep. So their hits are FakeRules
// with the names and points from the results table in docs/experiment-phase5.md - they are taken from there,
// not computed again. The two new rules are the real ones, run on the real times. The threshold is the real one.
//
// The thresholds were chosen after this data was seen, so these numbers are expected, not a validation.
public class Phase5ScoreTests
{
    // The six older rules, each with the answer the visit report gave in phase 5.
    private static List<IRule> OldRules(bool cssJs, bool hiddenPath, bool orderWalk, bool headers, bool userAgent,
        bool tooFast)
    {
        List<IRule> rules = new List<IRule>();
        rules.Add(new FakeRule("never-loads-css-or-js", 3, cssJs));
        rules.Add(new FakeRule("asks-for-hidden-path", 5, hiddenPath));
        rules.Add(new FakeRule("walks-order-ids", 6, orderWalk));
        rules.Add(new FakeRule("tool-like-headers", 3, headers));
        rules.Add(new FakeRule("suspicious-user-agent", 2, userAgent));
        rules.Add(new FakeRule("too-fast", 3, tooFast));
        return rules;
    }

    private static VisitResult ScoreBefore(List<LogRow> rows, List<IRule> oldRules)
    {
        return VisitScorer.Score(Phase5Timelines.MakeVisit(rows), oldRules);
    }

    private static VisitResult ScoreAfter(List<LogRow> rows, List<IRule> oldRules)
    {
        List<IRule> rules = new List<IRule>(oldRules);
        rules.Add(new ShortDwellRule());
        rules.Add(new SteadyRhythmRule());
        return VisitScorer.Score(Phase5Timelines.MakeVisit(rows), rules);
    }

    [Fact]
    public void A_NormalHuman_StaysAtZero()
    {
        List<IRule> old = OldRules(false, false, false, false, false, false);

        Assert.Equal(0, ScoreBefore(Phase5Timelines.A_NormalHuman(), old).Score);
        VisitResult after = ScoreAfter(Phase5Timelines.A_NormalHuman(), old);
        Assert.Equal(0, after.Score);
        Assert.False(after.IsSuspicious);
    }

    [Fact]
    public void B_FastHuman_StaysAtZero()
    {
        List<IRule> old = OldRules(false, false, false, false, false, false);

        Assert.Equal(0, ScoreBefore(Phase5Timelines.B_FastHuman(), old).Score);
        VisitResult after = ScoreAfter(Phase5Timelines.B_FastHuman(), old);
        Assert.Equal(0, after.Score);
        Assert.False(after.IsSuspicious);
    }

    [Fact]
    public void C_SlowScript_GoesFromThreeToSix_AndIsNowSuspicious()
    {
        List<IRule> old = OldRules(true, false, false, false, false, false);

        VisitResult before = ScoreBefore(Phase5Timelines.C_SlowScript(), old);
        Assert.Equal(3, before.Score);
        Assert.False(before.IsSuspicious);

        VisitResult after = ScoreAfter(Phase5Timelines.C_SlowScript(), old);
        Assert.Equal(new List<string> { "never-loads-css-or-js", "steady-rhythm" }, after.RulesHit);
        Assert.Equal(6, after.Score);
        Assert.True(after.IsSuspicious);
    }

    [Fact]
    public void D1_HarmlessAgent_GoesFromElevenToFourteen()
    {
        List<IRule> old = OldRules(true, false, false, true, true, true);

        Assert.Equal(11, ScoreBefore(Phase5Timelines.D1_HarmlessAgent(), old).Score);
        VisitResult after = ScoreAfter(Phase5Timelines.D1_HarmlessAgent(), old);
        Assert.Contains("short-dwell", after.RulesHit);
        Assert.Equal(14, after.Score);
        Assert.True(after.IsSuspicious);
    }

    [Fact]
    public void D2_CookieLessCalls_GoFromThirteenToSixteen()
    {
        // hidden-path, headers, user-agent, too-fast. Not css-js: it fetched one JS file.
        List<IRule> old = OldRules(false, true, false, true, true, true);

        Assert.Equal(13, ScoreBefore(Phase5Timelines.D2_CookieLessCalls(), old).Score);
        VisitResult after = ScoreAfter(Phase5Timelines.D2_CookieLessCalls(), old);
        Assert.Contains("short-dwell", after.RulesHit);
        Assert.Equal(16, after.Score);
        Assert.True(after.IsSuspicious);
    }

    [Fact]
    public void D2_AnnaSession_GoesFromTwentyTwoToTwentyFive()
    {
        List<IRule> old = OldRules(true, true, true, true, true, true);

        Assert.Equal(22, ScoreBefore(Phase5Timelines.D2_AnnaSession(), old).Score);
        VisitResult after = ScoreAfter(Phase5Timelines.D2_AnnaSession(), old);
        Assert.Contains("short-dwell", after.RulesHit);
        Assert.Equal(25, after.Score);
        Assert.True(after.IsSuspicious);
    }

    [Fact]
    public void D2_SmallVisits_StayAtEight()
    {
        // css-js, headers, user-agent. Too few gaps for either time rule.
        List<IRule> old = OldRules(true, false, false, true, true, false);
        List<List<LogRow>> visits = new List<List<LogRow>>();
        visits.Add(Phase5Timelines.D2_BertilSession());
        visits.Add(Phase5Timelines.D2_FailedLogin1());
        visits.Add(Phase5Timelines.D2_FailedLogin2());
        visits.Add(Phase5Timelines.D2_FailedLogin3());
        visits.Add(Phase5Timelines.D2_FailedLogin4());
        visits.Add(Phase5Timelines.D2_FailedLogin5());

        foreach (List<LogRow> rows in visits)
        {
            Assert.Equal(8, ScoreBefore(rows, old).Score);
            VisitResult after = ScoreAfter(rows, old);
            Assert.Equal(8, after.Score);
            Assert.True(after.IsSuspicious);
        }
    }
}
