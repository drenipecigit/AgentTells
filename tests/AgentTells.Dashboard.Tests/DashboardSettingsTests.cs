using Microsoft.Extensions.Configuration;

namespace AgentTells.Dashboard.Tests;

// Dashboard:LogPath: required, and a relative path is placed in the content root (the same rule as the Shop).
public class DashboardSettingsTests
{
    private static IConfiguration MakeConfiguration(string? logPath)
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["Dashboard:LogPath"] = logPath;
        ConfigurationBuilder builder = new ConfigurationBuilder();
        builder.AddInMemoryCollection(settings);
        return builder.Build();
    }

    private static string ContentRoot()
    {
        return Path.Combine(AppContext.BaseDirectory, "content-root");
    }

    [Fact]
    public void AbsolutePath_IsUsedAsItIs()
    {
        string absolute = Path.Combine(AppContext.BaseDirectory, "logs", "requestlog.db");

        DashboardSettings settings = DashboardSettings.FromConfiguration(MakeConfiguration(absolute), ContentRoot());

        Assert.Equal(absolute, settings.LogPath);
    }

    [Fact]
    public void RelativePath_IsPlacedInTheContentRoot()
    {
        string relative = Path.Combine("logs", "requestlog.db");

        DashboardSettings settings = DashboardSettings.FromConfiguration(MakeConfiguration(relative), ContentRoot());

        Assert.Equal(Path.Combine(ContentRoot(), "logs", "requestlog.db"), settings.LogPath);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingPath_Throws_WithAClearMessage(string? logPath)
    {
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => DashboardSettings.FromConfiguration(MakeConfiguration(logPath), ContentRoot()));

        Assert.Equal(
            "Refusing to start: Dashboard:LogPath is missing. Start with --Dashboard:LogPath=<path to requestlog.db>.",
            error.Message);
    }
}
