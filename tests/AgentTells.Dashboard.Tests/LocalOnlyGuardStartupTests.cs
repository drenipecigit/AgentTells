using AgentTells.Dashboard.Security;
using Microsoft.Extensions.Configuration;

namespace AgentTells.Dashboard.Tests;

public class LocalOnlyGuardStartupTests
{
    // Builds an in-memory configuration, the same kind ASP.NET Core reads at startup.
    private static IConfiguration MakeConfiguration(Dictionary<string, string?> settings)
    {
        ConfigurationBuilder builder = new ConfigurationBuilder();
        builder.AddInMemoryCollection(settings);
        return builder.Build();
    }

    [Fact]
    public void GetConfiguredUrls_ReadsEveryUrlFromTheUrlsSetting()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["urls"] = "http://127.0.0.1:5000; http://0.0.0.0:5001";
        IConfiguration configuration = MakeConfiguration(settings);

        List<string> urls = LocalOnlyGuard.GetConfiguredUrls(configuration);

        Assert.Equal(2, urls.Count);
        Assert.Equal("http://127.0.0.1:5000", urls[0]);
        Assert.Equal("http://0.0.0.0:5001", urls[1]);
    }

    [Fact]
    public void GetConfiguredUrls_IgnoresEmptyPartsFromATrailingSemicolon()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["urls"] = "http://127.0.0.1:5000;";
        IConfiguration configuration = MakeConfiguration(settings);

        List<string> urls = LocalOnlyGuard.GetConfiguredUrls(configuration);

        Assert.Single(urls);
        Assert.Equal("http://127.0.0.1:5000", urls[0]);
    }

    [Fact]
    public void GetConfiguredUrls_ReadsKestrelEndpointUrls()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["Kestrel:Endpoints:Main:Url"] = "http://0.0.0.0:5000";
        IConfiguration configuration = MakeConfiguration(settings);

        List<string> urls = LocalOnlyGuard.GetConfiguredUrls(configuration);

        Assert.Single(urls);
        Assert.Equal("http://0.0.0.0:5000", urls[0]);
    }

    [Fact]
    public void ThrowIfNotLoopback_Throws_WhenUrlsSettingIsAllInterfaces()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["urls"] = "http://0.0.0.0:5000";
        IConfiguration configuration = MakeConfiguration(settings);

        Assert.Throws<InvalidOperationException>(() => LocalOnlyGuard.ThrowIfNotLoopback(configuration));
    }

    [Fact]
    public void ThrowIfNotLoopback_DoesNotThrow_WhenUrlsSettingIsLoopback()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["urls"] = "http://127.0.0.1:5000";
        IConfiguration configuration = MakeConfiguration(settings);

        LocalOnlyGuard.ThrowIfNotLoopback(configuration);
    }

    [Fact]
    public void ThrowIfNotLoopback_Throws_WhenKestrelEndpointIsAllInterfaces()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["urls"] = "http://127.0.0.1:5000";
        settings["Kestrel:Endpoints:Main:Url"] = "http://0.0.0.0:5001";
        IConfiguration configuration = MakeConfiguration(settings);

        Assert.Throws<InvalidOperationException>(() => LocalOnlyGuard.ThrowIfNotLoopback(configuration));
    }

    [Fact]
    public void ThrowIfNotLoopback_Throws_WhenHttpPortsIsSet()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["urls"] = "http://127.0.0.1:5000";
        settings["http_ports"] = "8080";
        IConfiguration configuration = MakeConfiguration(settings);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => LocalOnlyGuard.ThrowIfNotLoopback(configuration));

        Assert.Contains("http_ports is set", error.Message);
    }

    [Fact]
    public void ThrowIfNotLoopback_Throws_WhenHttpsPortsIsSet()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["urls"] = "http://127.0.0.1:5000";
        settings["https_ports"] = "8443";
        IConfiguration configuration = MakeConfiguration(settings);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => LocalOnlyGuard.ThrowIfNotLoopback(configuration));

        Assert.Contains("https_ports is set", error.Message);
    }

    [Fact]
    public void ThrowIfNotLoopback_MessageListsEveryConfiguredUrl()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        settings["urls"] = "http://127.0.0.1:5000;http://0.0.0.0:5001";
        IConfiguration configuration = MakeConfiguration(settings);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => LocalOnlyGuard.ThrowIfNotLoopback(configuration));

        string expectedMessage =
            "Refusing to start: every URL must use 127.0.0.1. Configured URLs: [http://127.0.0.1:5000, http://0.0.0.0:5001]";
        Assert.Equal(expectedMessage, error.Message);
    }

    [Fact]
    public void ThrowIfNotLoopback_Throws_WhenNoUrlIsConfigured()
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        IConfiguration configuration = MakeConfiguration(settings);

        Assert.Throws<InvalidOperationException>(() => LocalOnlyGuard.ThrowIfNotLoopback(configuration));
    }
}
