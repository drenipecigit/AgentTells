namespace AgentTells.Sensor;

// Hits a visit with at least one request whose User-Agent names a tool or a headless browser,
// or that sent no User-Agent, or an empty one.
//
// Every browser sends a User-Agent that starts with "Mozilla/5.0" and names the browser. Tools and
// libraries send their own name by default (curl, python-requests, Go-http-client, ...), and a headless
// browser says so ("HeadlessChrome"). A request with no User-Agent at all is never a normal browser.
//
// The cheapest tell to fake: one header, one line of code. That is why it gives only a few points.
// The list is a fixed guess and never complete. The match is "the name appears anywhere, any case",
// so a User-Agent with "curl" inside another word is a (known) false hit.
//
// The User-Agent is attacker text. The rule only compares it.
public class SuspiciousUserAgentRule : IRule
{
    public const int PointsWhenHit = 2;

    // Stored in lower case. Compared ignoring case.
    private static readonly string[] ToolNames =
    {
        "curl",
        "wget",
        "python-requests",
        "python-urllib",
        "aiohttp",
        "httpx",
        "go-http-client",
        "java/",
        "okhttp",
        "libwww-perl",
        "node-fetch",
        "axios",
        "scrapy",
        "headlesschrome",
        "phantomjs",
    };

    public string Name { get; } = "suspicious-user-agent";

    public int Points { get; } = PointsWhenHit;

    public bool IsHit(Visit visit)
    {
        ArgumentNullException.ThrowIfNull(visit);
        if (visit.Rows == null)
        {
            return false;
        }

        foreach (LogRow row in visit.Rows)
        {
            if (IsSuspicious(row.UserAgent))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsSuspicious(string? userAgent)
    {
        // Not sent at all.
        if (userAgent == null)
        {
            return true;
        }

        // Sent, but empty or only spaces.
        if (userAgent.Trim() == "")
        {
            return true;
        }

        foreach (string toolName in ToolNames)
        {
            if (userAgent.Contains(toolName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
