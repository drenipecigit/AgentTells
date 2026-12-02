namespace AgentTells.Sensor;

// Hits a visit with 5 or more page loads that came less than 0.5 s after the page load before them.
//
// A person needs time to see a page before the next click. In phase 5 the fastest real click by a human was
// 0.8 s, while the agents had dozens of gaps around 0.05-0.2 s. Unlike too-fast (10 in 5 s), this rule also
// sees an agent that makes a few fast requests and then stops to think.
//
// Redirects: when the server answers 3xx, the browser asks for the new address at once, without the person
// doing anything. So a GET that comes right after a 3xx answer is not counted (for example POST /login -> 302
// -> GET /orders). Those were the only very short gaps the humans had in phase 5.
//
// Page loads and their times come from PageLoads, the same definition too-fast uses.
//
// Easy to avoid on purpose: a script that waits more than 0.5 s between requests never hits.
public class ShortDwellRule : IRule
{
    public const int PointsWhenHit = 3;

    // A gap shorter than this is "too short to read the page".
    public const int ShortGapMilliseconds = 500;

    // How many short gaps it takes to hit.
    public const int GapLimit = 5;

    public string Name { get; } = "short-dwell";

    public int Points { get; } = PointsWhenHit;

    public bool IsHit(Visit visit)
    {
        ArgumentNullException.ThrowIfNull(visit);

        // Earliest first.
        List<PageLoad> loads = PageLoads.InTimeOrder(visit);

        TimeSpan shortGap = TimeSpan.FromMilliseconds(ShortGapMilliseconds);
        int shortGaps = 0;
        for (int i = 1; i < loads.Count; i++)
        {
            PageLoad before = loads[i - 1];
            PageLoad current = loads[i];

            if (IsRedirectFollower(before, current))
            {
                continue;
            }

            TimeSpan gap = current.Time - before.Time;
            if (gap < shortGap)
            {
                shortGaps = shortGaps + 1;
            }
        }

        if (shortGaps >= GapLimit)
        {
            return true;
        }
        return false;
    }

    // true = the page load before answered 3xx, and this one is a GET: the browser followed the redirect.
    private static bool IsRedirectFollower(PageLoad before, PageLoad current)
    {
        if (before.StatusCode < 300)
        {
            return false;
        }
        if (before.StatusCode > 399)
        {
            return false;
        }
        return string.Equals(current.Method, "GET", StringComparison.OrdinalIgnoreCase);
    }
}
