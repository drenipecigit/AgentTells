using AgentTells.Sensor;

namespace AgentTells.Dashboard;

// The three things a person can choose with plain links (no forms, no JavaScript):
//   ?grans=  what-if threshold: 5, 6, 8 or 10
//   ?visa=   which visits are listed: alla, misstankta, normala ("not suspicious")
//   ?live=1  reload the page every 10 seconds
//
// Security: the query string is attacker text. It is never parsed as a number and never written into the
// page. Each value is compared with a short allow list, exactly; anything else gives the default.
// The page then only uses OUR values (an int from the list, a fixed word), so nothing from the query can
// reach the HTML. A test sends a marker text in every parameter and checks it is never in the answer.
public static class DashboardQuery
{
    public const string FilterAll = "alla";
    public const string FilterSuspicious = "misstankta";
    public const string FilterNotSuspicious = "normala";

    // The thresholds the page offers, in the order of its links.
    public static List<int> Thresholds()
    {
        List<int> thresholds = new List<int>();
        thresholds.Add(5);
        thresholds.Add(6);
        thresholds.Add(8);
        thresholds.Add(10);
        return thresholds;
    }

    // Exact text compares, no number parsing: "06", " 6", "6.0" and "+6" are not 6, and nothing can overflow.
    public static int ReadThreshold(string? text)
    {
        if (text == "5")
        {
            return 5;
        }
        if (text == "6")
        {
            return 6;
        }
        if (text == "8")
        {
            return 8;
        }
        if (text == "10")
        {
            return 10;
        }
        return Suspicion.FromScore;
    }

    // Exact and case-sensitive: "MISSTANKTA" is not on the list.
    public static string ReadFilter(string? text)
    {
        if (text == FilterSuspicious)
        {
            return FilterSuspicious;
        }
        if (text == FilterNotSuspicious)
        {
            return FilterNotSuspicious;
        }
        return FilterAll;
    }

    // Only "1". Not "true", not "on".
    public static bool ReadLive(string? text)
    {
        if (text == "1")
        {
            return true;
        }
        return false;
    }

    // Is a visit with this score listed? Uses the page's one threshold compare (DashboardLook.IsSuspicious).
    // "normala" = not suspicious, so near (yellow) visits are listed there too (decision F-12).
    public static bool Shows(string filter, int score, int threshold)
    {
        if (filter == FilterSuspicious)
        {
            return DashboardLook.IsSuspicious(score, threshold);
        }
        if (filter == FilterNotSuspicious)
        {
            return !DashboardLook.IsSuspicious(score, threshold);
        }
        return true;
    }

    // A link to the page with these choices. Built only from values that already passed the allow list.
    // Razor writes it into href and encodes "&" as "&amp;", which is correct HTML.
    public static string Link(int threshold, string filter, bool live)
    {
        string link = "/?grans=" + DashboardText.Number(threshold) + "&visa=" + filter;
        if (live)
        {
            link = link + "&live=1";
        }
        return link;
    }

    // The CSS class for a choice link: the active one is marked, so the person sees what is chosen.
    public static string LinkClass(bool active)
    {
        if (active)
        {
            return "val aktiv";
        }
        return "val";
    }
}
