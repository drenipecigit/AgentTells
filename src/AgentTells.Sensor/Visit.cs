namespace AgentTells.Sensor;

// One visit: the log rows that the sensor thinks come from the same client.
public class Visit
{
    // true = grouped on the visitor id. false = grouped on ClientIp + UserAgent.
    public bool GroupedByCookie { get; set; }

    // Set when GroupedByCookie is true, otherwise null.
    public string? VisitorId { get; set; }

    // Set when GroupedByCookie is false, otherwise null. Can itself be null or "" (not sent / sent empty).
    public string? ClientIp { get; set; }

    public string? UserAgent { get; set; }

    // In the order they came in.
    public List<LogRow> Rows { get; set; } = new List<LogRow>();
}
