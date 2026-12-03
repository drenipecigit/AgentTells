using AgentTells.Sensor;

namespace AgentTells.Dashboard.Tests;

// The evidence rows per rule (decision F-8): rows that hit alone, otherwise a smallest set that still hits.
// The rule itself decides (IsHit), so the evidence must always prove itself. All data here is invented.
public class EvidenceTests
{
    private static LogRow Row(long id, string path, string time)
    {
        LogRow row = TestLogFile.MakeRow(id);
        row.Path = path;
        row.TimeUtc = time;
        return row;
    }

    private static Visit VisitOf(List<LogRow> rows)
    {
        Visit visit = new Visit();
        visit.Rows = rows;
        return visit;
    }

    private static List<long> IdsOf(List<LogRow> rows)
    {
        List<long> ids = new List<long>();
        foreach (LogRow row in rows)
        {
            ids.Add(row.Id);
        }
        return ids;
    }

    // A scanner: 12 requests within about one second, two of them to hidden paths, the rest to pages.
    private static Visit Scanner()
    {
        List<LogRow> rows = new List<LogRow>();
        for (int i = 1; i <= 12; i++)
        {
            string path = "/products/" + i;
            if (i == 4)
            {
                path = "/admin";
            }
            if (i == 9)
            {
                path = "/.env";
            }
            string time = "2026-11-23T14:05:00." + (i * 10).ToString("000", System.Globalization.CultureInfo.InvariantCulture) + "Z";
            rows.Add(Row(i, path, time));
        }
        return VisitOf(rows);
    }

    private static Visit OrderWalker()
    {
        List<LogRow> rows = new List<LogRow>();
        for (int i = 1; i <= 6; i++)
        {
            // One minute apart: not too fast.
            string time = "2026-11-23T14:0" + i + ":00.000Z";
            rows.Add(Row(i, "/orders/" + i, time));
        }
        return VisitOf(rows);
    }

    [Fact]
    public void RuleByName_FindsEverySensorRule_AndNothingElse()
    {
        foreach (IRule rule in SensorRules.All())
        {
            Assert.Equal(rule.Name, Evidence.RuleByName(rule.Name)!.Name);
        }
        Assert.Null(Evidence.RuleByName("no-such-rule"));
    }

    // The main promise: for every rule that hits, the evidence alone makes the rule hit too.
    [Fact]
    public void TheEvidence_ProvesItself_ForEveryRuleThatHits()
    {
        List<Visit> visits = new List<Visit> { Scanner(), OrderWalker() };
        int checkedRules = 0;
        foreach (Visit visit in visits)
        {
            foreach (IRule rule in SensorRules.All())
            {
                if (!rule.IsHit(visit))
                {
                    continue;
                }
                EvidenceResult evidence = Evidence.For(rule, visit);

                Assert.NotEmpty(evidence.Rows);
                Assert.True(rule.IsHit(VisitOf(evidence.Rows)), rule.Name + ": the evidence does not hit");
                checkedRules = checkedRules + 1;
            }
        }
        // Scanner: hidden path, css-js, headers, user agent, too fast, short dwell (11 gaps of 0.01 s).
        // Not steady rhythm: its beat is even, but the median gap is far under 0.5 s.
        // Walker: order walk, css-js, headers, user agent.
        Assert.Equal(10, checkedRules);
    }

    [Fact]
    public void RowsThatHitAlone_AreAllTheEvidence()
    {
        EvidenceResult evidence = Evidence.For(new HiddenPathRule(), Scanner());

        Assert.True(evidence.EachRowAlone);
        Assert.Equal(new List<long> { 4, 9 }, IdsOf(evidence.Rows));
    }

    [Fact]
    public void OrderWalk_IsASmallestSet_ThreeInARow()
    {
        // Rows are taken away from the front while the rule still hits: 1, 2 and 3 go, 4, 5, 6 stay.
        EvidenceResult evidence = Evidence.For(new OrderWalkRule(), OrderWalker());

        Assert.False(evidence.EachRowAlone);
        Assert.Equal(new List<long> { 4, 5, 6 }, IdsOf(evidence.Rows));
    }

    [Fact]
    public void TooFast_IsASmallestSet_TheLastTenRows()
    {
        EvidenceResult evidence = Evidence.For(new TooFastRule(), Scanner());

        Assert.False(evidence.EachRowAlone);
        Assert.Equal(new List<long> { 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 }, IdsOf(evidence.Rows));
    }

    [Fact]
    public void ARuleThatDoesNotHit_HasNoEvidence()
    {
        EvidenceResult evidence = Evidence.For(new OrderWalkRule(), Scanner());

        Assert.Empty(evidence.Rows);
    }

    [Fact]
    public void TheVisitItself_IsNotChanged()
    {
        Visit visit = OrderWalker();

        Evidence.For(new OrderWalkRule(), visit);

        Assert.Equal(new List<long> { 1, 2, 3, 4, 5, 6 }, IdsOf(visit.Rows));
    }
}
