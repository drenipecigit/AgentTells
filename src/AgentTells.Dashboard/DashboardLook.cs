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

    // At or above the threshold: suspicious (red). Up to NearPoints below it: near (yellow). Else normal (green).
    public static string ScoreClass(int score, int threshold)
    {
        if (score >= threshold)
        {
            return Suspicious;
        }
        if (score >= threshold - NearPoints)
        {
            return Near;
        }
        return Normal;
    }
}
