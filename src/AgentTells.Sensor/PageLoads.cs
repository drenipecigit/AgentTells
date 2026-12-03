using System.Globalization;

namespace AgentTells.Sensor;

// One page load: a non-static row whose time could be read.
public class PageLoad
{
    public DateTime Time { get; set; }

    public long Id { get; set; }

    public string Method { get; set; } = "";

    public int StatusCode { get; set; }
}

// The one place that says what a "page load" is and how a row's time is read. The time rules
// (too-fast, short-dwell, steady-rhythm) all use this, so they always count the same rows.
//
// A page load is any row that is not a static file (CSS, JS, images, fonts). Every method and every
// status counts, so a scanner that only gets 404s is counted too. A row without a path, or with a time
// that can not be read, is not counted - it never crashes a rule.
public static class PageLoads
{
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

    // The visit's page loads, earliest first. Two rows with the same time keep their Id order.
    //
    // The rows come in Id order, and Id order is not time order (a slow request is written later),
    // so the list is sorted here.
    public static List<PageLoad> InTimeOrder(Visit visit)
    {
        ArgumentNullException.ThrowIfNull(visit);

        List<PageLoad> loads = new List<PageLoad>();
        if (visit.Rows == null)
        {
            return loads;
        }

        foreach (LogRow row in visit.Rows)
        {
            if (IsStaticOrUnknown(row.Path))
            {
                continue;
            }

            DateTime time;
            if (!TryReadTime(row.TimeUtc, out time))
            {
                continue;
            }

            PageLoad load = new PageLoad();
            load.Time = time;
            load.Id = row.Id;
            load.Method = row.Method;
            load.StatusCode = row.StatusCode;
            loads.Add(load);
        }

        loads.Sort(CompareByTimeThenId);
        return loads;
    }

    // A row without a path can not be judged, so it is not counted (the same as a static file).
    public static bool IsStaticOrUnknown(string? path)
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
    public static bool TryReadTime(string? text, out DateTime time)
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

    // Earlier time first. Same time: lower Id first (the order the server wrote them).
    private static int CompareByTimeThenId(PageLoad first, PageLoad second)
    {
        int byTime = first.Time.CompareTo(second.Time);
        if (byTime != 0)
        {
            return byTime;
        }
        return first.Id.CompareTo(second.Id);
    }
}
