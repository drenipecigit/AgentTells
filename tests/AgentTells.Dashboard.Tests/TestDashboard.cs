using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AgentTells.Dashboard.Tests;

// Starts the real dashboard (Program.cs) in memory. TestServer opens no network socket.
//
// Every start gets a log path inside the test's own folder, even when the start should be refused.
// Reason (learned in the Shop): a mutant that removes a startup check would otherwise run the app with
// the real appsettings. The environment is Production, like a real start without a launch profile.
public class TestDashboard : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly WebApplicationFactory<Program> _factoryWithSettings;
    private readonly Dictionary<string, string> _settings;

    // Good settings: 127.0.0.1 and the given log path.
    public TestDashboard(string logPath)
    {
        _settings = new Dictionary<string, string>();
        _settings["urls"] = "http://127.0.0.1:5080";
        _settings["Dashboard:LogPath"] = logPath;
        _factory = new WebApplicationFactory<Program>();
        _factoryWithSettings = _factory.WithWebHostBuilder(UseSettings);
    }

    // Change one setting before the first client is created (for example a bad URL).
    public void Set(string key, string value)
    {
        _settings[key] = value;
    }

    private void UseSettings(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        foreach (KeyValuePair<string, string> setting in _settings)
        {
            builder.UseSetting(setting.Key, setting.Value);
        }
    }

    public IServiceProvider Services
    {
        get { return _factoryWithSettings.Services; }
    }

    // The Host header comes from the base address.
    public HttpClient CreateClient(string baseAddress)
    {
        WebApplicationFactoryClientOptions options = new WebApplicationFactoryClientOptions();
        options.BaseAddress = new Uri(baseAddress);
        options.AllowAutoRedirect = false;
        options.HandleCookies = false;
        return _factoryWithSettings.CreateClient(options);
    }

    public HttpClient CreateClient()
    {
        return CreateClient("http://127.0.0.1:5080");
    }

    public void Dispose()
    {
        _factoryWithSettings.Dispose();
        _factory.Dispose();
    }
}
