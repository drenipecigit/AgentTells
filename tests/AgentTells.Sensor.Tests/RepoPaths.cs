namespace AgentTells.Sensor.Tests;

// Finds folders inside this repository, so tests can read the real source files.
// It walks up from the test bin folder (which is inside the repo) until it finds AgentTells.slnx.
// A copy of the one in AgentTells.Tests, because this project must not reference that one.
public static class RepoPaths
{
    public static string FindRepoRoot()
    {
        DirectoryInfo? folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null)
        {
            string solutionFile = Path.Combine(folder.FullName, "AgentTells.slnx");
            if (File.Exists(solutionFile))
            {
                return folder.FullName;
            }
            folder = folder.Parent;
        }

        throw new InvalidOperationException("Could not find AgentTells.slnx above " + AppContext.BaseDirectory);
    }

    public static string FindSensorFolder()
    {
        return Path.Combine(FindRepoRoot(), "src", "AgentTells.Sensor");
    }
}
