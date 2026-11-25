using AgentTells.Sensor;

namespace AgentTells.Dashboard;

// The rows that show why a rule hit a visit.
public class EvidenceResult
{
    public List<LogRow> Rows { get; set; } = new List<LogRow>();

    // true = every row in Rows is enough on its own to make the rule hit.
    // false = Rows is a smallest set found by taking rows away (see Evidence.For).
    public bool EachRowAlone { get; set; }
}

// Finds the evidence for a rule by asking the rule itself (IsHit). No rule logic is copied here, so the
// evidence can never disagree with the score.
public static class Evidence
{
    // The sensor rule with exactly this name, or null.
    public static IRule? RuleByName(string ruleName)
    {
        foreach (IRule rule in SensorRules.All())
        {
            if (rule.Name == ruleName)
            {
                return rule;
            }
        }
        return null;
    }

    // Step 1: every row that makes the rule hit on its own (a hidden path, a tool's User-Agent, ...).
    //         If there is at least one, those rows are the evidence.
    // Step 2: otherwise the rule needs several rows together (too-fast, walks-order-ids). Start with all
    //         rows and take them away one at a time, from the front. A row stays away if the rule still
    //         hits without it. What is left is a smallest set that is enough on its own.
    // A rule that does not hit the visit at all gets no evidence.
    //
    // Cost: step 2 asks the rule once per row, so a big visit costs more (see "not proven" in report 18).
    public static EvidenceResult For(IRule rule, Visit visit)
    {
        EvidenceResult result = new EvidenceResult();

        // Step 1.
        foreach (LogRow row in visit.Rows)
        {
            List<LogRow> justThisRow = new List<LogRow>();
            justThisRow.Add(row);
            if (rule.IsHit(WithRows(visit, justThisRow)))
            {
                result.Rows.Add(row);
            }
        }
        if (result.Rows.Count > 0)
        {
            result.EachRowAlone = true;
            return result;
        }

        // Step 2. A new list, so the visit's own list is never changed.
        List<LogRow> kept = new List<LogRow>(visit.Rows);
        if (!rule.IsHit(WithRows(visit, kept)))
        {
            return result;
        }

        int i = 0;
        while (i < kept.Count)
        {
            List<LogRow> without = new List<LogRow>(kept);
            without.RemoveAt(i);
            if (rule.IsHit(WithRows(visit, without)))
            {
                // Not needed: leave it out. The next row has moved to place i, so i stays.
                kept = without;
            }
            else
            {
                // Needed: keep it and look at the next one.
                i = i + 1;
            }
        }

        result.Rows = kept;
        return result;
    }

    // A copy of the visit with other rows. The rules only read Rows, but the rest is copied too.
    private static Visit WithRows(Visit visit, List<LogRow> rows)
    {
        Visit copy = new Visit();
        copy.GroupedByCookie = visit.GroupedByCookie;
        copy.VisitorId = visit.VisitorId;
        copy.ClientIp = visit.ClientIp;
        copy.UserAgent = visit.UserAgent;
        copy.Rows = rows;
        return copy;
    }
}
