namespace AgentTells.Sensor.Tests;

// A rule for the tests only: it gives a fixed answer and remembers which visit it was asked about.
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

    public Visit? SeenVisit { get; private set; }

    public bool IsHit(Visit visit)
    {
        SeenVisit = visit;
        return _answer;
    }
}
