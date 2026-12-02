using AgentTells.Sensor;

namespace AgentTells.Dashboard.Tests;

// The fixed MITRE technique and attack phase per rule (decisions F-5, F-5b, F-6).
public class RuleCatalogTests
{
    [Fact]
    public void EveryRuleOfTheSensor_IsInTheCatalog()
    {
        // A new rule in the sensor must get a line here too, or this test goes red.
        foreach (IRule rule in SensorRules.All())
        {
            Assert.True(RuleCatalog.Find(rule.Name) != null, rule.Name + " is not in the catalog");
        }
        Assert.Equal(SensorRules.All().Count, RuleCatalog.All().Count);
    }

    [Fact]
    public void UnknownRule_HasNoTechniqueAndNoPhase()
    {
        Assert.Null(RuleCatalog.Find("no-such-rule"));
        Assert.Null(RuleCatalog.Find(""));
        // Exact name only, not a part of it.
        Assert.Null(RuleCatalog.Find("too"));
    }

    [Theory]
    [InlineData("asks-for-hidden-path", "T1595.003", "Active Scanning: Wordlist Scanning", false, AttackPhase.Probe)]
    [InlineData("walks-order-ids", "T1190", "Exploit Public-Facing Application", true, AttackPhase.Exploit)]
    [InlineData("never-loads-css-or-js", "T1594", "Search Victim-Owned Websites", true, AttackPhase.Recon)]
    [InlineData("too-fast", "T1594", "Search Victim-Owned Websites", true, AttackPhase.Recon)]
    [InlineData("short-dwell", "T1594", "Search Victim-Owned Websites", true, AttackPhase.Recon)]
    public void RulesWithATechnique(string name, string id, string techniqueName, bool partialFit, AttackPhase phase)
    {
        RuleInfo info = RuleCatalog.Find(name)!;

        Assert.Equal(name, info.Name);
        Assert.Equal(id, info.MitreId);
        Assert.Equal(techniqueName, info.MitreName);
        Assert.Equal(partialFit, info.PartialFit);
        Assert.Equal(phase, info.Phase);
    }

    [Theory]
    [InlineData("tool-like-headers")]
    [InlineData("suspicious-user-agent")]
    [InlineData("steady-rhythm")]
    public void ClientRules_HaveNoTechniqueAndNoPhase(string name)
    {
        RuleInfo info = RuleCatalog.Find(name)!;

        Assert.Null(info.MitreId);
        // No technique, so no technique name either (Stryker: mutants 299 and 303 survived without this).
        Assert.Equal("", info.MitreName);
        Assert.False(info.PartialFit);
        Assert.Equal(AttackPhase.None, info.Phase);
    }

    [Theory]
    [InlineData("T1595.003", "attack.mitre.org/techniques/T1595/003/")]
    [InlineData("T1190", "attack.mitre.org/techniques/T1190/")]
    public void MitreAddress_IsTheTechniquePage(string id, string expected)
    {
        Assert.Equal(expected, RuleCatalog.MitreAddress(id));
    }

    [Fact]
    public void PhaseSteps_AreAlwaysTheThree_InOrder()
    {
        List<PhaseStep> steps = RuleCatalog.PhaseSteps(new List<string>());

        Assert.Equal(3, steps.Count);
        Assert.Equal("Spaning", steps[0].Label);
        Assert.Equal(AttackPhase.Recon, steps[0].Phase);
        Assert.Equal("Sondering", steps[1].Label);
        Assert.Equal(AttackPhase.Probe, steps[1].Phase);
        Assert.Equal("Utnyttjande", steps[2].Label);
        Assert.Equal(AttackPhase.Exploit, steps[2].Phase);
        foreach (PhaseStep step in steps)
        {
            Assert.False(step.Lit);
            Assert.Equal("slackt", step.ClassName);
        }
    }

    [Fact]
    public void PhaseSteps_LightTheStepsOfTheRulesThatHit()
    {
        // A scanner: hidden paths (probe) and too fast (recon), plus the client rules (no phase).
        List<string> hits = new List<string> { "asks-for-hidden-path", "tool-like-headers", "suspicious-user-agent", "too-fast" };

        List<PhaseStep> steps = RuleCatalog.PhaseSteps(hits);

        Assert.True(steps[0].Lit);
        Assert.Equal("tand", steps[0].ClassName);
        Assert.True(steps[1].Lit);
        Assert.False(steps[2].Lit);
    }

    [Fact]
    public void PhaseSteps_ClientRulesAndUnknownNames_LightNothing()
    {
        List<string> hits = new List<string> { "tool-like-headers", "suspicious-user-agent", "no-such-rule" };

        foreach (PhaseStep step in RuleCatalog.PhaseSteps(hits))
        {
            Assert.False(step.Lit);
        }
    }

    [Fact]
    public void PhaseSteps_OrderWalk_IsExploit()
    {
        List<PhaseStep> steps = RuleCatalog.PhaseSteps(new List<string> { "walks-order-ids" });

        Assert.False(steps[0].Lit);
        Assert.False(steps[1].Lit);
        Assert.True(steps[2].Lit);
    }
}
