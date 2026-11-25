using AgentTells.Sensor;

namespace AgentTells.Dashboard;

// A visit the page lists, with its number in the full list (highest score first).
// The number stays the same when a filter hides other visits, so "Besok 3" is always the same visit.
public class ShownVisit
{
    public int Number { get; set; }

    public VisitResult Result { get; set; } = new VisitResult();
}
