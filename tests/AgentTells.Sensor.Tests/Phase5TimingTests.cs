namespace AgentTells.Sensor.Tests;

// The time rules against the real page-load times of the phase 5 experiment (Phase5Timelines).
//
// Be honest about what this proves: the thresholds were chosen AFTER this data was seen, and these tests run
// on the same data. That the runs come out right is expected - it is a regression check (a later change must
// not break these cases), not a validation on new visitors.
public class Phase5TimingTests
{
    private static bool ShortDwellHits(List<LogRow> rows)
    {
        return new ShortDwellRule().IsHit(Phase5Timelines.MakeVisit(rows));
    }

    // ---- The data itself ----

    [Fact]
    public void Timelines_HaveTheRowCountsOfTheExperiment()
    {
        // Page loads per visit, from docs/experiment-phase5.md (A 20, B 26, C 20, D1 14; D2 108 + 44 + 3 + 5 x 2).
        Assert.Equal(20, Phase5Timelines.A_NormalHuman().Count);
        Assert.Equal(26, Phase5Timelines.B_FastHuman().Count);
        Assert.Equal(20, Phase5Timelines.C_SlowScript().Count);
        Assert.Equal(14, Phase5Timelines.D1_HarmlessAgent().Count);
        Assert.Equal(108, Phase5Timelines.D2_CookieLessCalls().Count);
        Assert.Equal(44, Phase5Timelines.D2_AnnaSession().Count);
        Assert.Equal(3, Phase5Timelines.D2_BertilSession().Count);
        Assert.Equal(2, Phase5Timelines.D2_FailedLogin1().Count);
        Assert.Equal(2, Phase5Timelines.D2_FailedLogin2().Count);
        Assert.Equal(2, Phase5Timelines.D2_FailedLogin3().Count);
        Assert.Equal(2, Phase5Timelines.D2_FailedLogin4().Count);
        Assert.Equal(2, Phase5Timelines.D2_FailedLogin5().Count);
    }

    // ---- short-dwell ----

    [Fact]
    public void ShortDwell_A_NormalHuman_DoesNotHit()
    {
        // Its only two short gaps (0.055 s, 0.054 s) are redirects after POST /login and POST /logout.
        Assert.False(ShortDwellHits(Phase5Timelines.A_NormalHuman()));
    }

    [Fact]
    public void ShortDwell_B_FastHuman_DoesNotHit()
    {
        // Same: two redirect gaps (0.047 s, 0.037 s). The fastest real click was 0.799 s.
        Assert.False(ShortDwellHits(Phase5Timelines.B_FastHuman()));
    }

    [Fact]
    public void ShortDwell_C_SlowScript_DoesNotHit()
    {
        // About 1 s per page. Known limit: short-dwell can not see a patient script.
        Assert.False(ShortDwellHits(Phase5Timelines.C_SlowScript()));
    }

    [Fact]
    public void ShortDwell_D1_HarmlessAgent_Hits()
    {
        // 11 gaps of 0.089-0.21 s: it fetched every product in one loop.
        Assert.True(ShortDwellHits(Phase5Timelines.D1_HarmlessAgent()));
    }

    [Fact]
    public void ShortDwell_D2_CookieLessCalls_Hits()
    {
        // 93 short gaps that are not redirects.
        Assert.True(ShortDwellHits(Phase5Timelines.D2_CookieLessCalls()));
    }

    [Fact]
    public void ShortDwell_D2_AnnaSession_Hits()
    {
        // 36 short gaps, among them the order walk.
        Assert.True(ShortDwellHits(Phase5Timelines.D2_AnnaSession()));
    }

    [Fact]
    public void ShortDwell_D2_SmallVisits_DoNotHit()
    {
        // 1-2 gaps each: too few for any rule about rhythm. They are already flagged by the header rules.
        Assert.False(ShortDwellHits(Phase5Timelines.D2_BertilSession()));
        Assert.False(ShortDwellHits(Phase5Timelines.D2_FailedLogin1()));
        Assert.False(ShortDwellHits(Phase5Timelines.D2_FailedLogin2()));
        Assert.False(ShortDwellHits(Phase5Timelines.D2_FailedLogin3()));
        Assert.False(ShortDwellHits(Phase5Timelines.D2_FailedLogin4()));
        Assert.False(ShortDwellHits(Phase5Timelines.D2_FailedLogin5()));
    }

    // ---- steady-rhythm ----

    private static bool SteadyRhythmHits(List<LogRow> rows)
    {
        return new SteadyRhythmRule().IsHit(Phase5Timelines.MakeVisit(rows));
    }

    [Fact]
    public void SteadyRhythm_A_NormalHuman_DoesNotHit()
    {
        // Median 4.8 s, CV 1.16.
        Assert.False(SteadyRhythmHits(Phase5Timelines.A_NormalHuman()));
    }

    [Fact]
    public void SteadyRhythm_B_FastHuman_DoesNotHit()
    {
        // Median 1.10 s - almost the same as the script C - but CV 0.54, about 40 times C's.
        Assert.False(SteadyRhythmHits(Phase5Timelines.B_FastHuman()));
    }

    [Fact]
    public void SteadyRhythm_C_SlowScript_Hits()
    {
        // 19 gaps, median 1.012 s, CV 0.013: one page per second, like a clock.
        Assert.True(SteadyRhythmHits(Phase5Timelines.C_SlowScript()));
    }

    [Fact]
    public void SteadyRhythm_D1_HarmlessAgent_DoesNotHit()
    {
        // Bursty, not steady: median 0.11 s, CV 2.5.
        Assert.False(SteadyRhythmHits(Phase5Timelines.D1_HarmlessAgent()));
    }

    [Fact]
    public void SteadyRhythm_D2_DoesNotHit_InAnyVisit()
    {
        Assert.False(SteadyRhythmHits(Phase5Timelines.D2_CookieLessCalls()));
        Assert.False(SteadyRhythmHits(Phase5Timelines.D2_AnnaSession()));
        Assert.False(SteadyRhythmHits(Phase5Timelines.D2_BertilSession()));
        Assert.False(SteadyRhythmHits(Phase5Timelines.D2_FailedLogin1()));
        Assert.False(SteadyRhythmHits(Phase5Timelines.D2_FailedLogin2()));
        Assert.False(SteadyRhythmHits(Phase5Timelines.D2_FailedLogin3()));
        Assert.False(SteadyRhythmHits(Phase5Timelines.D2_FailedLogin4()));
        Assert.False(SteadyRhythmHits(Phase5Timelines.D2_FailedLogin5()));
    }

    [Fact]
    public void ShortDwell_C_And_SteadyRhythm_D_CoverEachOther()
    {
        // The two rules see different visitors: the patient script only by its rhythm, the agents only by
        // their short gaps.
        Assert.False(ShortDwellHits(Phase5Timelines.C_SlowScript()));
        Assert.True(SteadyRhythmHits(Phase5Timelines.C_SlowScript()));
        Assert.True(ShortDwellHits(Phase5Timelines.D1_HarmlessAgent()));
        Assert.False(SteadyRhythmHits(Phase5Timelines.D1_HarmlessAgent()));
    }
}
