using System.Reflection;

namespace AgentTells.VisitReport.Tests;

// The visit report reads the log FILE. It must never reference the Shop or the web framework.
// These tests are green from the start, so they were forced red by hand once.
public class VisitReportDependencyTests
{
    // The exact package line. The Shop has the same line (checked below), so both use the same version.
    private const string SqlitePackageLine = "<PackageReference Include=\"Microsoft.Data.Sqlite\" Version=\"10.0.11\" />";

    private static string ReadProjectFile()
    {
        string path = Path.Combine(RepoPaths.FindVisitReportFolder(), "AgentTells.VisitReport.csproj");
        return File.ReadAllText(path);
    }

    private static string ReadShopProjectFile()
    {
        string path = Path.Combine(RepoPaths.FindRepoRoot(), "src", "AgentTells.Shop", "AgentTells.Shop.csproj");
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
    public void ProjectFile_UsesThePlainSdk()
    {
        string text = ReadProjectFile();

        Assert.Contains("Sdk=\"Microsoft.NET.Sdk\"", text);
        Assert.DoesNotContain("Microsoft.NET.Sdk.Web", text);
    }

    [Fact]
    public void ProjectFile_NeverNamesTheShop()
    {
        Assert.DoesNotContain("AgentTells.Shop", ReadProjectFile());
    }

    [Fact]
    public void ProjectFile_HasNoFrameworkReference()
    {
        Assert.DoesNotContain("FrameworkReference", ReadProjectFile());
    }

    [Fact]
    public void ProjectFile_OnlyProjectReferenceIsTheSensor()
    {
        string text = ReadProjectFile();

        Assert.Equal(1, CountOccurrences(text, "<ProjectReference"));
        Assert.Contains("<ProjectReference Include=\"..\\AgentTells.Sensor\\AgentTells.Sensor.csproj\" />", text);
    }

    [Fact]
    public void ProjectFile_OnlyPackageIsSqlite_SameVersionAsTheShop()
    {
        string text = ReadProjectFile();

        Assert.Equal(1, CountOccurrences(text, "<PackageReference"));
        Assert.Contains(SqlitePackageLine, text);
        // Reads the Shop's project file as text only. If the Shop moves to another version, this goes red,
        // so the two are bumped together.
        Assert.Contains(SqlitePackageLine, ReadShopProjectFile());
    }

    [Theory]
    [InlineData("AgentTells.Shop")]
    [InlineData("Microsoft.AspNetCore")]
    public void CompiledReport_DoesNotReference(string forbiddenStart)
    {
        AssemblyName[] references = typeof(LogFileReader).Assembly.GetReferencedAssemblies();

        foreach (AssemblyName reference in references)
        {
            string name = reference.Name ?? "";
            Assert.False(name.StartsWith(forbiddenStart, StringComparison.Ordinal),
                "The visit report references " + name);
        }
    }
}
