namespace AgentTells.Sensor;

// The sensor's answer for one visit: a score, and the names of the rules that hit.
public class VisitResult
{
    public Visit Visit { get; set; } = new Visit();

    // The sum of the points of every rule that hit. 0 = no rule hit.
    public int Score { get; set; }

    // In the order the rules were checked. Empty when no rule hit (never null).
    public List<string> RulesHit { get; set; } = new List<string>();

    // true when Score is at or above Suspicion.FromScore. Set by VisitScorer.
    public bool IsSuspicious { get; set; }
}
