using AgentTells.Sensor;

namespace AgentTells.Dashboard;

// One dot on a visit's timeline: where it is drawn, its color class, and the row it stands for.
public class TimelineDot
{
    // The SVG x position. Computed by DashboardGraphics, never read from the log.
    public int X { get; set; }

    // "ok" (status below 400) or "fel" (400 and up). A CSS class.
    public string Kind { get; set; } = "";

    // The row, so the page can show its time, method, path and status in the dot's tooltip.
    public LogRow Row { get; set; } = new LogRow();
}
