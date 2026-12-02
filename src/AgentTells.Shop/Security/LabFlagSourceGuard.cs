using System.Collections;

namespace AgentTells.Shop.Security;

// The lab holes may only be turned on with the command line argument --Shop:EnableVulnerabilities=true.
// ASP.NET Core also reads environment variables, so a variable left behind in a window (or set by a
// launch profile) could turn the holes on without anyone noticing. This guard refuses to start then.
// Called at startup, right after LocalOnlyGuard and before any database file is created.
public static class LabFlagSourceGuard
{
    // Every environment variable name that ASP.NET Core reads as "Shop:EnableVulnerabilities":
    // "__" and ":" both mean a section, and the prefixes ASPNETCORE_ and DOTNET_ are removed.
    private static readonly string[] FlagVariableNames =
    {
        "Shop__EnableVulnerabilities",
        "Shop:EnableVulnerabilities",
        "ASPNETCORE_Shop__EnableVulnerabilities",
        "ASPNETCORE_Shop:EnableVulnerabilities",
        "DOTNET_Shop__EnableVulnerabilities",
        "DOTNET_Shop:EnableVulnerabilities",
    };

    // Program.cs passes Environment.GetEnvironmentVariables(). Tests pass their own list, so no test
    // ever has to set a real environment variable.
    public static void ThrowIfSetByEnvironment(IDictionary environmentVariables)
    {
        foreach (DictionaryEntry variable in environmentVariables)
        {
            string name = variable.Key.ToString() ?? "";
            string? value = variable.Value as string;

            if (!IsFlagVariableName(name))
            {
                continue;
            }

            // Same rule as LabSettings: only a value that really turns the holes on is refused.
            if (LabSettings.ValueMeansOn(value))
            {
                throw new InvalidOperationException(
                    "Refusing to start: the lab holes are turned on by the environment variable " + name +
                    ". Remove it, and turn the lab holes on only with the command line argument " +
                    "--Shop:EnableVulnerabilities=true.");
            }
        }
    }

    // Windows variable names are not case sensitive, and neither is configuration, so the
    // comparison ignores case.
    private static bool IsFlagVariableName(string name)
    {
        foreach (string flagName in FlagVariableNames)
        {
            if (string.Equals(name, flagName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
