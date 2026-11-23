using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AgentTells.Tests;

// Starts the real Shop (Program.cs) in memory. TestServer opens no network socket.
//
// Every test here sets BOTH database paths to test files in the bin folder, even though the guard
// should stop the start before any database is made. Reason: Stryker's mutant that removes the guard
// would otherwise start the whole app with the real appsettings and create shop.db and requestlog.db
// in src/AgentTells.Shop. That happened once; this keeps such a mutant inside the bin folder.
public class ShopStartupTests
{
    [Fact]
    public void Shop_RefusesToStart_WhenUrlIsAllInterfaces()
    {
        using TestDatabase database = new TestDatabase();
        using TestDatabase logDatabase = new TestDatabase("requestlog-test-");
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factoryWithBadUrl = factory.WithWebHostBuilder(
            new AllInterfacesSettings(database.FilePath, logDatabase.FilePath, false).Apply);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => factoryWithBadUrl.CreateClient());

        // Make sure it was our guard that stopped the start, not some other error.
        Assert.Contains("Refusing to start", error.Message);
        Assert.Contains("http://0.0.0.0:5000", error.Message);
    }

    [Fact]
    public void Shop_RefusesToStart_WhenUrlIsAllInterfaces_EvenWithVulnerableModeOn()
    {
        using TestDatabase database = new TestDatabase();
        using TestDatabase logDatabase = new TestDatabase("requestlog-test-");
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factoryWithBadUrl = factory.WithWebHostBuilder(
            new AllInterfacesSettings(database.FilePath, logDatabase.FilePath, true).Apply);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => factoryWithBadUrl.CreateClient());

        // The guard runs first. Turning the lab holes on never makes a non-local start possible.
        Assert.Contains("Refusing to start", error.Message);
    }

    [Fact]
    public void Shop_DoesNotCreateDatabase_WhenGuardRefusesToStart()
    {
        using TestDatabase database = new TestDatabase();
        using TestDatabase logDatabase = new TestDatabase("requestlog-test-");
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factoryWithBadUrl = factory.WithWebHostBuilder(
            new AllInterfacesSettings(database.FilePath, logDatabase.FilePath, false).Apply);

        Assert.Throws<InvalidOperationException>(() => factoryWithBadUrl.CreateClient());

        // The guard runs first, so a refused start must not leave a database file behind.
        Assert.False(File.Exists(database.FilePath));
    }

    [Fact]
    public void Shop_DoesNotCreateRequestLog_WhenGuardRefusesToStart()
    {
        using TestDatabase database = new TestDatabase();
        using TestDatabase logDatabase = new TestDatabase("requestlog-test-");
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factoryWithBadUrl = factory.WithWebHostBuilder(
            new AllInterfacesSettings(database.FilePath, logDatabase.FilePath, false).Apply);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => factoryWithBadUrl.CreateClient());

        // The guard runs first, so a refused start must not leave a request log file behind either.
        Assert.Contains("Refusing to start", error.Message);
        Assert.False(File.Exists(logDatabase.FilePath));
    }

    // Holds the values so the settings method can use them (a named method instead of a lambda).
    private class AllInterfacesSettings
    {
        private readonly string _databasePath;
        private readonly string _logDatabasePath;
        private readonly bool _turnVulnerableModeOn;

        public AllInterfacesSettings(string databasePath, string logDatabasePath, bool turnVulnerableModeOn)
        {
            _databasePath = databasePath;
            _logDatabasePath = logDatabasePath;
            _turnVulnerableModeOn = turnVulnerableModeOn;
        }

        public void Apply(IWebHostBuilder builder)
        {
            builder.UseSetting("urls", "http://0.0.0.0:5000");
            builder.UseSetting("Shop:DatabasePath", _databasePath);
            builder.UseSetting("RequestLog:DatabasePath", _logDatabasePath);
            if (_turnVulnerableModeOn)
            {
                builder.UseSetting("Shop:EnableVulnerabilities", "true");
            }
        }
    }
}
