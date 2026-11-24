using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;

namespace AgentTells.Dashboard.Tests;

// The dashboard must refuse to start unless it only listens on 127.0.0.1, and it must be told which log
// file to show. A refused start must never create the log file.
public class DashboardStartupTests : IDisposable
{
    private readonly TestFolder _folder = new TestFolder();

    public void Dispose()
    {
        _folder.Dispose();
    }

    private InvalidOperationException StartAndExpectRefusal(string key, string value)
    {
        using TestDashboard dashboard = new TestDashboard(_folder.PathOf("requestlog.db"));
        dashboard.Set(key, value);

        return Assert.Throws<InvalidOperationException>(() => dashboard.CreateClient());
    }

    [Theory]
    [InlineData("http://0.0.0.0:5080")]
    [InlineData("http://localhost:5080")]
    [InlineData("http://[::]:5080")]
    [InlineData("http://*:5080")]
    [InlineData("http://127.0.0.1:5080;http://0.0.0.0:5081")]
    public void RefusesToStart_WhenAnyUrlIsNotLoopback(string urls)
    {
        InvalidOperationException error = StartAndExpectRefusal("urls", urls);

        // Our guard stopped it, not some other error.
        Assert.Contains("Refusing to start", error.Message);
    }

    [Fact]
    public void RefusesToStart_WhenNoUrlIsSet()
    {
        InvalidOperationException error = StartAndExpectRefusal("urls", "");

        Assert.Contains("Refusing to start", error.Message);
    }

    [Theory]
    [InlineData("http_ports")]
    [InlineData("https_ports")]
    public void RefusesToStart_WhenPortsListenOnAllInterfaces(string key)
    {
        InvalidOperationException error = StartAndExpectRefusal(key, "5080");

        Assert.Contains("Refusing to start", error.Message);
        Assert.Contains(key, error.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void RefusesToStart_WhenLogPathIsMissing(string logPath)
    {
        InvalidOperationException error = StartAndExpectRefusal("Dashboard:LogPath", logPath);

        Assert.Contains("Refusing to start", error.Message);
        Assert.Contains("Dashboard:LogPath", error.Message);
    }

    [Fact]
    public void RefusedStart_CreatesNoFile()
    {
        StartAndExpectRefusal("urls", "http://0.0.0.0:5080");

        Assert.Empty(_folder.FileNames());
    }

    [Fact]
    public void GoodSettings_Start()
    {
        using TestDashboard dashboard = new TestDashboard(_folder.PathOf("requestlog.db"));

        using HttpClient client = dashboard.CreateClient();

        Assert.NotNull(client);
    }

    [Fact]
    public void UsesInMemoryDataProtectionKeys()
    {
        // Razor Pages adds antiforgery, which uses Data Protection. In memory = no key folder in the user
        // profile, outside the project (the same as the Shop).
        using TestDashboard dashboard = new TestDashboard(_folder.PathOf("requestlog.db"));

        IDataProtectionProvider provider = dashboard.Services.GetRequiredService<IDataProtectionProvider>();

        Assert.IsType<EphemeralDataProtectionProvider>(provider);
    }
}
