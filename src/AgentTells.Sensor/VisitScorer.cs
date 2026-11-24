namespace AgentTells.Sensor;

// Runs every rule on one visit and adds up the points of the rules that hit.
public static class VisitScorer
{
    public static VisitResult Score(Visit visit, List<IRule> rules)
    {
        ArgumentNullException.ThrowIfNull(visit);
        ArgumentNullException.ThrowIfNull(rules);

        VisitResult result = new VisitResult();
        result.Visit = visit;

        foreach (IRule rule in rules)
        {
            if (rule.IsHit(visit))
            {
                result.Score = result.Score + rule.Points;
                result.RulesHit.Add(rule.Name);
            }
        }

        if (result.Score >= Suspicion.FromScore)
        {
            result.IsSuspicious = true;
        }

        return result;
    }
}
