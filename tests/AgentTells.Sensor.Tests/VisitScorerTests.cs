namespace AgentTells.Sensor.Tests;

public class VisitScorerTests
{
    private static Visit MakeVisit()
    {
        Visit visit = new Visit();
        visit.GroupedByCookie = false;
        visit.ClientIp = "127.0.0.1";
        visit.UserAgent = "agent";
        visit.Rows.Add(new LogRow());
        return visit;
    }

    [Fact]
    public void NewResult_StartsAtZero_WithAnEmptyList()
    {
        VisitResult result = new VisitResult();

        Assert.Equal(0, result.Score);
        Assert.NotNull(result.RulesHit);
        Assert.Empty(result.RulesHit);
    }

    [Fact]
    public void NoRules_GiveScoreZero_AndNoRulesHit()
    {
        Visit visit = MakeVisit();

        VisitResult result = VisitScorer.Score(visit, new List<IRule>());

        Assert.Same(visit, result.Visit);
        Assert.Equal(0, result.Score);
        Assert.Empty(result.RulesHit);
    }

    [Fact]
    public void OneRuleThatHits_AddsItsPointsAndName()
    {
        List<IRule> rules = new List<IRule>();
        rules.Add(new FakeRule("fake-a", 5, true));

        VisitResult result = VisitScorer.Score(MakeVisit(), rules);

        Assert.Equal(5, result.Score);
        Assert.Equal(new List<string> { "fake-a" }, result.RulesHit);
    }

    [Fact]
    public void OneRuleThatMisses_AddsNothing()
    {
        List<IRule> rules = new List<IRule>();
        rules.Add(new FakeRule("fake-a", 5, false));

        VisitResult result = VisitScorer.Score(MakeVisit(), rules);

        Assert.Equal(0, result.Score);
        Assert.Empty(result.RulesHit);
    }

    [Fact]
    public void TwoHitsAndOneMiss_AddUp_InRuleOrder()
    {
        List<IRule> rules = new List<IRule>();
        rules.Add(new FakeRule("fake-a", 5, true));
        rules.Add(new FakeRule("fake-miss", 100, false));
        rules.Add(new FakeRule("fake-b", 3, true));

        VisitResult result = VisitScorer.Score(MakeVisit(), rules);

        Assert.Equal(8, result.Score);
        Assert.Equal(new List<string> { "fake-a", "fake-b" }, result.RulesHit);
    }

    [Fact]
    public void EveryRule_GetsTheVisitThatWasPassedIn()
    {
        Visit visit = MakeVisit();
        FakeRule hit = new FakeRule("fake-a", 5, true);
        FakeRule miss = new FakeRule("fake-b", 3, false);
        List<IRule> rules = new List<IRule>();
        rules.Add(hit);
        rules.Add(miss);

        VisitScorer.Score(visit, rules);

        Assert.Same(visit, hit.SeenVisit);
        Assert.Same(visit, miss.SeenVisit);
    }

    [Fact]
    public void NullVisit_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => VisitScorer.Score(null!, new List<IRule>()));
    }

    [Fact]
    public void NullRuleList_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => VisitScorer.Score(MakeVisit(), null!));
    }
}
