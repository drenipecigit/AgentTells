namespace AgentTells.Sensor;

// Hits a visit that asks for 10 or more addresses within 5 seconds.
//
// A person reads a page before clicking the next one. A script asks for the next address as soon as the
// last answer came back - often a few milliseconds later. So many requests in a short time are a sign
// of a script.
//
// Only page loads count (see PageLoads): static files (CSS, JS, images, fonts) are NOT counted, because a
// browser loads many of them at the same time after every page. Everything else counts, any method and any
// status, so a scanner that only gets 404s is counted too.
//
// The time is the row's TimeUtc text, written by the server when the request started. PageLoads sorts the
// times, because Id order is not time order. A row whose time can not be read is not counted.
//
// Easy to avoid on purpose: a script that waits one second between requests never hits.
public class TooFastRule : IRule
{
    public const int PointsWhenHit = 3;

    public const int RowLimit = 10;

    public const int WindowSeconds = 5;

    public string Name { get; } = "too-fast";

    public int Points { get; } = PointsWhenHit;

    public bool IsHit(Visit visit)
    {
        ArgumentNullException.ThrowIfNull(visit);

        // Earliest first.
        List<PageLoad> loads = PageLoads.InTimeOrder(visit);

        // Look at every group of RowLimit page loads next to each other: first = loads[i], last = loads[i + 9].
        // If the last one is at most WindowSeconds after the first one, that is too fast.
        TimeSpan window = TimeSpan.FromSeconds(WindowSeconds);
        for (int i = 0; i <= loads.Count - RowLimit; i++)
        {
            DateTime first = loads[i].Time;
            DateTime last = loads[i + RowLimit - 1].Time;
            if (last - first <= window)
            {
                return true;
            }
        }
        return false;
    }
}
