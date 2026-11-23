using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AgentTells.Tests;

// The Shop must only answer when the Host header is 127.0.0.1 (with or without a port).
// This stops DNS rebinding: a hostile site that points its own domain at 127.0.0.1 sends its own
// domain as Host, and gets 400.
public class HostFilteringTests : IDisposable
{
    private readonly TestDatabase _database;
    private readonly TestDatabase _logDatabase;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly WebApplicationFactory<Program> _factoryWithTestSettings;

    public HostFilteringTests()
    {
        _database = new TestDatabase();
        _logDatabase = new TestDatabase("requestlog-test-");
        _factory = new WebApplicationFactory<Program>();
        _factoryWithTestSettings = _factory.WithWebHostBuilder(UseTestSettings);
    }

    private void UseTestSettings(IWebHostBuilder builder)
    {
        builder.UseSetting("urls", "http://127.0.0.1:5000");
        builder.UseSetting("Shop:DatabasePath", _database.FilePath);
        builder.UseSetting("RequestLog:DatabasePath", _logDatabase.FilePath);
    }

    public void Dispose()
    {
        _factoryWithTestSettings.Dispose();
        _factory.Dispose();
        _database.Dispose();
        _logDatabase.Dispose();
    }

    // The test client builds the Host header from the base address, so this decides the Host.
    private HttpClient CreateClientFor(string baseAddress)
    {
        WebApplicationFactoryClientOptions options = new WebApplicationFactoryClientOptions();
        options.BaseAddress = new Uri(baseAddress);
        return _factoryWithTestSettings.CreateClient(options);
    }

    [Fact]
    public async Task Host127001_Gets200()
    {
        using HttpClient client = CreateClientFor("http://127.0.0.1");

        HttpResponseMessage response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Host127001WithPort_Gets200()
    {
        using HttpClient client = CreateClientFor("http://127.0.0.1:5000");

        HttpResponseMessage response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HostLocalhost_IsRejected()
    {
        using HttpClient client = CreateClientFor("http://localhost");

        HttpResponseMessage response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task HostEvilExample_IsRejected()
    {
        using HttpClient client = CreateClientFor("http://evil.example");

        HttpResponseMessage response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task HostThatStartsWith127001_IsRejected()
    {
        using HttpClient client = CreateClientFor("http://127.0.0.1.evil.example");

        HttpResponseMessage response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task HostHeaderSetByHand_IsRejected()
    {
        using HttpClient client = CreateClientFor("http://127.0.0.1");
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = "evil.example";

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StaticFile_WithEvilHost_IsRejected()
    {
        using HttpClient client = CreateClientFor("http://evil.example");

        HttpResponseMessage response = await client.GetAsync("/css/site.css");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
