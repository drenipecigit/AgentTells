using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AgentTells.Tests;

// Starts the real Shop in memory (TestServer opens no network socket) with its own test database.
public class ShopPagesTests : IDisposable
{
    private readonly TestDatabase _database;
    private readonly TestDatabase _logDatabase;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly WebApplicationFactory<Program> _factoryWithTestSettings;
    private readonly HttpClient _client;

    public ShopPagesTests()
    {
        _database = new TestDatabase();
        _logDatabase = new TestDatabase("requestlog-test-");
        _factory = new WebApplicationFactory<Program>();
        _factoryWithTestSettings = _factory.WithWebHostBuilder(UseTestSettings);
        // The Shop only answers to Host 127.0.0.1. The default base address would send Host "localhost".
        WebApplicationFactoryClientOptions options = new WebApplicationFactoryClientOptions();
        options.BaseAddress = new Uri("http://127.0.0.1");
        _client = _factoryWithTestSettings.CreateClient(options);
    }

    // LocalOnlyGuard refuses to start without a 127.0.0.1 URL, so the tests set one.
    private void UseTestSettings(IWebHostBuilder builder)
    {
        builder.UseSetting("urls", "http://127.0.0.1:5000");
        builder.UseSetting("Shop:DatabasePath", _database.FilePath);
        builder.UseSetting("RequestLog:DatabasePath", _logDatabase.FilePath);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factoryWithTestSettings.Dispose();
        _factory.Dispose();
        _database.Dispose();
        _logDatabase.Dispose();
    }

    [Fact]
    public async Task StartPage_ListsAllSeededProducts()
    {
        HttpResponseMessage response = await _client.GetAsync("/");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Blue Coffee Mug", html);
        Assert.Contains("Wool Socks", html);
        Assert.Contains("Desk Lamp", html);
        Assert.Contains("Paper Notebook", html);
        Assert.Contains("Steel Water Bottle", html);
        Assert.Contains("Canvas Tote Bag", html);
        Assert.Contains("Wooden Pencil Set", html);
        Assert.Contains("Green Tea Box", html);
        Assert.Contains("Rubber Plant Pot", html);
        Assert.Contains("Wall Clock", html);
        Assert.Contains("href=\"/products/1\"", html);
        Assert.Contains("129.00 SEK", html);
    }

    [Fact]
    public async Task ProductPage_ShowsTheRightProduct()
    {
        HttpResponseMessage response = await _client.GetAsync("/products/3");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Desk Lamp", html);
        Assert.Contains("349.00 SEK", html);
        Assert.Contains("A small lamp with a bendable neck.", html);
        // Product 4 must not be on product 3's page.
        Assert.DoesNotContain("Paper Notebook", html);
    }

    [Fact]
    public async Task ProductPage_Returns404_ForUnknownId()
    {
        HttpResponseMessage response = await _client.GetAsync("/products/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ProductPage_Returns404_ForZero()
    {
        HttpResponseMessage response = await _client.GetAsync("/products/0");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ProductPage_Returns404_ForNegativeId()
    {
        HttpResponseMessage response = await _client.GetAsync("/products/-1");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ProductPage_Returns404_WhenIdIsText()
    {
        HttpResponseMessage response = await _client.GetAsync("/products/abc");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ProductPage_Returns404_WhenIdIsADecimalNumber()
    {
        HttpResponseMessage response = await _client.GetAsync("/products/1.5");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ProductPage_Returns404_WhenIdIsTooLargeForAnInt()
    {
        HttpResponseMessage response = await _client.GetAsync("/products/99999999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
