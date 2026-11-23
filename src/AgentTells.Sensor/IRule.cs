namespace AgentTells.Sensor;

// One sensor rule. Each later task (3.3-3.10) adds one class that implements this.
public interface IRule
{
    // Short name, shown in the result, for example "never-sends-cookie".
    string Name { get; }

    // Points added to the visit's score when the rule hits.
    int Points { get; }

    // true = the rule hits this visit.
    bool IsHit(Visit visit);
}
