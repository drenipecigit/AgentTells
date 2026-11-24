using System.Globalization;
using AgentTells.Sensor;

namespace AgentTells.VisitReport;

// Prints every visit: how it was grouped, how many rows, the score, the rules that hit, and the rows.
//
// Every text value goes through SafeText.Show, also the ones the Shop wrote itself (TimeUtc, Method, Path),
// because the file could have been edited. Numbers are printed by us, with InvariantCulture
// (a Swedish machine would otherwise print 3,50 instead of 3.50).
// Every line ends with "\n" only, the same on every machine, so a test can count the lines exactly.
public static class VisitPrinter
{
    public static void Print(List<VisitResult> results, int rowCount, TextWriter output)
    {
        WriteLine(output, "Visits: " + Number(results.Count) + " (rows: " + Number(rowCount) + ")");

        int visitNumber = 0;
        foreach (VisitResult result in results)
        {
            visitNumber = visitNumber + 1;
            WriteLine(output, "");
            WriteLine(output, "Visit " + Number(visitNumber) + " of " + Number(results.Count));
            WriteLine(output, "  Grouped by: " + DescribeGrouping(result.Visit));
            WriteLine(output, "  Rows: " + Number(result.Visit.Rows.Count));
            WriteLine(output, "  Score: " + Number(result.Score));
            WriteLine(output, "  Rules hit: " + DescribeRulesHit(result.RulesHit));
            WriteLine(output, "  Suspicious: " + YesOrNo(result.IsSuspicious));

            foreach (LogRow row in result.Visit.Rows)
            {
                WriteLine(output, "    " + DescribeRow(row));
            }
        }
    }

    private static void WriteLine(TextWriter output, string line)
    {
        output.Write(line);
        output.Write('\n');
    }

    private static string Number(long value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private static string DescribeGrouping(Visit visit)
    {
        if (visit.GroupedByCookie)
        {
            return "cookie, VisitorId=" + SafeText.Show(visit.VisitorId);
        }
        return "ClientIp + UserAgent, ClientIp=" + SafeText.Show(visit.ClientIp) +
            " UserAgent=" + SafeText.Show(visit.UserAgent);
    }

    private static string DescribeRulesHit(List<string> rulesHit)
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

    private static string YesOrNo(bool value)
    {
        if (value)
        {
            return "yes";
        }
        return "no";
    }

    private static string YesNoOrNull(bool? value)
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

    private static string DescribeRow(LogRow row)
    {
        return "Id=" + Number(row.Id) +
            " TimeUtc=" + SafeText.Show(row.TimeUtc) +
            " Method=" + SafeText.Show(row.Method) +
            " Path=" + SafeText.Show(row.Path) +
            " StatusCode=" + Number(row.StatusCode) +
            " DurationMs=" + row.DurationMs.ToString("0.00", CultureInfo.InvariantCulture) +
            " ClientIp=" + SafeText.Show(row.ClientIp) +
            " UserAgent=" + SafeText.Show(row.UserAgent) +
            " Referer=" + SafeText.Show(row.Referer) +
            " AcceptLanguage=" + SafeText.Show(row.AcceptLanguage) +
            " Accept=" + SafeText.Show(row.Accept) +
            " SecFetchMode=" + SafeText.Show(row.SecFetchMode) +
            " SecFetchDest=" + SafeText.Show(row.SecFetchDest) +
            " VisitorId=" + SafeText.Show(row.VisitorId) +
            " VisitorCookieSent=" + YesNoOrNull(row.VisitorCookieSent) +
            " UserId=" + SafeText.Show(row.UserId);
    }
}
