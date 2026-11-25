namespace AgentTells.Dashboard;

// One bar in the rule chart: a rule, on how many visits it hit, and how long its bar is.
public class RuleCount
{
    public string Name { get; set; } = "";

    public int Count { get; set; }

    // The SVG width of the bar. Computed by DashboardGraphics.
    public int Width { get; set; }
}
