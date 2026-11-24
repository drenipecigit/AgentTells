using System.Reflection;

namespace AgentTells.Dashboard.Tests;

// Checks on the dashboard's own files: what it references, and that its copy of the guard stays the same
// as the Shop's. These are green from the start, so each was forced red by hand once.
public class DashboardSourceTests
{
    private static string ReadDashboardFile(params string[] parts)
    {
        string path = RepoPaths.FindDashboardFolder();
        foreach (string part in parts)
        {
            path = Path.Combine(path, part);
        }
        return File.ReadAllText(path);
    }

    private static int CountOccurrences(string text, string part)
    {
        int count = 0;
        int start = text.IndexOf(part, StringComparison.Ordinal);
        while (start >= 0)
        {
            count = count + 1;
            start = text.IndexOf(part, start + part.Length, StringComparison.Ordinal);
        }
        return count;
    }

    [Fact]
    public void ProjectFile_OnlyProjectReferenceIsTheVisitReport()
    {
        string text = ReadDashboardFile("AgentTells.Dashboard.csproj");

        Assert.Equal(1, CountOccurrences(text, "<ProjectReference"));
        Assert.Contains("<ProjectReference Include=\"..\\AgentTells.VisitReport\\AgentTells.VisitReport.csproj\" />", text);
    }

    [Fact]
    public void ProjectFile_HasNoPackageReference()
    {
        // The SQLite package comes with the visit report, in the same version as the Shop.
        Assert.DoesNotContain("PackageReference", ReadDashboardFile("AgentTells.Dashboard.csproj"));
    }

    [Fact]
    public void ProjectFile_NeverNamesTheShop()
    {
        Assert.DoesNotContain("AgentTells.Shop", ReadDashboardFile("AgentTells.Dashboard.csproj"));
    }

    [Fact]
    public void CompiledDashboard_DoesNotReferenceTheShop()
    {
        AssemblyName[] references = typeof(Program).Assembly.GetReferencedAssemblies();

        foreach (AssemblyName reference in references)
        {
            string name = reference.Name ?? "";
            Assert.False(name.StartsWith("AgentTells.Shop", StringComparison.Ordinal), "The dashboard references " + name);
        }
    }

    [Fact]
    public void HasNoLaunchSettings()
    {
        // No launch profile: "dotnet run" can then never open a browser, pick another URL, or switch to
        // Development (which would show the developer error page with stack traces).
        string path = Path.Combine(RepoPaths.FindDashboardFolder(), "Properties", "launchSettings.json");

        Assert.False(File.Exists(path));
    }

    [Fact]
    public void Settings_ListenOnlyOn127001_AndAllowOnlyThatHost()
    {
        string text = ReadDashboardFile("appsettings.json");

        Assert.Contains("\"urls\": \"http://127.0.0.1:5080\"", text);
        Assert.Contains("\"AllowedHosts\": \"127.0.0.1\"", text);
    }

    // The guard is a copy of the Shop's (decision C-1 B: the Shop is not changed). This test keeps the
    // copies the same: every line must be equal except the namespace line.
    [Fact]
    public void GuardCopy_IsTheSameAsTheShops_ExceptTheNamespace()
    {
        string shopPath = Path.Combine(RepoPaths.FindShopFolder(), "Security", "LocalOnlyGuard.cs");
        string dashboardPath = Path.Combine(RepoPaths.FindDashboardFolder(), "Security", "LocalOnlyGuard.cs");
        string[] shopLines = File.ReadAllLines(shopPath);
        string[] dashboardLines = File.ReadAllLines(dashboardPath);

        Assert.Equal(shopLines.Length, dashboardLines.Length);
        int namespaceLines = 0;
        for (int i = 0; i < shopLines.Length; i++)
        {
            if (shopLines[i].StartsWith("namespace ", StringComparison.Ordinal))
            {
                namespaceLines = namespaceLines + 1;
                Assert.Equal("namespace AgentTells.Shop.Security;", shopLines[i]);
                Assert.Equal("namespace AgentTells.Dashboard.Security;", dashboardLines[i]);
            }
            else
            {
                Assert.True(shopLines[i] == dashboardLines[i], "Line " + (i + 1) + " differs: " + dashboardLines[i]);
            }
        }
        Assert.Equal(1, namespaceLines);
    }
}
