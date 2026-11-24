namespace AgentTells.Sensor;

// Cleans a path from the log so that a rule can compare it with a known path.
// The result is only used to compare, never shown: the report always prints the path exactly as logged.
//
// The path is attacker text. A client can write the same address in many ways, and the Shop still
// answers the same page:
//   "/ADMIN"         -> routing ignores case
//   "//admin"        -> extra slashes
//   "/admin%2Fusers" -> an encoded slash. The server decodes every other %-code before the app
//                       sees the path, but it keeps %2F as it is, so we must turn it into "/" here.
public static class PathText
{
    public static string? Normalize(string? path)
    {
        if (path == null)
        {
            return null;
        }

        // Lower case first, so "%2F" and "%2f" both become "%2f" and need only one replace.
        string text = path.ToLowerInvariant();

        text = text.Replace("%2f", "/");

        // "///" needs two rounds ("///" -> "//" -> "/"), so repeat until no double slash is left.
        while (text.Contains("//"))
        {
            text = text.Replace("//", "/");
        }

        return text;
    }
}
