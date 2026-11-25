namespace AgentTells.Dashboard;

// Which color a visit gets on the page. The color is a CSS class from the dashboard's own stylesheet,
// never a style written into the page (the policy blocks those).
//
// The color is never the only signal: the page also writes the meaning in words next to it
// (Misstankt / Nara / Normal), so it can be read without seeing colors.
//
// The class names are ASCII on purpose (web files are ASCII only). The Swedish words are in the view.
public static class DashboardLook
{
    public const string Suspicious = "misstankt";
    public const string Near = "nara";
    public const string Normal = "normal";

    // "Near" = up to this many points below the threshold. At threshold 6: 3, 4 and 5.
    public const int NearPoints = 3;

    // The ONE compare against the threshold on the whole page: the "Misstankta" card and the row color both
    // go through here. At the threshold counts as suspicious. (The threshold marker on the score bar is a
    // position, not a compare: it is drawn at BarWidth of the same threshold value.)
    // Why only one: in report 17 the same compare was written in two places, and Stryker showed that one of
    // them could be changed without any test noticing. A source test checks that it stays written once.
    public static bool IsSuspicious(int score, int threshold)
    {
        return score >= threshold;
    }

    // At or above the threshold: suspicious (red). Up to NearPoints below it: near (yellow). Else normal (green).
    public static string ScoreClass(int score, int threshold)
    {
        if (IsSuspicious(score, threshold))
        {
            return Suspicious;
        }

        // Not a compare against the threshold itself, but against where "near" starts (3 points below it).
        int nearFrom = threshold - NearPoints;
        if (score >= nearFrom)
        {
            return Near;
        }
        return Normal;
    }
}
