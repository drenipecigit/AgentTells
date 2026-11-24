using System.Globalization;

namespace AgentTells.Sensor;

// Hits a visit that asks for 10 or more addresses within 5 seconds.
//
// A person reads a page before clicking the next one. A script asks for the next address as soon as the
// last answer came back - often a few milliseconds later. So many requests in a short time are a sign
// of a script.
//
// Static files (CSS, JS, images, fonts) are NOT counted: a browser loads many of them at the same time
// after every page. Everything else counts, any method and any status, so a scanner that only gets 404s
// is counted too.
//
// The time is the row's TimeUtc text, written by the server when the request started. The rows come
// in Id order, and Id order is not time order (a slow request is written later), so the rule sorts the
// times itself. A row whose time can not be read is not counted - it never crashes the rule.
//
// Easy to avoid on purpose: a script that waits one second between requests never hits.
public class TooFastRule : IRule
{
    public const int PointsWhenHit = 3;

    public const int RowLimit = 10;

    public const int WindowSeconds = 5;

    // The one format the Shop writes, for example "2026-11-23T14:05:09.123Z". T and Z are literal letters.
    private const string TimeFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    // Compared with the end of the path, ignoring case. ".css.map" and ".js.map" end with ".map".
    private static readonly string[] StaticEndings =
    {
        ".css",
        ".js",
        ".mjs",
        ".map",
        ".ico",
        ".png",
        ".jpg",
        ".jpeg",
        ".gif",
        ".svg",
        ".webp",
        ".woff",
        ".woff2",
        ".ttf",
    };

    public string Name { get; } = "too-fast";

    public int Points { get; } = PointsWhenHit;

    public bool IsHit(Visit visit)
    {
        ArgumentNullException.ThrowIfNull(visit);
        if (visit.Rows == null)
        {
            return false;
        }

        List<DateTime> times = new List<DateTime>();
        foreach (LogRow row in visit.Rows)
        {
            if (IsStaticOrUnknown(row.Path))
            {
                continue;
            }

            DateTime time;
            if (TryReadTime(row.TimeUtc, out time))
            {
                times.Add(time);
            }
        }

        // Earliest first.
        times.Sort();

        // Look at every group of RowLimit times next to each other: first = times[i], last = times[i + 9].
        // If the last one is at most WindowSeconds after the first one, that is too fast.
        TimeSpan window = TimeSpan.FromSeconds(WindowSeconds);
        for (int i = 0; i <= times.Count - RowLimit; i++)
        {
            DateTime first = times[i];
            DateTime last = times[i + RowLimit - 1];
            if (last - first <= window)
            {
                return true;
            }
        }
        return false;
    }

    // A row without a path can not be judged, so it is not counted (the same as a static file).
    private static bool IsStaticOrUnknown(string? path)
    {
        if (path == null)
        {
            return true;
        }

        foreach (string ending in StaticEndings)
        {
            if (path.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    // Reads exactly the Shop's format. Anything else (another format, an offset like "+02:00", month 13,
    // "", null) gives false. TryParseExact never throws for bad text.
    private static bool TryReadTime(string? text, out DateTime time)
    {
        if (text == null)
        {
            time = DateTime.MinValue;
            return false;
        }

        // AssumeUniversal: the text is UTC. AdjustToUniversal: keep it as UTC, do not turn it into local time.
        DateTimeStyles styles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal;
        return DateTime.TryParseExact(text, TimeFormat, CultureInfo.InvariantCulture, styles, out time);
    }
}
