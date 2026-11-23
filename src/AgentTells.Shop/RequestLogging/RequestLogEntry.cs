namespace AgentTells.Shop.RequestLogging;

// One row in the request log. The format is general on purpose: nothing here is about the shop,
// so the same sensor can later read logs from other systems that write the same columns.
// null means "not known" or "not sent", and is stored as NULL, never as "".
public class RequestLogEntry
{
    // UTC with milliseconds, for example "2026-11-23T14:05:09.123Z". Taken when the request starts.
    public string TimeUtc { get; set; } = "";

    public string Method { get; set; } = "";

    // Only the path. The query string is never logged.
    public string Path { get; set; } = "";

    public int StatusCode { get; set; }

    // Time spent inside the app.
    public double DurationMs { get; set; }

    public string? ClientIp { get; set; }

    // The request headers below are stored exactly as the client sent them (cut to a max length).
    public string? UserAgent { get; set; }

    public string? Referer { get; set; }

    public string? AcceptLanguage { get; set; }

    public string? Accept { get; set; }

    public string? SecFetchMode { get; set; }

    public string? SecFetchDest { get; set; }

    // The random id from the visitor cookie.
    public string? VisitorId { get; set; }

    // true = the client sent a valid visitor cookie, false = it did not, null = the system has no visitor cookie.
    public bool? VisitorCookieSent { get; set; }

    // The logged-in user's id as text, null when nobody is logged in.
    public string? UserId { get; set; }
}
