using System.Net;
using AgentTells.Shop.RequestLogging;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace AgentTells.Tests;

// Starts the real Shop in memory (TestServer opens no network socket) with its own test database
// and its own request log file.
// Gives clients that talk to it as 127.0.0.1, and helpers for logging in.
public class TestShop : IDisposable
{
    private readonly TestDatabase _database;
    private readonly TestDatabase _logDatabase;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly WebApplicationFactory<Program> _factoryWithTestSettings;
    private readonly bool _vulnerabilitiesOn;

    // The lab holes are OFF, as in the real appsettings.json.
    public TestShop() : this(false)
    {
    }

    // vulnerabilitiesOn = true turns the lab holes on. false does NOT set the flag at all,
    // so "off" comes from the real appsettings.json.
    public TestShop(bool vulnerabilitiesOn)
    {
        _vulnerabilitiesOn = vulnerabilitiesOn;
        _database = new TestDatabase();
        _logDatabase = new TestDatabase("requestlog-test-");
        Logs = new CollectingLoggerProvider();
        _factory = new WebApplicationFactory<Program>();
        _factoryWithTestSettings = _factory.WithWebHostBuilder(UseTestSettings);
    }

    // Everything the app logs (ILogger), so a test can look for an error message.
    public CollectingLoggerProvider Logs { get; }

    // The request log file, so a test can read it or break it on purpose.
    public string LogConnectionString
    {
        get { return _logDatabase.ConnectionString; }
    }

    // LocalOnlyGuard refuses to start without a 127.0.0.1 URL, so the tests set one.
    private void UseTestSettings(IWebHostBuilder builder)
    {
        builder.UseSetting("urls", "http://127.0.0.1:5000");
        builder.UseSetting("Shop:DatabasePath", _database.FilePath);
        builder.UseSetting("RequestLog:DatabasePath", _logDatabase.FilePath);
        if (_vulnerabilitiesOn)
        {
            builder.UseSetting("Shop:EnableVulnerabilities", "true");
        }
        builder.ConfigureLogging(AddLogCollector);
    }

    private void AddLogCollector(ILoggingBuilder logging)
    {
        logging.AddProvider(Logs);
    }

    public void Dispose()
    {
        _factoryWithTestSettings.Dispose();
        _factory.Dispose();
        _database.Dispose();
        _logDatabase.Dispose();
    }

    // Every row in the request log, oldest first.
    // Read the response body to the end before calling this: the row is written when the app is done.
    public List<RequestLogEntry> ReadLog()
    {
        return RequestLogReader.ReadAll(_logDatabase.ConnectionString);
    }

    // Every value in the request log as one text, to check that a secret is nowhere in it.
    public string ReadLogAsText()
    {
        return RequestLogReader.ReadAllText(_logDatabase.ConnectionString);
    }

    // Sends the request and reads the whole body, so the app has finished (and written its log row).
    public static async Task<HttpResponseMessage> SendAndFinishAsync(HttpClient client, HttpRequestMessage request)
    {
        HttpResponseMessage response = await client.SendAsync(request);
        await response.Content.ReadAsByteArrayAsync();
        return response;
    }

    public static async Task<HttpResponseMessage> GetAndFinishAsync(HttpClient client, string path)
    {
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path);
        return await SendAndFinishAsync(client, request);
    }

    // A client that keeps cookies like a browser, but does NOT follow redirects,
    // so a test can see the 302 and where it points.
    public HttpClient CreateClient()
    {
        WebApplicationFactoryClientOptions options = new WebApplicationFactoryClientOptions();
        options.BaseAddress = new Uri("http://127.0.0.1");
        options.AllowAutoRedirect = false;
        options.HandleCookies = true;
        return _factoryWithTestSettings.CreateClient(options);
    }

    // A client that does NOT keep cookies. The test sends the Cookie header by hand.
    public HttpClient CreateClientWithoutCookies()
    {
        WebApplicationFactoryClientOptions options = new WebApplicationFactoryClientOptions();
        options.BaseAddress = new Uri("http://127.0.0.1");
        options.AllowAutoRedirect = false;
        options.HandleCookies = false;
        return _factoryWithTestSettings.CreateClient(options);
    }

    // Opens a page with a form and reads the hidden antiforgery token out of the HTML.
    public static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string path)
    {
        HttpResponseMessage response = await client.GetAsync(path);
        string html = await response.Content.ReadAsStringAsync();

        string fieldName = "name=\"__RequestVerificationToken\"";
        int fieldStart = html.IndexOf(fieldName);
        if (fieldStart < 0)
        {
            throw new InvalidOperationException("No antiforgery token on " + path);
        }

        string valueMarker = "value=\"";
        int valueStart = html.IndexOf(valueMarker, fieldStart);
        if (valueStart < 0)
        {
            throw new InvalidOperationException("The antiforgery field on " + path + " has no value.");
        }
        valueStart = valueStart + valueMarker.Length;

        int valueEnd = html.IndexOf("\"", valueStart);
        return html.Substring(valueStart, valueEnd - valueStart);
    }

    // Logs in like the browser does: open /login, take the token, post the form.
    public static async Task<HttpResponseMessage> LoginAsAsync(HttpClient client, int customerId)
    {
        string token = await GetAntiforgeryTokenAsync(client, "/login");

        Dictionary<string, string> form = new Dictionary<string, string>();
        form["customerId"] = customerId.ToString();
        form["__RequestVerificationToken"] = token;

        return await client.PostAsync("/login", new FormUrlEncodedContent(form));
    }

    // Returns the path part of the Location header, for example "/login" for
    // "http://127.0.0.1/login?ReturnUrl=%2Forders".
    public static string GetRedirectPath(HttpResponseMessage response)
    {
        Uri? location = response.Headers.Location;
        if (location == null)
        {
            throw new InvalidOperationException("The response has no Location header.");
        }

        if (location.IsAbsoluteUri)
        {
            return location.AbsolutePath;
        }

        string text = location.OriginalString;
        int questionMark = text.IndexOf('?');
        if (questionMark >= 0)
        {
            return text.Substring(0, questionMark);
        }

        return text;
    }

    // Finds the value of one cookie in the Set-Cookie headers. Returns null when it is not there.
    public static string? GetSetCookieValue(HttpResponseMessage response, string cookieName)
    {
        IEnumerable<string>? setCookieHeaders;
        bool found = response.Headers.TryGetValues("Set-Cookie", out setCookieHeaders);
        if (!found || setCookieHeaders == null)
        {
            return null;
        }

        string prefix = cookieName + "=";
        foreach (string header in setCookieHeaders)
        {
            if (header.StartsWith(prefix))
            {
                int valueEnd = header.IndexOf(';');
                if (valueEnd < 0)
                {
                    valueEnd = header.Length;
                }
                return header.Substring(prefix.Length, valueEnd - prefix.Length);
            }
        }

        return null;
    }

    // Returns the whole Set-Cookie header for one cookie (with its flags), or null.
    public static string? GetSetCookieHeader(HttpResponseMessage response, string cookieName)
    {
        IEnumerable<string>? setCookieHeaders;
        bool found = response.Headers.TryGetValues("Set-Cookie", out setCookieHeaders);
        if (!found || setCookieHeaders == null)
        {
            return null;
        }

        foreach (string header in setCookieHeaders)
        {
            if (header.StartsWith(cookieName + "="))
            {
                return header;
            }
        }

        return null;
    }

    public static async Task<HttpStatusCode> GetStatusAsync(HttpClient client, string path)
    {
        HttpResponseMessage response = await client.GetAsync(path);
        return response.StatusCode;
    }
}
