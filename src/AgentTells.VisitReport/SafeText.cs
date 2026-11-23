using System.Globalization;
using System.Text;

namespace AgentTells.VisitReport;

// Makes a text safe to print in a terminal.
//
// Everything in the log came from a client, so it is attacker text. A terminal acts on some characters:
// ESC starts control sequences (colors, clearing the screen, moving the cursor), \r jumps back to the start
// of the line, \n starts a new (fake) line, and some Unicode characters make text read backwards.
//
// The rule is an allowlist, which is easy to check: only printable ASCII (space to ~) is printed as it is.
// Every other character is printed as \u and its four hex digits, for example ESC becomes \u001B.
// The value is put in quotes, so null (no quotes) and "" (two quotes) look different, and " and \ inside
// the value are escaped, so a value can not fake its own end quote or a fake escape.
public static class SafeText
{
    // Longer values are cut by Show. The full value is still in the log file.
    public const int MaxLength = 100;

    // For every value from the log: escaped AND cut to MaxLength.
    public static string Show(string? value)
    {
        if (value == null)
        {
            return "null";
        }

        // Cut BEFORE escaping, so an escape (like \u001B) is never cut in half.
        if (value.Length <= MaxLength)
        {
            return QuoteAndEscape(value);
        }

        string kept = value.Substring(0, MaxLength);
        return QuoteAndEscape(kept) + "...(cut, " + value.Length.ToString(CultureInfo.InvariantCulture) + " chars)";
    }

    // ONLY for the path in an error message: escaped, but never cut, so the person sees which file was meant.
    // Never use it for a value from the log: those are attacker text and can be 2000 characters long.
    // (A test checks that only ReportApp uses it, once, for the path.)
    public static string ShowWhole(string? value)
    {
        if (value == null)
        {
            return "null";
        }
        return QuoteAndEscape(value);
    }

    private static string QuoteAndEscape(string value)
    {
        StringBuilder text = new StringBuilder();
        text.Append('"');
        foreach (char c in value)
        {
            if (c == '"')
            {
                text.Append("\\\"");
            }
            else if (c == '\\')
            {
                text.Append("\\\\");
            }
            else if (c >= ' ' && c <= '~')
            {
                text.Append(c);
            }
            else
            {
                int code = c;
                text.Append("\\u");
                text.Append(code.ToString("X4", CultureInfo.InvariantCulture));
            }
        }
        text.Append('"');
        return text.ToString();
    }
}
