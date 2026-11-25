using System.Net;

namespace AgentTells.Dashboard.Tests;

// What the dashboard answers before any page runs: only GET and HEAD, only Host 127.0.0.1,
// and safety headers on every answer.
public class DashboardRequestTests : IDisposable
{
    private const string ExpectedPolicy =
        "default-src 'none'; style-src 'self'; script-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

    private readonly TestFolder _folder = new TestFolder();
    private readonly TestDashboard _dashboard;

    public DashboardRequestTests()
    {
        _dashboard = new TestDashboard(_folder.PathOf("requestlog.db"));
    }

    public void Dispose()
    {
        _dashboard.Dispose();
        _folder.Dispose();
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path)
    {
        using HttpClient client = _dashboard.CreateClient();
        HttpRequestMessage request = new HttpRequestMessage(method, path);
        return await client.SendAsync(request);
    }

    // ---- Methods ----

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("PATCH")]
    [InlineData("OPTIONS")]
    public async Task EveryMethodButGetAndHead_Is405(string method)
    {
        HttpResponseMessage response = await Send(new HttpMethod(method), "/");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        // A 405 must say which methods are allowed. (HttpClient puts "Allow" among the content headers.)
        Assert.Equal("GET, HEAD", string.Join(", ", response.Content.Headers.Allow));
    }

    [Fact]
    public async Task Post_IsRefused_EvenWithABody()
    {
        using HttpClient client = _dashboard.CreateClient();
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Content = new StringContent("a=1");

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task GetAndHead_AreNotRefused(string method)
    {
        HttpResponseMessage response = await Send(new HttpMethod(method), "/");

        Assert.NotEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---- Host (stops DNS rebinding, the same as the Shop) ----

    [Theory]
    [InlineData("http://127.0.0.1:5080")]
    [InlineData("http://127.0.0.1")]
    public async Task Host127001_IsAccepted(string baseAddress)
    {
        using HttpClient client = _dashboard.CreateClient(baseAddress);

        HttpResponseMessage response = await client.GetAsync("/");

        Assert.NotEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("http://evil.example")]
    [InlineData("http://localhost:5080")]
    [InlineData("http://127.0.0.2:5080")]
    public async Task OtherHost_Is400(string baseAddress)
    {
        using HttpClient client = _dashboard.CreateClient(baseAddress);

        HttpResponseMessage response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // The stylesheet is behind the same host filter as the page (it runs before any middleware of ours).
    [Theory]
    [InlineData("http://evil.example")]
    [InlineData("http://localhost:5080")]
    public async Task OtherHost_OnTheStylesheet_Is400(string baseAddress)
    {
        using HttpClient client = _dashboard.CreateClient(baseAddress);

        HttpResponseMessage response = await client.GetAsync("/css/dashboard.css");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---- Safety headers on every answer ----

    [Theory]
    [InlineData("GET", "/")]
    [InlineData("GET", "/no-such-page")]
    [InlineData("POST", "/")]
    [InlineData("GET", "/css/dashboard.css")]
    [InlineData("HEAD", "/css/dashboard.css")]
    public async Task EveryAnswer_HasTheSafetyHeaders(string method, string path)
    {
        HttpResponseMessage response = await Send(new HttpMethod(method), path);

        Assert.Equal(ExpectedPolicy, string.Join(",", response.Headers.GetValues("Content-Security-Policy")));
        Assert.Equal("nosniff", string.Join(",", response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("no-referrer", string.Join(",", response.Headers.GetValues("Referrer-Policy")));
    }

    [Fact]
    public async Task Answer_SetsNoCookie()
    {
        HttpResponseMessage response = await Send(HttpMethod.Get, "/");

        Assert.False(response.Headers.Contains("Set-Cookie"));
    }
}
