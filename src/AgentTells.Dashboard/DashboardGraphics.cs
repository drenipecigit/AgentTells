using System.Globalization;
using AgentTells.Sensor;

namespace AgentTells.Dashboard;

// The numbers behind the page's SVG pictures: the score bar, the timeline and the rule chart.
//
// Why SVG attributes: the policy blocks every style written into the page, so a bar can not get its width
// from a style. An SVG rect has its own width attribute, which is not a style, so the policy allows it.
// Colors are CSS classes from the dashboard's stylesheet.
//
// Every number here is computed by this code (whole numbers). Nothing from the log is ever written into
// an attribute: only these numbers and fixed class names.
public static class DashboardGraphics
{
    // ---- Score bar ----

    // The bar is this many SVG units long.
    public const int BarLength = 220;

    // The highest score a visit can get: every rule hits. Today 22. Computed, so a new rule is counted too.
    public static int MaxScore()
    {
        int sum = 0;
        foreach (IRule rule in SensorRules.All())
        {
            sum = sum + rule.Points;
        }
        return sum;
    }

    // How long the filled part of the bar is. Also used for the threshold marker (the x where that score ends).
    // The scale is the same for every visit, so two bars can be compared.
    public static int BarWidth(int score)
    {
        int max = MaxScore();
        if (score <= 0)
        {
            return 0;
        }
        if (score >= max)
        {
            return BarLength;
        }
        return score * BarLength / max;
    }

    // ---- Time ----

    // The one format the Shop writes, for example "2026-11-23T14:05:09.123Z". The same format as TooFastRule.
    // A copy, because the rule's own reader is private and the sensor is not changed for the dashboard.
    private const string TimeFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    // Reads exactly the Shop's format, as UTC. Anything else gives false. TryParseExact never throws.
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

    // ---- Timeline ----

    // The timeline is 600 units wide. Dots go from x = 10 (the earliest row) to x = 590 (the latest).
    public const int TimelineWidth = 600;
    public const int TimelineLeft = 10;
    public const int TimelineUsable = 580;

    // One dot per row with a readable time, in the rows' own order.
    // A row whose time can not be read gets no dot (it is counted by UnreadableTimes instead).
    public static List<TimelineDot> TimelineDots(List<LogRow> rows)
    {
        List<TimelineDot> dots = new List<TimelineDot>();

        DateTime earliest;
        DateTime latest;
        if (!FindEarliestAndLatest(rows, out earliest, out latest))
        {
            return dots;
        }

        // Whole milliseconds, so the math stays in whole numbers.
        long spanMs = (long)(latest - earliest).TotalMilliseconds;

        foreach (LogRow row in rows)
        {
            DateTime time;
            if (!TryReadTime(row.TimeUtc, out time))
            {
                continue;
            }

            TimelineDot dot = new TimelineDot();
            dot.Row = row;
            dot.Kind = KindOf(row.StatusCode);

            // Every row at the same moment: all dots at the left (no division by zero).
            if (spanMs == 0)
            {
                dot.X = TimelineLeft;
            }
            else
            {
                long sinceEarliestMs = (long)(time - earliest).TotalMilliseconds;
                dot.X = TimelineLeft + (int)(sinceEarliestMs * TimelineUsable / spanMs);
            }
            dots.Add(dot);
        }
        return dots;
    }

    public static int UnreadableTimes(List<LogRow> rows)
    {
        int count = 0;
        foreach (LogRow row in rows)
        {
            DateTime time;
            if (!TryReadTime(row.TimeUtc, out time))
            {
                count = count + 1;
            }
        }
        return count;
    }

    // The time from the earliest to the latest readable row, for example "12.5 s".
    public static string SpanText(List<LogRow> rows)
    {
        DateTime earliest;
        DateTime latest;
        double seconds = 0;
        if (FindEarliestAndLatest(rows, out earliest, out latest))
        {
            seconds = (latest - earliest).TotalSeconds;
        }
        return seconds.ToString("0.0", CultureInfo.InvariantCulture) + " s";
    }

    // false when no row has a readable time.
    private static bool FindEarliestAndLatest(List<LogRow> rows, out DateTime earliest, out DateTime latest)
    {
        earliest = DateTime.MaxValue;
        latest = DateTime.MinValue;
        bool foundAny = false;

        foreach (LogRow row in rows)
        {
            DateTime time;
            if (!TryReadTime(row.TimeUtc, out time))
            {
                continue;
            }

            foundAny = true;
            if (time < earliest)
            {
                earliest = time;
            }
            if (time > latest)
            {
                latest = time;
            }
        }
        return foundAny;
    }

    // 400 and up are errors (404 for a guessed path, for example). Everything below counts as ok.
    private static string KindOf(int statusCode)
    {
        if (statusCode >= 400)
        {
            return "fel";
        }
        return "ok";
    }

    // ---- Rule chart ----

    // The longest bar in the rule chart.
    public const int RuleBarLength = 300;

    // One line per rule, in the sensor's own order: on how many visits it hit.
    // The rule that hit most visits gets the whole bar, the others a part of it.
    public static List<RuleCount> RuleCounts(List<VisitResult> results)
    {
        List<RuleCount> counts = new List<RuleCount>();
        int highest = 0;

        foreach (IRule rule in SensorRules.All())
        {
            RuleCount count = new RuleCount();
            count.Name = rule.Name;
            foreach (VisitResult result in results)
            {
                // Contains: a name that is in the list twice still counts as one visit.
                if (result.RulesHit.Contains(rule.Name))
                {
                    count.Count = count.Count + 1;
                }
            }
            if (count.Count > highest)
            {
                highest = count.Count;
            }
            counts.Add(count);
        }

        foreach (RuleCount count in counts)
        {
            // No rule hit at all: every bar stays empty (no division by zero).
            if (highest == 0)
            {
                count.Width = 0;
            }
            else
            {
                count.Width = count.Count * RuleBarLength / highest;
            }
        }
        return counts;
    }
}
