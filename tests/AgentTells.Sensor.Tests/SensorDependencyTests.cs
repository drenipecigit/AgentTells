using System.Reflection;

namespace AgentTells.Sensor.Tests;

// The sensor must stay a plain library: no database engine, no web framework, no Shop.
// These tests are green from the start (the sensor had nothing), so they were forced red by hand once.
public class SensorDependencyTests
{
    private static string ReadSensorProjectFile()
    {
        string path = Path.Combine(RepoPaths.FindSensorFolder(), "AgentTells.Sensor.csproj");
        return File.ReadAllText(path);
    }

    [Fact]
    public void ProjectFile_UsesThePlainSdk()
    {
        string text = ReadSensorProjectFile();

        Assert.Contains("Sdk=\"Microsoft.NET.Sdk\"", text);
        Assert.DoesNotContain("Microsoft.NET.Sdk.Web", text);
    }

    [Fact]
    public void ProjectFile_HasNoPackageReference()
    {
        Assert.DoesNotContain("PackageReference", ReadSensorProjectFile());
    }

    [Fact]
    public void ProjectFile_HasNoProjectReference()
    {
        Assert.DoesNotContain("ProjectReference", ReadSensorProjectFile());
    }

    [Fact]
    public void ProjectFile_HasNoFrameworkReference()
    {
        Assert.DoesNotContain("FrameworkReference", ReadSensorProjectFile());
    }

    [Theory]
    [InlineData("AgentTells.Shop")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Microsoft.Data.Sqlite")]
    [InlineData("SQLitePCL")]
    public void CompiledSensor_DoesNotReference(string forbiddenStart)
    {
        AssemblyName[] references = typeof(LogRow).Assembly.GetReferencedAssemblies();

        foreach (AssemblyName reference in references)
        {
            string name = reference.Name ?? "";
            Assert.False(name.StartsWith(forbiddenStart, StringComparison.Ordinal),
                "The sensor references " + name);
        }
    }

    [Fact]
    public void SensorFolder_HasSourceFiles()
    {
        // Control: if the scan below found no files, it would pass without checking anything.
        string[] files = Directory.GetFiles(RepoPaths.FindSensorFolder(), "*.cs", SearchOption.TopDirectoryOnly);

        Assert.NotEmpty(files);
    }

    // A plain text search, so it also hits comments and strings. That is on purpose:
    // telling comments from code would need a C# parser. Comments in the sensor say "the log database".
    [Theory]
    [InlineData("System.IO")]
    [InlineData("File.")]
    [InlineData("Directory.")]
    public void SensorSource_HasNoFileCode(string forbidden)
    {
        string[] files = Directory.GetFiles(RepoPaths.FindSensorFolder(), "*.cs", SearchOption.TopDirectoryOnly);

        foreach (string file in files)
        {
            string text = File.ReadAllText(file);
            Assert.False(text.Contains(forbidden, StringComparison.Ordinal),
                Path.GetFileName(file) + " contains " + forbidden);
        }
    }

    [Fact]
    public void SensorSource_NeverNamesTheDatabaseEngine()
    {
        string[] files = Directory.GetFiles(RepoPaths.FindSensorFolder(), "*.cs", SearchOption.TopDirectoryOnly);

        foreach (string file in files)
        {
            string text = File.ReadAllText(file);
            // Ignore case, so SQLite, Sqlite and sqlite all count.
            Assert.False(text.Contains("sqlite", StringComparison.OrdinalIgnoreCase),
                Path.GetFileName(file) + " mentions sqlite");
        }
    }
}
