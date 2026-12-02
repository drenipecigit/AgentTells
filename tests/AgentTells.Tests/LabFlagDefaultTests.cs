using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AgentTells.Tests;

// Proves the flag is OFF by default, using the real appsettings files.
// No test here sets the flag itself.
public class LabFlagDefaultTests
{
    private static IConfiguration ReadJsonFiles(params string[] fileNames)
    {
        ConfigurationBuilder builder = new ConfigurationBuilder();
        builder.SetBasePath(RepoPaths.FindShopFolder());
        foreach (string fileName in fileNames)
        {
            // optional: false -> the test fails if the file is missing.
            builder.AddJsonFile(fileName, false);
        }
        return builder.Build();
    }

    [Fact]
    public void AppSettingsJson_HasTheFlag_AndItIsOff()
    {
        IConfiguration configuration = ReadJsonFiles("appsettings.json");

        // The key must be written in the file, so anyone reading it sees the setting.
        Assert.NotNull(configuration["Shop:EnableVulnerabilities"]);
        Assert.False(LabSettings.FromConfiguration(configuration).VulnerabilitiesEnabled);
    }

    [Fact]
    public void AppSettingsDevelopmentJson_DoesNotSetTheFlag()
    {
        IConfiguration configuration = ReadJsonFiles("appsettings.Development.json");

        Assert.Null(configuration["Shop:EnableVulnerabilities"]);
    }

    [Fact]
    public void AppSettingsJson_PlusDevelopment_IsOff()
    {
        IConfiguration configuration = ReadJsonFiles("appsettings.json", "appsettings.Development.json");

        Assert.False(LabSettings.FromConfiguration(configuration).VulnerabilitiesEnabled);
    }

    // Every appsettings file in the Shop folder, also ones added later (appsettings.Staging.json, ...).
    // None of them may turn the lab holes on. Only the command line may do that.
    [Fact]
    public void NoAppSettingsFile_TurnsTheFlagOn()
    {
        string[] files = Directory.GetFiles(RepoPaths.FindShopFolder(), "appsettings*.json");

        // appsettings.json and appsettings.Development.json at least, so the search really found the files.
        Assert.True(files.Length >= 2, "Found only " + files.Length + " appsettings files");
        foreach (string file in files)
        {
            IConfiguration configuration = ReadJsonFiles(Path.GetFileName(file));

            bool flagOn = LabSettings.FromConfiguration(configuration).VulnerabilitiesEnabled;
            Assert.False(flagOn, Path.GetFileName(file) + " turns the lab holes on");
        }
    }

    // launchSettings.json can set environment variables for "dotnet run". It must not set the flag.
    [Fact]
    public void LaunchSettings_DoesNotMentionTheFlag()
    {
        string path = Path.Combine(RepoPaths.FindShopFolder(), "Properties", "launchSettings.json");
        string text = File.ReadAllText(path);

        Assert.DoesNotContain("EnableVulnerabilities", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RealApp_InDevelopment_HasTheFlagOff()
    {
        Assert.False(StartAppAndReadFlag("Development"));
    }

    [Fact]
    public void RealApp_InProduction_HasTheFlagOff()
    {
        Assert.False(StartAppAndReadFlag("Production"));
    }

    // Starts the real Program.cs with only the URL and the database path set, and reads
    // the LabSettings that the app registered.
    private static bool StartAppAndReadFlag(string environmentName)
    {
        using TestDatabase database = new TestDatabase();
        using TestDatabase logDatabase = new TestDatabase("requestlog-test-");
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        EnvironmentSettings settings = new EnvironmentSettings(environmentName, database.FilePath, logDatabase.FilePath);
        using WebApplicationFactory<Program> factoryWithSettings = factory.WithWebHostBuilder(settings.Apply);

        LabSettings labSettings = factoryWithSettings.Services.GetRequiredService<LabSettings>();
        return labSettings.VulnerabilitiesEnabled;
    }

    // Holds the values so the settings method can use them (a named method instead of a lambda).
    private class EnvironmentSettings
    {
        private readonly string _environmentName;
        private readonly string _databasePath;
        private readonly string _logDatabasePath;

        public EnvironmentSettings(string environmentName, string databasePath, string logDatabasePath)
        {
            _environmentName = environmentName;
            _databasePath = databasePath;
            _logDatabasePath = logDatabasePath;
        }

        public void Apply(IWebHostBuilder builder)
        {
            builder.UseEnvironment(_environmentName);
            builder.UseSetting("urls", "http://127.0.0.1:5000");
            builder.UseSetting("Shop:DatabasePath", _databasePath);
            builder.UseSetting("RequestLog:DatabasePath", _logDatabasePath);
        }
    }
}
