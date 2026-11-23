using System.IO.Compression;
using System.Net;
using AgentTells.Shop.RequestLogging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AgentTells.Tests;

// Starts the real Shop in memory in the Production environment.
// WebApplicationFactory uses Development by default, and Development hides the empty-file bug.
public class StaticFilesTests : IDisposable
{
    private readonly TestDatabase _database;
    private readonly TestDatabase _logDatabase;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly WebApplicationFactory<Program> _factoryInProduction;
    private readonly HttpClient _client;

    public StaticFilesTests()
    {
        _database = new TestDatabase();
        _logDatabase = new TestDatabase("requestlog-test-");
        _factory = new WebApplicationFactory<Program>();
        _factoryInProduction = _factory.WithWebHostBuilder(UseProductionSettings);
        // The Shop only answers to Host 127.0.0.1. The default base address would send Host "localhost".
        WebApplicationFactoryClientOptions options = new WebApplicationFactoryClientOptions();
        options.BaseAddress = new Uri("http://127.0.0.1");
        _client = _factoryInProduction.CreateClient(options);
    }

    private void UseProductionSettings(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("urls", "http://127.0.0.1:5000");
        builder.UseSetting("Shop:DatabasePath", _database.FilePath);
        builder.UseSetting("RequestLog:DatabasePath", _logDatabase.FilePath);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factoryInProduction.Dispose();
        _factory.Dispose();
        _database.Dispose();
        _logDatabase.Dispose();
    }

    // Sends a GET. If acceptEncoding is not empty, it is sent as the Accept-Encoding header, like a browser does.
    private async Task<HttpResponseMessage> GetAsync(string path, string acceptEncoding)
    {
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path);
        if (acceptEncoding.Length > 0)
        {
            request.Headers.TryAddWithoutValidation("Accept-Encoding", acceptEncoding);
        }

        return await _client.SendAsync(request);
    }

    // Reads the body as text. The test client does not unzip by itself, so we do it here.
    private static async Task<string> ReadBodyAsync(HttpResponseMessage response)
    {
        string encoding = string.Join(",", response.Content.Headers.ContentEncoding);
        Stream body = await response.Content.ReadAsStreamAsync();

        if (encoding == "")
        {
            StreamReader plainReader = new StreamReader(body);
            return await plainReader.ReadToEndAsync();
        }

        if (encoding == "gzip")
        {
            GZipStream gzip = new GZipStream(body, CompressionMode.Decompress);
            StreamReader gzipReader = new StreamReader(gzip);
            return await gzipReader.ReadToEndAsync();
        }

        if (encoding == "br")
        {
            BrotliStream brotli = new BrotliStream(body, CompressionMode.Decompress);
            StreamReader brotliReader = new StreamReader(brotli);
            return await brotliReader.ReadToEndAsync();
        }

        throw new InvalidOperationException("Unexpected Content-Encoding: " + encoding);
    }

    [Fact]
    public async Task SiteCss_IsNotEmpty_InProduction_WhenGzipAndBrAreAccepted()
    {
        HttpResponseMessage response = await GetAsync("/css/site.css", "gzip, br");
        string css = await ReadBodyAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("font-size: 14px", css);
    }

    [Fact]
    public async Task SiteCss_IsNotEmpty_InProduction_WithoutAcceptEncoding()
    {
        HttpResponseMessage response = await GetAsync("/css/site.css", "");
        string css = await ReadBodyAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("font-size: 14px", css);
    }

    [Fact]
    public async Task SiteJs_IsNotEmpty_InProduction_WhenGzipAndBrAreAccepted()
    {
        HttpResponseMessage response = await GetAsync("/js/site.js", "gzip, br");
        string javaScript = await ReadBodyAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Write your JavaScript code", javaScript);
    }

    // Static files must reach the request log in Production too, because they are served differently there.
    // A later sensor rule ("never fetches CSS") depends on this.
    [Fact]
    public async Task SiteCss_IsInTheRequestLog_InProduction()
    {
        HttpResponseMessage response = await GetAsync("/css/site.css", "gzip, br");
        // Reading the whole body waits until the app is done with the request, including the log write.
        await response.Content.ReadAsByteArrayAsync();

        List<RequestLogEntry> rows = RequestLogReader.ReadAll(_logDatabase.ConnectionString);
        Assert.Single(rows);
        Assert.Equal("GET", rows[0].Method);
        Assert.Equal("/css/site.css", rows[0].Path);
        Assert.Equal(200, rows[0].StatusCode);
    }

    [Fact]
    public async Task ScopedCss_IsNotEmpty_InProduction()
    {
        HttpResponseMessage response = await GetAsync("/AgentTells.Shop.styles.css", "gzip, br");
        string css = await ReadBodyAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // The scoped CSS bundle always starts with a comment naming the source file.
        Assert.Contains("_Layout.cshtml", css);
    }
}
