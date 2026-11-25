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

    // Every .cs and .cshtml file of the dashboard itself (not the build folders obj and bin).
    private static List<string> DashboardCodeFiles()
    {
        string root = RepoPaths.FindDashboardFolder();
        List<string> files = new List<string>();
        foreach (string path in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(root, path);
            if (relative.StartsWith("obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                continue;
            }
            if (relative.StartsWith("bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                continue;
            }
            if (path.EndsWith(".cs", StringComparison.Ordinal) || path.EndsWith(".cshtml", StringComparison.Ordinal))
            {
                files.Add(path);
            }
        }
        return files;
    }

    // Like CountOccurrences, but "threshold" must be a whole word: "List<int> thresholds" is not a compare.
    // (Found in commit 2.4: the plain text search counted that line as "> threshold".)
    private static int CountCompares(string text, string part)
    {
        int count = 0;
        int start = text.IndexOf(part, StringComparison.Ordinal);
        while (start >= 0)
        {
            int end = start + part.Length;
            bool letterBefore = start > 0 && char.IsLetterOrDigit(text[start - 1]);
            bool letterAfter = end < text.Length && char.IsLetterOrDigit(text[end]);
            bool wordBefore = part.StartsWith("threshold", StringComparison.Ordinal) && letterBefore;
            bool wordAfter = part.EndsWith("threshold", StringComparison.Ordinal) && letterAfter;
            if (!wordBefore && !wordAfter)
            {
                count = count + 1;
            }
            start = text.IndexOf(part, end, StringComparison.Ordinal);
        }
        return count;
    }

    // One compare against the threshold for the whole page: DashboardLook.IsSuspicious. Mutant 148 in
    // report 17 showed the same compare written in two places, so one of them was not tested.
    // This scan reads text only: it catches the usual copy, not every way to write a compare.
    [Fact]
    public void ThresholdCompare_IsWrittenOnlyOnce_InIsSuspicious()
    {
        int atOrAbove = 0;
        string foundIn = "";
        foreach (string path in DashboardCodeFiles())
        {
            string text = File.ReadAllText(path).ToLowerInvariant();
            int here = CountCompares(text, ">= threshold");
            if (here > 0)
            {
                foundIn = foundIn + Path.GetFileName(path) + " ";
            }
            atOrAbove = atOrAbove + here;

            Assert.True(CountCompares(text, "> threshold") == 0, "\"> threshold\" in " + path);
            Assert.True(CountCompares(text, "<= threshold") == 0, "\"<= threshold\" in " + path);
            Assert.True(CountCompares(text, "< threshold") == 0, "\"< threshold\" in " + path);
            Assert.True(CountCompares(text, "threshold >") == 0, "\"threshold >\" in " + path);
            Assert.True(CountCompares(text, "threshold <") == 0, "\"threshold <\" in " + path);
        }

        Assert.True(atOrAbove == 1, "\">= threshold\" " + atOrAbove + " times, in: " + foundIn);
        Assert.Equal("DashboardLook.cs ", foundIn);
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
