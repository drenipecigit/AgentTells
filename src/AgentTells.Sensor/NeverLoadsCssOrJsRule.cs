namespace AgentTells.Sensor;

// Hits a visit that got at least one page but never loaded any CSS or JS.
//
// A browser loads the page's CSS and JS by itself after every page. curl and simple scrapers fetch only the
// HTML. So "pages, but no CSS or JS at all" is a sign of a client that is not a browser.
//
// Easy to fool on purpose: one request for a real CSS file is enough. And on a site that caches CSS/JS,
// a returning browser may not ask for them again. That is why this rule gives only a few points.
//
// Every value in a row is attacker text and can be null, "" or in odd case. The rule only compares it.
public class NeverLoadsCssOrJsRule : IRule
{
    public const int PointsWhenHit = 3;

    // Only the ending of the path counts, never the whole name: the Shop puts a fingerprint in its
    // names (/css/site.b9sayid5wm.css). ".css.map" and ".js.map" end with ".map", so they do not count.
    private static readonly string[] CssOrJsEndings = { ".css", ".js", ".mjs" };

    public string Name { get; } = "never-loads-css-or-js";

    public int Points { get; } = PointsWhenHit;

    public bool IsHit(Visit visit)
    {
        ArgumentNullException.ThrowIfNull(visit);
        if (visit.Rows == null)
        {
            return false;
        }

        bool hasPage = false;
        foreach (LogRow row in visit.Rows)
        {
            // One CSS or JS anywhere in the visit is enough. The order in the log does not matter.
            if (IsCssOrJs(row))
            {
                return false;
            }
            if (IsPage(row))
            {
                hasPage = true;
            }
        }
        return hasPage;
    }

    // A page = a GET that really delivered something (2xx) on a path like "/" or "/products/1".
    // A path whose last part has a dot ("/favicon.ico", "/robots.txt") is a static thing, not a page.
    private static bool IsPage(LogRow row)
    {
        if (row.Method == null)
        {
            return false;
        }
        // Ignore case: routing matches the method ignoring case, so "get" really gets the page.
        if (!row.Method.Equals("GET", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        if (row.StatusCode < 200)
        {
            return false;
        }
        if (row.StatusCode > 299)
        {
            return false;
        }
        if (row.Path == null)
        {
            return false;
        }
        // A real path always starts with "/". "" or "products" is never a page.
        if (!row.Path.StartsWith("/", StringComparison.Ordinal))
        {
            return false;
        }

        int lastSlash = row.Path.LastIndexOf('/');
        string lastPart = row.Path.Substring(lastSlash + 1);
        if (lastPart.Contains('.'))
        {
            return false;
        }
        return true;
    }

    // CSS or JS = the path ends with .css, .js or .mjs (any case), and the Shop really had it:
    // 2xx, or 304 (the browser asked again and was told its copy is still good).
    // A made-up "/x.css" gives 404 and does not count. The Sec-Fetch-Dest header is not used:
    // sending it costs an attacker nothing, and curl never sends it anyway.
    private static bool IsCssOrJs(LogRow row)
    {
        if (row.Path == null)
        {
            return false;
        }

        bool hasEnding = false;
        foreach (string ending in CssOrJsEndings)
        {
            if (row.Path.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
            {
                hasEnding = true;
            }
        }
        if (!hasEnding)
        {
            return false;
        }

        if (row.StatusCode == 304)
        {
            return true;
        }
        if (row.StatusCode < 200)
        {
            return false;
        }
        if (row.StatusCode > 299)
        {
            return false;
        }
        return true;
    }
}
