namespace AgentTells.Dashboard.Security;

// Makes sure the Shop only listens on 127.0.0.1.
// The lab app has deliberate security holes, so it must never be reachable from another machine.
public static class LocalOnlyGuard
{
    // Returns true only if the list has at least one URL and every URL uses the host 127.0.0.1.
    public static bool AreAllUrlsLoopback(IEnumerable<string> urls)
    {
        bool foundAnyUrl = false;
        foreach (string url in urls)
        {
            foundAnyUrl = true;
            if (!IsLoopbackUrl(url))
            {
                return false;
            }
        }

        // No URLs means Kestrel would pick its own default address. We refuse that (fail closed).
        if (!foundAnyUrl)
        {
            return false;
        }

        return true;
    }

    // Collects the URLs Kestrel will listen on, from the two places in configuration where they can be set:
    // 1. The "urls" setting. This is filled by --urls, ASPNETCORE_URLS, launchSettings.json or appsettings.
    //    Several URLs are separated with ";".
    // 2. Kestrel endpoints in appsettings, for example "Kestrel:Endpoints:Main:Url".
    public static List<string> GetConfiguredUrls(IConfiguration configuration)
    {
        List<string> urls = new List<string>();

        string? urlsSetting = configuration["urls"];
        if (!string.IsNullOrWhiteSpace(urlsSetting))
        {
            string[] parts = urlsSetting.Split(';');
            foreach (string part in parts)
            {
                string trimmedPart = part.Trim();
                if (trimmedPart.Length > 0)
                {
                    urls.Add(trimmedPart);
                }
            }
        }

        IConfigurationSection endpointsSection = configuration.GetSection("Kestrel:Endpoints");
        foreach (IConfigurationSection endpoint in endpointsSection.GetChildren())
        {
            string? endpointUrl = endpoint["Url"];
            if (!string.IsNullOrWhiteSpace(endpointUrl))
            {
                urls.Add(endpointUrl);
            }
        }

        return urls;
    }

    // Called at startup, before anything listens. Throws so the app refuses to start.
    public static void ThrowIfNotLoopback(IConfiguration configuration)
    {
        // http_ports and https_ports (ASPNETCORE_HTTP_PORTS / ASPNETCORE_HTTPS_PORTS) bind to all
        // network interfaces, so they are never allowed.
        string? httpPorts = configuration["http_ports"];
        if (!string.IsNullOrWhiteSpace(httpPorts))
        {
            throw new InvalidOperationException(
                "Refusing to start: http_ports is set, which listens on all network interfaces. Use a 127.0.0.1 URL instead.");
        }

        string? httpsPorts = configuration["https_ports"];
        if (!string.IsNullOrWhiteSpace(httpsPorts))
        {
            throw new InvalidOperationException(
                "Refusing to start: https_ports is set, which listens on all network interfaces. Use a 127.0.0.1 URL instead.");
        }

        List<string> urls = GetConfiguredUrls(configuration);
        if (!AreAllUrlsLoopback(urls))
        {
            string urlList = string.Join(", ", urls);
            throw new InvalidOperationException(
                "Refusing to start: every URL must use 127.0.0.1. Configured URLs: [" + urlList + "]");
        }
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
