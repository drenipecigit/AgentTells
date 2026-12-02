namespace AgentTells.Sensor;

// The one list of every rule the sensor has. A new rule is added here, and every program that
// scores visits (today the visit report) gets it without any change of its own.
public static class SensorRules
{
    // A new list every call, so one caller that changes its list never changes another caller's list.
    public static List<IRule> All()
    {
        List<IRule> rules = new List<IRule>();
        rules.Add(new NeverLoadsCssOrJsRule());
        rules.Add(new HiddenPathRule());
        rules.Add(new OrderWalkRule());
        rules.Add(new ToolLikeHeadersRule());
        rules.Add(new SuspiciousUserAgentRule());
        rules.Add(new TooFastRule());
        rules.Add(new ShortDwellRule());
        rules.Add(new SteadyRhythmRule());
        return rules;
    }
}
