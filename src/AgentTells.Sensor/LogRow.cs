namespace AgentTells.Sensor;

// One row from the request log, with the same 16 columns as the log's RequestLog table.
// The format is general: nothing here is about the shop, so other systems can write the same columns.
//
// null means "not known" or "not sent". "" means "sent, but empty". They are two different things
// and must never be mixed up: a client that sends an empty User-Agent is not the same as one that sends none.
//
// Every text value that came from the client is attacker text. The sensor only compares it, never runs it.
public class LogRow
{
    // Order of writing.
    public long Id { get; set; }

    // UTC with milliseconds, for example "2026-11-23T14:05:09.123Z". Kept as text, as in the log.
    public string TimeUtc { get; set; } = "";

    public string Method { get; set; } = "";

    // Only the path, never a query string.
    public string Path { get; set; } = "";

    public int StatusCode { get; set; }

    public double DurationMs { get; set; }

    public string? ClientIp { get; set; }

    // The request headers, exactly as the client sent them. null = the header was not sent.
    public string? UserAgent { get; set; }

    public string? Referer { get; set; }

    public string? AcceptLanguage { get; set; }

    public string? Accept { get; set; }

    public string? SecFetchMode { get; set; }

    public string? SecFetchDest { get; set; }

    // The id from the visitor cookie (or the new one the system just handed out).
    public string? VisitorId { get; set; }

    // true = the client sent a valid visitor cookie, false = it did not, null = the system has no visitor cookie.
    public bool? VisitorCookieSent { get; set; }

    // The logged-in user's id as text, null when nobody is logged in.
    public string? UserId { get; set; }
}
