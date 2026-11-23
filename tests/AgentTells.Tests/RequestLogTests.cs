using System.Globalization;
using System.Net;
using AgentTells.Shop.RequestLogging;
using Microsoft.Data.Sqlite;

namespace AgentTells.Tests;

// Every HTTP request that reaches the app must end up as one row in the request log.
// Every test reads the response body to the end before reading the log (see TestShop.SendAndFinishAsync).
public class RequestLogTests : IDisposable
{
    private readonly TestShop _shop;

    public RequestLogTests()
    {
        _shop = new TestShop();
    }

    public void Dispose()
    {
        _shop.Dispose();
    }

    private static HttpRequestMessage MakeGet(string path, string headerName, string headerValue)
    {
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation(headerName, headerValue);
        return request;
    }

    // Picks the log column that belongs to a request header. Plain ifs, so the test reads easily.
    private static string? GetLoggedHeader(RequestLogEntry entry, string headerName)
    {
        if (headerName == "User-Agent")
        {
            return entry.UserAgent;
        }
        if (headerName == "Referer")
        {
            return entry.Referer;
        }
        if (headerName == "Accept-Language")
        {
            return entry.AcceptLanguage;
        }
        if (headerName == "Accept")
        {
            return entry.Accept;
        }
        if (headerName == "Sec-Fetch-Mode")
        {
            return entry.SecFetchMode;
        }
        if (headerName == "Sec-Fetch-Dest")
        {
            return entry.SecFetchDest;
        }
        throw new ArgumentException("Unknown header in the test: " + headerName);
    }

    // The antiforgery cookie has a generated name that starts like this.
    private static string FindAntiforgeryCookieValue(HttpResponseMessage response)
    {
        IEnumerable<string>? setCookieHeaders;
        bool found = response.Headers.TryGetValues("Set-Cookie", out setCookieHeaders);
        if (found && setCookieHeaders != null)
        {
            foreach (string header in setCookieHeaders)
            {
                if (header.StartsWith(".AspNetCore.Antiforgery."))
                {
                    int valueStart = header.IndexOf('=') + 1;
                    int valueEnd = header.IndexOf(';');
                    return header.Substring(valueStart, valueEnd - valueStart);
                }
            }
        }
        throw new InvalidOperationException("No antiforgery cookie in the response.");
    }

    private static async Task<HttpResponseMessage> PostLoginAsync(HttpClient client, string customerId, string? token)
    {
        Dictionary<string, string> form = new Dictionary<string, string>();
        form["customerId"] = customerId;
        if (token != null)
        {
            form["__RequestVerificationToken"] = token;
        }
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/login");
        request.Content = new FormUrlEncodedContent(form);
        return await TestShop.SendAndFinishAsync(client, request);
    }

    [Fact]
    public async Task GetHome_WritesExactlyOneRow()
    {
        using HttpClient client = _shop.CreateClient();
        DateTime before = DateTime.UtcNow;

        await TestShop.GetAndFinishAsync(client, "/");

        List<RequestLogEntry> rows = _shop.ReadLog();
        Assert.Single(rows);
        RequestLogEntry row = rows[0];
        Assert.Equal("GET", row.Method);
        Assert.Equal("/", row.Path);
        Assert.Equal(200, row.StatusCode);
        Assert.True(row.DurationMs >= 0, "DurationMs was " + row.DurationMs);
        Assert.Null(row.UserId);

        // UTC with milliseconds, in exactly this format, and close to now.
        DateTime loggedTime = DateTime.ParseExact(row.TimeUtc, "yyyy-MM-ddTHH:mm:ss.fffZ",
            CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
        Assert.True(loggedTime >= before.AddMinutes(-1), "Logged time " + row.TimeUtc + " is too early.");
        Assert.True(loggedTime <= DateTime.UtcNow.AddMinutes(1), "Logged time " + row.TimeUtc + " is too late.");
    }

    // The base for the later sensor rule "never fetches CSS": static files MUST be logged.
    [Fact]
    public async Task SiteCss_IsLogged()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await TestShop.GetAndFinishAsync(client, "/css/site.css");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        List<RequestLogEntry> rows = _shop.ReadLog();
        Assert.Single(rows);
        Assert.Equal("GET", rows[0].Method);
        Assert.Equal("/css/site.css", rows[0].Path);
        Assert.Equal(200, rows[0].StatusCode);
    }

    [Fact]
    public async Task SiteJs_IsLogged()
    {
        using HttpClient client = _shop.CreateClient();

        await TestShop.GetAndFinishAsync(client, "/js/site.js");

        List<RequestLogEntry> rows = _shop.ReadLog();
        Assert.Single(rows);
        Assert.Equal("/js/site.js", rows[0].Path);
        Assert.Equal(200, rows[0].StatusCode);
    }

    // Simple values on purpose: the test client (HttpClient) rewrites values like "sv-SE,sv;q=0.9"
    // before sending them. RequestLogMiddlewareTests checks such values without a client in between.
    [Theory]
    [InlineData("User-Agent", "Mozilla/5.0 (Test) AgentTellsTest/1.0")]
    [InlineData("Referer", "http://127.0.0.1/products/1")]
    [InlineData("Accept-Language", "sv-SE")]
    [InlineData("Accept", "text/html")]
    [InlineData("Sec-Fetch-Mode", "navigate")]
    [InlineData("Sec-Fetch-Dest", "document")]
    public async Task SentHeader_IsStoredExactly(string headerName, string headerValue)
    {
        using HttpClient client = _shop.CreateClient();

        await TestShop.SendAndFinishAsync(client, MakeGet("/", headerName, headerValue));

        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.Equal(headerValue, GetLoggedHeader(row, headerName));
    }

    // The test client sends none of these headers by itself, so they must all be NULL.
    [Fact]
    public async Task MissingHeaders_AreStoredAsNull()
    {
        using HttpClient client = _shop.CreateClient();

        await TestShop.GetAndFinishAsync(client, "/");

        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.Null(row.UserAgent);
        Assert.Null(row.Referer);
        Assert.Null(row.AcceptLanguage);
        Assert.Null(row.Accept);
        Assert.Null(row.SecFetchMode);
        Assert.Null(row.SecFetchDest);
    }

    // A client can send huge headers. Only the first 2000 characters are kept.
    [Theory]
    [InlineData("User-Agent")]
    [InlineData("Sec-Fetch-Dest")]
    public async Task VeryLongHeader_IsCutTo2000Characters(string headerName)
    {
        using HttpClient client = _shop.CreateClient();
        string longValue = new string('a', 2500) + new string('b', 2500);

        await TestShop.SendAndFinishAsync(client, MakeGet("/", headerName, longValue));

        string? logged = GetLoggedHeader(_shop.ReadLog()[0], headerName);
        Assert.Equal(new string('a', 2000), logged);
    }

    // A header that is exactly 2000 characters is kept whole.
    [Fact]
    public async Task HeaderOfExactly2000Characters_IsKeptWhole()
    {
        using HttpClient client = _shop.CreateClient();
        string value = new string('x', 2000);

        await TestShop.SendAndFinishAsync(client, MakeGet("/", "User-Agent", value));

        Assert.Equal(value, _shop.ReadLog()[0].UserAgent);
    }

    [Fact]
    public async Task VeryLongPath_IsCutTo2000Characters()
    {
        using HttpClient client = _shop.CreateClient();
        string longPath = "/" + new string('p', 4999);

        HttpResponseMessage response = await TestShop.GetAndFinishAsync(client, longPath);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(longPath.Substring(0, 2000), _shop.ReadLog()[0].Path);
    }

    [Fact]
    public async Task PageThatDoesNotExist_IsLoggedAs404()
    {
        using HttpClient client = _shop.CreateClient();

        await TestShop.GetAndFinishAsync(client, "/this-page-does-not-exist");

        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.Equal("/this-page-does-not-exist", row.Path);
        Assert.Equal(404, row.StatusCode);
    }

    [Fact]
    public async Task Admin_FlagOff_IsLoggedAs404()
    {
        using HttpClient client = _shop.CreateClient();

        await TestShop.GetAndFinishAsync(client, "/admin");

        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.Equal("/admin", row.Path);
        Assert.Equal(404, row.StatusCode);
    }

    [Fact]
    public async Task Admin_FlagOn_IsLoggedAs200()
    {
        using TestShop vulnerableShop = new TestShop(true);
        using HttpClient client = vulnerableShop.CreateClient();

        await TestShop.GetAndFinishAsync(client, "/admin");

        RequestLogEntry row = vulnerableShop.ReadLog()[0];
        Assert.Equal("/admin", row.Path);
        Assert.Equal(200, row.StatusCode);
    }

    [Fact]
    public async Task FailedLogin_WithoutToken_IsLogged()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await PostLoginAsync(client, "1", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.Equal("POST", row.Method);
        Assert.Equal("/login", row.Path);
        Assert.Equal(400, row.StatusCode);
        Assert.Null(row.UserId);
    }

    [Fact]
    public async Task FailedLogin_UnknownCustomer_IsLogged()
    {
        using HttpClient client = _shop.CreateClient();
        string token = await TestShop.GetAntiforgeryTokenAsync(client, "/login");

        HttpResponseMessage response = await PostLoginAsync(client, "99", token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        List<RequestLogEntry> rows = _shop.ReadLog();
        Assert.Equal(2, rows.Count);
        Assert.Equal("GET", rows[0].Method);
        Assert.Equal("/login", rows[0].Path);
        Assert.Equal("POST", rows[1].Method);
        Assert.Equal("/login", rows[1].Path);
        Assert.Equal(400, rows[1].StatusCode);
    }

    // During the login POST itself nobody is logged in yet, so that row has no UserId.
    // Every request after it has the customer's id, static files too.
    [Fact]
    public async Task Login_ThenLaterRequests_HaveTheCustomerId()
    {
        using HttpClient client = _shop.CreateClient();
        string token = await TestShop.GetAntiforgeryTokenAsync(client, "/login");

        HttpResponseMessage loginResponse = await PostLoginAsync(client, "1", token);
        await TestShop.GetAndFinishAsync(client, "/orders");
        await TestShop.GetAndFinishAsync(client, "/css/site.css");

        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
        List<RequestLogEntry> rows = _shop.ReadLog();
        Assert.Equal(4, rows.Count);
        Assert.Equal("POST", rows[1].Method);
        Assert.Equal(302, rows[1].StatusCode);
        Assert.Null(rows[1].UserId);
        Assert.Equal("/orders", rows[2].Path);
        Assert.Equal(200, rows[2].StatusCode);
        Assert.Equal("1", rows[2].UserId);
        Assert.Equal("/css/site.css", rows[3].Path);
        Assert.Equal("1", rows[3].UserId);
    }

    // The logout POST still knows who made it, so that row has the id.
    [Fact]
    public async Task Logout_IsLoggedWithTheCustomerId()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 2);
        string token = await TestShop.GetAntiforgeryTokenAsync(client, "/logout");
        Dictionary<string, string> form = new Dictionary<string, string>();
        form["__RequestVerificationToken"] = token;
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/logout");
        request.Content = new FormUrlEncodedContent(form);

        await TestShop.SendAndFinishAsync(client, request);
        await TestShop.GetAndFinishAsync(client, "/");

        List<RequestLogEntry> rows = _shop.ReadLog();
        RequestLogEntry logoutRow = rows[rows.Count - 2];
        Assert.Equal("POST", logoutRow.Method);
        Assert.Equal("/logout", logoutRow.Path);
        Assert.Equal("2", logoutRow.UserId);
        Assert.Null(rows[rows.Count - 1].UserId);
    }

    [Fact]
    public async Task TamperedLoginCookie_IsLoggedWithoutCustomerId()
    {
        using HttpClient client = _shop.CreateClientWithoutCookies();
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/orders");
        request.Headers.Add("Cookie", "AgentTells.Login=CustomerId=1");

        HttpResponseMessage response = await TestShop.SendAndFinishAsync(client, request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.Equal(302, row.StatusCode);
        Assert.Null(row.UserId);
    }

    // The log must never hold secrets: no query string, no form content, no tokens, no other cookies.
    [Fact]
    public async Task Secrets_AreNeverLogged()
    {
        using HttpClient client = _shop.CreateClient();
        HttpResponseMessage loginPage = await TestShop.GetAndFinishAsync(client, "/login");
        string antiforgeryCookie = FindAntiforgeryCookieValue(loginPage);
        string token = await TestShop.GetAntiforgeryTokenAsync(client, "/login");
        HttpResponseMessage loginResponse = await PostLoginAsync(client, "1", token);
        string? loginCookie = TestShop.GetSetCookieValue(loginResponse, "AgentTells.Login");
        await TestShop.GetAndFinishAsync(client, "/?secret=abc123xyz");

        string logText = _shop.ReadLogAsText();

        Assert.NotNull(loginCookie);
        Assert.Contains("/login", logText);
        Assert.DoesNotContain("abc123xyz", logText);
        Assert.DoesNotContain("secret", logText);
        Assert.DoesNotContain("?", logText);
        Assert.DoesNotContain("customerId", logText);
        Assert.DoesNotContain("RequestVerificationToken", logText);
        Assert.DoesNotContain(token, logText);
        Assert.DoesNotContain(antiforgeryCookie, logText);
        Assert.DoesNotContain(loginCookie, logText);
    }

    // KNOWN GAP (documented on purpose): the host filter answers 400 before our middleware runs,
    // so a request with a wrong Host header is NOT logged. If this test ever goes red, the gap is closed.
    [Fact]
    public async Task WrongHost_Gets400_AndIsNotLogged()
    {
        using HttpClient client = _shop.CreateClient();
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = "evil.example";

        HttpResponseMessage response = await TestShop.SendAndFinishAsync(client, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_shop.ReadLog());
    }

    // If the log can't be written, the visitor still gets the page, and the error goes to the console log.
    [Fact]
    public async Task BrokenLog_RequestIsStillAnswered_AndErrorIsLogged()
    {
        using HttpClient client = _shop.CreateClient();
        // Start the app first, so the table exists, then break the log on purpose.
        await TestShop.GetAndFinishAsync(client, "/privacy");
        using (SqliteConnection connection = new SqliteConnection(_shop.LogConnectionString))
        {
            connection.Open();
            using SqliteCommand drop = connection.CreateCommand();
            drop.CommandText = "DROP TABLE RequestLog";
            drop.ExecuteNonQuery();
        }

        HttpResponseMessage response = await client.GetAsync("/");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Blue Coffee Mug", html);
        bool foundError = false;
        foreach (string message in _shop.Logs.GetMessages())
        {
            if (message.StartsWith("Error: ") && message.Contains("Could not write the request log"))
            {
                foundError = true;
            }
        }
        Assert.True(foundError, "No error about the request log. Log: " + string.Join(" | ", _shop.Logs.GetMessages()));
    }
}
