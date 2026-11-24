namespace AgentTells.Sensor;

// Hits a visit with at least one request whose headers look like a tool, not a browser:
// Accept is "*/*", empty or not sent, AND neither Sec-Fetch-Mode nor Sec-Fetch-Dest was sent.
//
// curl, wget and python-requests send "Accept: */*". .NET HttpClient and Go send no Accept at all.
// None of them send Sec-Fetch-*. A browser sends a long Accept for pages ("text/html,...") and
// for CSS ("text/css,*/*;q=0.1"), and Sec-Fetch-* on every request. A script's fetch() does send
// "Accept: */*", but together with Sec-Fetch-Mode: cors, so it does not count.
//
// The log only has two of the four Sec-Fetch headers (Mode and Dest), so only those are checked.
// One such request is enough. Any method and any status count, so a scanner that only gets 404s is seen.
//
// Easy to fool on purpose: a tool that sends browser headers is never seen. Every value is attacker text.
public class ToolLikeHeadersRule : IRule
{
    public const int PointsWhenHit = 3;

    public string Name { get; } = "tool-like-headers";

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
            if (HasToolLikeAccept(row) && !SentSecFetch(row))
            {
                return true;
            }
        }
        return false;
    }

    // Not sent, empty, or exactly "*/*" (spaces around it do not matter).
    private static bool HasToolLikeAccept(LogRow row)
    {
        if (row.Accept == null)
        {
            return true;
        }

        string accept = row.Accept.Trim();
        if (accept == "")
        {
            return true;
        }
        if (accept == "*/*")
        {
            return true;
        }
        return false;
    }

    // true when Sec-Fetch-Mode or Sec-Fetch-Dest was sent with a value. Sent empty counts as not sent.
    private static bool SentSecFetch(LogRow row)
    {
        if (HasValue(row.SecFetchMode))
        {
            return true;
        }
        if (HasValue(row.SecFetchDest))
        {
            return true;
        }
        return false;
    }

    private static bool HasValue(string? text)
    {
        if (text == null)
        {
            return false;
        }
        if (text == "")
        {
            return false;
        }
        return true;
    }
}
