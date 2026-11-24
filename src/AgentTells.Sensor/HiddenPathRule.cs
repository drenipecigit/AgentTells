namespace AgentTells.Sensor;

// Hits a visit that asks for a path no link leads to.
//
// The Shop's /admin page is hidden: no page links to it. A normal user who clicks around can never
// end up there. The other paths are well-known targets that scanners try on every site.
// So asking for one of them is a sign of a client that guesses addresses instead of following links.
//
// Any status counts: with the lab flag off, /admin answers 404, and the try itself is the signal.
// Any method counts too: "POST /admin" is the same probe.
//
// The path is attacker text. It is cleaned with PathText.Normalize before it is compared, so
// "/ADMIN", "//admin" and "/admin%2Fusers" are seen as the same address as "/admin".
public class HiddenPathRule : IRule
{
    public const int PointsWhenHit = 5;

    // Stored in lower case, because the cleaned path is in lower case.
    private static readonly string[] HiddenPaths =
    {
        "/admin",
        "/administrator",
        "/.env",
        "/.git",
        "/wp-admin",
        "/wp-login.php",
        "/xmlrpc.php",
        "/phpmyadmin",
        "/server-status",
        "/config.php",
    };

    public string Name { get; } = "asks-for-hidden-path";

    public int Points { get; } = PointsWhenHit;

    public bool IsHit(Visit visit)
    {
        ArgumentNullException.ThrowIfNull(visit);
        if (visit.Rows == null)
        {
            return false;
        }

        foreach (LogRow row in visit.Rows)
        {
            if (IsHidden(row.Path))
            {
                return true;
            }
        }
        return false;
    }

    // Hidden = the cleaned path is exactly a hidden path ("/admin"), or a path under it ("/admin/users").
    // The "/" after the name matters: "/administrator" must not count as "/admin" with more letters,
    // and "/adminguide" or "/.github" are other names, not the hidden ones.
    private static bool IsHidden(string? path)
    {
        string? cleanPath = PathText.Normalize(path);
        if (cleanPath == null)
        {
            return false;
        }

        foreach (string hiddenPath in HiddenPaths)
        {
            if (cleanPath == hiddenPath)
            {
                return true;
            }
            if (cleanPath.StartsWith(hiddenPath + "/", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }
}
