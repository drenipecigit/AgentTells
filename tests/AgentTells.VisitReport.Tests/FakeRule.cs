using AgentTells.Sensor;

namespace AgentTells.VisitReport.Tests;

// A rule for the tests only: it gives a fixed answer. There are no real rules yet (3.3 and later).
public class FakeRule : IRule
{
    private readonly bool _answer;

    public FakeRule(string name, int points, bool answer)
    {
        Name = name;
        Points = points;
        _answer = answer;
    }

    public string Name { get; }

    public int Points { get; }

    public bool IsHit(Visit visit)
    {
        return _answer;
    }
}
