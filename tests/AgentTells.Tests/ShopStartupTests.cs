using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AgentTells.Tests;

// Starts the real Shop (Program.cs) in memory. TestServer opens no network socket.
public class ShopStartupTests
{
    [Fact]
    public void Shop_RefusesToStart_WhenUrlIsAllInterfaces()
    {
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factoryWithBadUrl = factory.WithWebHostBuilder(UseAllInterfacesUrl);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => factoryWithBadUrl.CreateClient());

        // Make sure it was our guard that stopped the start, not some other error.
        Assert.Contains("Refusing to start", error.Message);
        Assert.Contains("http://0.0.0.0:5000", error.Message);
    }

    private static void UseAllInterfacesUrl(IWebHostBuilder builder)
    {
        builder.UseSetting("urls", "http://0.0.0.0:5000");
    }

    [Fact]
    public void Shop_RefusesToStart_WhenUrlIsAllInterfaces_EvenWithVulnerableModeOn()
    {
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factoryWithBadUrl = factory.WithWebHostBuilder(UseAllInterfacesUrlWithVulnerableMode);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => factoryWithBadUrl.CreateClient());

        // The guard runs first. Turning the lab holes on never makes a non-local start possible.
        Assert.Contains("Refusing to start", error.Message);
    }

    private static void UseAllInterfacesUrlWithVulnerableMode(IWebHostBuilder builder)
    {
        builder.UseSetting("urls", "http://0.0.0.0:5000");
        builder.UseSetting("Shop:EnableVulnerabilities", "true");
    }

    [Fact]
    public void Shop_DoesNotCreateDatabase_WhenGuardRefusesToStart()
    {
        using TestDatabase database = new TestDatabase();
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factoryWithBadUrl = factory.WithWebHostBuilder(
            new DatabaseOnAllInterfacesSettings(database.FilePath).Apply);

        Assert.Throws<InvalidOperationException>(() => factoryWithBadUrl.CreateClient());

        // The guard runs first, so a refused start must not leave a database file behind.
        Assert.False(File.Exists(database.FilePath));
    }

    // Holds the database path so the settings method can use it (a named method instead of a lambda).
    private class DatabaseOnAllInterfacesSettings
    {
        private readonly string _databasePath;

        public DatabaseOnAllInterfacesSettings(string databasePath)
        {
            _databasePath = databasePath;
        }

        public void Apply(IWebHostBuilder builder)
        {
            builder.UseSetting("urls", "http://0.0.0.0:5000");
            builder.UseSetting("Shop:DatabasePath", _databasePath);
        }
    }
}
