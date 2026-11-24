using System.Globalization;
using AgentTells.Sensor;
using AgentTells.VisitReport;

namespace AgentTells.Dashboard;

// Turns values into the text the page shows. The same rules as the visit report (VisitPrinter):
//
// - Every text value from the log goes through SafeText.Show: printable ASCII stays, every other character
//   becomes \u and four hex digits (so ESC, newlines and right-to-left marks are visible, never acted on),
//   the value is put in quotes (null and "" look different), and long values are cut to 100 characters.
// - Numbers are written by us, with InvariantCulture.
//
// This is NOT the HTML protection. The page writes every value with Razor's @, which HTML-encodes it
// (< becomes &lt;, " becomes &quot;). SafeText is an extra layer for what a person sees.
public static class DashboardText
{
    public static string Show(string? value)
    {
        return SafeText.Show(value);
    }

    public static string Number(long value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    public static string Duration(double milliseconds)
    {
        return milliseconds.ToString("0.00", CultureInfo.InvariantCulture);
    }

    public static string YesOrNo(bool value)
    {
        if (value)
        {
            return "yes";
        }
        return "no";
    }

    public static string TrueFalseOrNull(bool? value)
    {
        if (value == null)
        {
            return "null";
        }
        if (value == true)
        {
            return "true";
        }
        return "false";
    }

    public static string DescribeGrouping(Visit visit)
    {
        if (visit.GroupedByCookie)
        {
            return "cookie, VisitorId=" + SafeText.Show(visit.VisitorId);
        }
        return "ClientIp + UserAgent, ClientIp=" + SafeText.Show(visit.ClientIp) +
            " UserAgent=" + SafeText.Show(visit.UserAgent);
    }

    public static string DescribeRulesHit(List<string> rulesHit)
    {
        if (rulesHit.Count == 0)
        {
            return "(none)";
        }

        List<string> shown = new List<string>();
        foreach (string name in rulesHit)
        {
            shown.Add(SafeText.Show(name));
        }
        return string.Join(", ", shown);
    }
}
