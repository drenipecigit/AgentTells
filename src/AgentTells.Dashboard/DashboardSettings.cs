namespace AgentTells.Dashboard;

// The one setting the dashboard needs: which request log file to show.
public class DashboardSettings
{
    public string LogPath { get; }

    public DashboardSettings(string logPath)
    {
        LogPath = logPath;
    }

    // Reads "Dashboard:LogPath". There is no default on purpose: nothing to guess, so a missing path stops
    // the start with a clear message instead of showing some other file.
    // A relative path is placed in the content root (the Dashboard project folder), the same rule as the Shop.
    public static DashboardSettings FromConfiguration(IConfiguration configuration, string contentRootPath)
    {
        string? path = configuration["Dashboard:LogPath"];
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException(
                "Refusing to start: Dashboard:LogPath is missing. Start with --Dashboard:LogPath=<path to requestlog.db>.");
        }

        if (Path.IsPathRooted(path))
        {
            return new DashboardSettings(path);
        }

        return new DashboardSettings(Path.Combine(contentRootPath, path));
    }
}
