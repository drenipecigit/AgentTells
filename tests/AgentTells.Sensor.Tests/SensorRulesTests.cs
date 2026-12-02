namespace AgentTells.Sensor.Tests;

// The one list of every rule the sensor has. Every program that scores visits uses this list.
public class SensorRulesTests
{
    [Fact]
    public void All_HasTheNeverLoadsCssOrJsRule()
    {
        List<IRule> rules = SensorRules.All();

        int found = 0;
        foreach (IRule rule in rules)
        {
            if (rule is NeverLoadsCssOrJsRule)
            {
                found = found + 1;
            }
        }
        Assert.Equal(1, found);
    }

    [Fact]
    public void All_HasTheHiddenPathRule()
    {
        List<IRule> rules = SensorRules.All();

        int found = 0;
        foreach (IRule rule in rules)
        {
            if (rule is HiddenPathRule)
            {
                found = found + 1;
            }
        }
        Assert.Equal(1, found);
    }

    [Fact]
    public void All_HasTheOrderWalkRule()
    {
        List<IRule> rules = SensorRules.All();

        int found = 0;
        foreach (IRule rule in rules)
        {
            if (rule is OrderWalkRule)
            {
                found = found + 1;
            }
        }
        Assert.Equal(1, found);
    }

    [Fact]
    public void All_HasTheToolLikeHeadersRule()
    {
        List<IRule> rules = SensorRules.All();

        int found = 0;
        foreach (IRule rule in rules)
        {
            if (rule is ToolLikeHeadersRule)
            {
                found = found + 1;
            }
        }
        Assert.Equal(1, found);
    }

    [Fact]
    public void All_HasTheSuspiciousUserAgentRule()
    {
        List<IRule> rules = SensorRules.All();

        int found = 0;
        foreach (IRule rule in rules)
        {
            if (rule is SuspiciousUserAgentRule)
            {
                found = found + 1;
            }
        }
        Assert.Equal(1, found);
    }

    [Fact]
    public void All_HasTheTooFastRule()
    {
        List<IRule> rules = SensorRules.All();

        int found = 0;
        foreach (IRule rule in rules)
        {
            if (rule is TooFastRule)
            {
                found = found + 1;
            }
        }
        Assert.Equal(1, found);
    }

    [Fact]
    public void All_HasTheShortDwellRule()
    {
        List<IRule> rules = SensorRules.All();

        int found = 0;
        foreach (IRule rule in rules)
        {
            if (rule is ShortDwellRule)
            {
                found = found + 1;
            }
        }
        Assert.Equal(1, found);
    }

    [Fact]
    public void All_HasTheSteadyRhythmRule()
    {
        List<IRule> rules = SensorRules.All();

        int found = 0;
        foreach (IRule rule in rules)
        {
            if (rule is SteadyRhythmRule)
            {
                found = found + 1;
            }
        }
        Assert.Equal(1, found);
    }

    [Fact]
    public void All_HasEightRules()
    {
        Assert.Equal(8, SensorRules.All().Count);
    }

    [Fact]
    public void All_GivesANewListEveryCall()
    {
        List<IRule> first = SensorRules.All();
        int countBefore = first.Count;
        first.Add(new FakeRule("fake-added", 100, true));

        List<IRule> second = SensorRules.All();

        Assert.NotSame(first, second);
        Assert.Equal(countBefore, second.Count);
        Assert.NotEmpty(second);
    }

    [Fact]
    public void All_RuleNamesAreUnique()
    {
        List<string> seen = new List<string>();
        foreach (IRule rule in SensorRules.All())
        {
            Assert.False(seen.Contains(rule.Name), "Two rules are called " + rule.Name);
            seen.Add(rule.Name);
        }
    }

    [Fact]
    public void All_NoRuleIsNull()
    {
        foreach (IRule rule in SensorRules.All())
        {
            Assert.NotNull(rule);
        }
    }
}
