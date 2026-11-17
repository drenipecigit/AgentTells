namespace AgentTells.Shop.Security;

// Makes sure the Shop only listens on 127.0.0.1.
// The lab app has deliberate security holes, so it must never be reachable from another machine.
public static class LocalOnlyGuard
{
    // Returns true only if the list has at least one URL and every URL uses the host 127.0.0.1.
    public static bool AreAllUrlsLoopback(IEnumerable<string> urls)
    {
        int count = 0;
        foreach (string url in urls)
        {
            count = count + 1;
            if (!IsLoopbackUrl(url))
            {
                return false;
            }
        }

        // No URLs means Kestrel would pick its own default address. We refuse that (fail closed).
        if (count == 0)
        {
            return false;
        }

        return true;
    }

    // Strict on purpose: only the exact host 127.0.0.1 is allowed.
    // "localhost" is refused because Kestrel binds it to both 127.0.0.1 and ::1.
    // Wildcards like "*" or "+" do not parse as a host, so they are refused too.
    private static bool IsLoopbackUrl(string url)
    {
        Uri? uri;
        bool parsed = Uri.TryCreate(url, UriKind.Absolute, out uri);
        if (!parsed || uri == null)
        {
            return false;
        }

        if (uri.Host == "127.0.0.1")
        {
            return true;
        }

        return false;
    }
}
