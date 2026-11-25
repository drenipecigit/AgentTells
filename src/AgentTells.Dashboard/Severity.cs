namespace AgentTells.Dashboard;

// How serious a visit is, as a SOC would sort it. The Swedish names are in the view (_SeverityName).
public enum SeverityLevel
{
    Info,
    Low,
    Medium,
    High,
    Critical
}

// The severity scale. It is FIXED: it follows the sensor's points and is never changed by the what-if
// threshold on the page (decision F-4). That is why it has its own numbers and never uses the threshold.
//
// Calibration (task 3.15): a browser 0 = Info; a curious human or admin who types /admin 5 = Medium;
// a disguised order walker 6 = High; a curl-like tool 8 = High; a scanner 13 = Critical.
public static class Severity
{
    public const int LowFrom = 1;
    public const int MediumFrom = 3;
    public const int HighFrom = 6;
    public const int CriticalFrom = 10;

    // Highest level first: the first one the score reaches is the answer.
    public static SeverityLevel FromScore(int score)
    {
        if (score >= CriticalFrom)
        {
            return SeverityLevel.Critical;
        }
        if (score >= HighFrom)
        {
            return SeverityLevel.High;
        }
        if (score >= MediumFrom)
        {
            return SeverityLevel.Medium;
        }
        if (score >= LowFrom)
        {
            return SeverityLevel.Low;
        }
        return SeverityLevel.Info;
    }

    // The CSS class for a level (ASCII, the stylesheet gives it its color).
    public static string ClassName(SeverityLevel level)
    {
        if (level == SeverityLevel.Critical)
        {
            return "kritisk";
        }
        if (level == SeverityLevel.High)
        {
            return "hog";
        }
        if (level == SeverityLevel.Medium)
        {
            return "medel";
        }
        if (level == SeverityLevel.Low)
        {
            return "lag";
        }
        return "info";
    }
}
