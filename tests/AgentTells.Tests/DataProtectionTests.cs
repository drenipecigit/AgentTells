using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AgentTells.Tests;

// The login cookie and antiforgery tokens are encrypted with Data Protection keys.
// The Shop keeps those keys in memory only, so nothing is written outside the project folder.
//
// NOT PROVEN RED: to see this test fail, the ephemeral line in Program.cs must be removed. Then
// Data Protection falls back to its default key folder in the user profile (outside the project)
// and loads or creates a key there at startup. So we never run it red on purpose.
public class DataProtectionTests
{
    [Fact]
    public void Shop_UsesInMemoryDataProtectionKeys()
    {
        using TestDatabase database = new TestDatabase();
        using TestDatabase logDatabase = new TestDatabase("requestlog-test-");
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        DatabaseSettings settings = new DatabaseSettings(database.FilePath, logDatabase.FilePath);
        using WebApplicationFactory<Program> factoryWithSettings = factory.WithWebHostBuilder(settings.Apply);

        IDataProtectionProvider provider = factoryWithSettings.Services.GetRequiredService<IDataProtectionProvider>();

        Assert.IsType<EphemeralDataProtectionProvider>(provider);
    }

    // Holds the database path so the settings method can use it (a named method instead of a lambda).
    private class DatabaseSettings
    {
        private readonly string _databasePath;
        private readonly string _logDatabasePath;

        public DatabaseSettings(string databasePath, string logDatabasePath)
        {
            _databasePath = databasePath;
            _logDatabasePath = logDatabasePath;
        }

        public void Apply(IWebHostBuilder builder)
        {
            builder.UseSetting("urls", "http://127.0.0.1:5000");
            builder.UseSetting("Shop:DatabasePath", _databasePath);
            builder.UseSetting("RequestLog:DatabasePath", _logDatabasePath);
        }
    }
}
