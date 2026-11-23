using System.Net;
using AgentTells.Shop.RequestLogging;

namespace AgentTells.Tests;

// The visitor cookie: a random id that lets a later sensor follow one visitor through the log,
// and see clients that never send the cookie back.
public class VisitorCookieTests : IDisposable
{
    private const string CookieName = "AgentTells.Visitor";

    private readonly TestShop _shop;

    public VisitorCookieTests()
    {
        _shop = new TestShop();
    }

    public void Dispose()
    {
        _shop.Dispose();
    }

    [Fact]
    public async Task FirstRequest_GetsTheCookie_WithTheRightFlags()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await TestShop.GetAndFinishAsync(client, "/");

        string? header = TestShop.GetSetCookieHeader(response, CookieName);
        Assert.NotNull(header);
        string lowerHeader = header.ToLowerInvariant();
        Assert.Contains("httponly", lowerHeader);
        Assert.Contains("samesite=lax", lowerHeader);
        Assert.Contains("path=/", lowerHeader);
        // A session cookie (no end date), and not "secure" because the lab runs on http.
        Assert.DoesNotContain("expires", lowerHeader);
        Assert.DoesNotContain("max-age", lowerHeader);
        Assert.DoesNotContain("secure", lowerHeader);

        string? value = TestShop.GetSetCookieValue(response, CookieName);
        Assert.NotNull(value);
        Assert.True(VisitorId.IsValid(value), "Not a valid visitor id: " + value);
    }

    [Fact]
    public async Task FirstRequest_IsLoggedAsNotSent_WithTheNewId()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await TestShop.GetAndFinishAsync(client, "/");

        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.False(row.VisitorCookieSent);
        Assert.Equal(TestShop.GetSetCookieValue(response, CookieName), row.VisitorId);
    }

    // A browser sends the cookie back: same id, "sent", and the cookie is not set again.
    [Fact]
    public async Task ClientThatKeepsCookies_SendsItBack_AndKeepsTheSameId()
    {
        using HttpClient client = _shop.CreateClient();
        HttpResponseMessage first = await TestShop.GetAndFinishAsync(client, "/");

        HttpResponseMessage second = await TestShop.GetAndFinishAsync(client, "/css/site.css");

        Assert.Null(TestShop.GetSetCookieHeader(second, CookieName));
        List<RequestLogEntry> rows = _shop.ReadLog();
        Assert.Equal(2, rows.Count);
        Assert.True(rows[1].VisitorCookieSent);
        Assert.Equal(TestShop.GetSetCookieValue(first, CookieName), rows[1].VisitorId);
        Assert.Equal(rows[0].VisitorId, rows[1].VisitorId);
    }

    // The signal for the sensor: a client that never sends the cookie back gets a new id every time.
    [Fact]
    public async Task ClientWithoutCookies_GetsANewIdEveryTime()
    {
        using HttpClient client = _shop.CreateClientWithoutCookies();

        await TestShop.GetAndFinishAsync(client, "/");
        await TestShop.GetAndFinishAsync(client, "/");
        await TestShop.GetAndFinishAsync(client, "/");

        List<RequestLogEntry> rows = _shop.ReadLog();
        Assert.Equal(3, rows.Count);
        foreach (RequestLogEntry row in rows)
        {
            Assert.False(row.VisitorCookieSent);
            Assert.True(VisitorId.IsValid(row.VisitorId), "Not a valid visitor id: " + row.VisitorId);
        }
        Assert.NotEqual(rows[0].VisitorId, rows[1].VisitorId);
        Assert.NotEqual(rows[1].VisitorId, rows[2].VisitorId);
        Assert.NotEqual(rows[0].VisitorId, rows[2].VisitorId);
    }

    // Static files go through the middleware too, so CSS as the very first request also gets the cookie.
    [Fact]
    public async Task CssAsFirstRequest_AlsoGetsTheCookie()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await TestShop.GetAndFinishAsync(client, "/css/site.css");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(TestShop.GetSetCookieValue(response, CookieName));
        Assert.Equal("/css/site.css", _shop.ReadLog()[0].Path);
    }

    // A made-up cookie value is never trusted and never written to the log.
    [Fact]
    public async Task InvalidCookie_GetsANewId_AndIsNotLogged()
    {
        using HttpClient client = _shop.CreateClientWithoutCookies();
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Cookie", CookieName + "=hello'--");

        HttpResponseMessage response = await TestShop.SendAndFinishAsync(client, request);

        string? newValue = TestShop.GetSetCookieValue(response, CookieName);
        Assert.NotNull(newValue);
        Assert.True(VisitorId.IsValid(newValue), "Not a valid visitor id: " + newValue);
        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.False(row.VisitorCookieSent);
        Assert.Equal(newValue, row.VisitorId);
        Assert.DoesNotContain("hello", _shop.ReadLogAsText());
    }

    // An id that looks right but has one character too many is also refused.
    [Fact]
    public async Task CookieWithOneCharacterTooMany_IsRefused()
    {
        using HttpClient client = _shop.CreateClientWithoutCookies();
        string tooLong = "0123456789abcdef0123456789abcdef0";
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Cookie", CookieName + "=" + tooLong);

        await TestShop.SendAndFinishAsync(client, request);

        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.False(row.VisitorCookieSent);
        Assert.NotEqual(tooLong, row.VisitorId);
        Assert.DoesNotContain(tooLong, _shop.ReadLogAsText());
    }

    // A valid id sent by hand is accepted as it is.
    [Fact]
    public async Task ValidCookieSentByHand_IsKept()
    {
        using HttpClient client = _shop.CreateClientWithoutCookies();
        string id = "0123456789abcdef0123456789abcdef";
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("Cookie", CookieName + "=" + id);

        HttpResponseMessage response = await TestShop.SendAndFinishAsync(client, request);

        Assert.Null(TestShop.GetSetCookieHeader(response, CookieName));
        RequestLogEntry row = _shop.ReadLog()[0];
        Assert.True(row.VisitorCookieSent);
        Assert.Equal(id, row.VisitorId);
    }

    // The login still works when the visitor cookie is set in the same response.
    [Fact]
    public async Task Login_WithoutVisitorCookie_SetsBothCookies()
    {
        using HttpClient client = _shop.CreateClientWithoutCookies();
        HttpResponseMessage loginPage = await TestShop.GetAndFinishAsync(client, "/login");
        string html = await loginPage.Content.ReadAsStringAsync();
        string token = ReadTokenFromHtml(html);
        string antiforgeryCookie = FindAntiforgeryCookie(loginPage);

        Dictionary<string, string> form = new Dictionary<string, string>();
        form["customerId"] = "1";
        form["__RequestVerificationToken"] = token;
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, "/login");
        request.Content = new FormUrlEncodedContent(form);
        // Only the antiforgery cookie, no visitor cookie, so the POST response must set both.
        request.Headers.Add("Cookie", antiforgeryCookie);

        HttpResponseMessage response = await TestShop.SendAndFinishAsync(client, request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/orders", TestShop.GetRedirectPath(response));
        Assert.NotNull(TestShop.GetSetCookieValue(response, "AgentTells.Login"));
        Assert.NotNull(TestShop.GetSetCookieValue(response, CookieName));
    }

    // Returns "name=value" of the antiforgery cookie, ready to send back in a Cookie header.
    private static string FindAntiforgeryCookie(HttpResponseMessage response)
    {
        IEnumerable<string>? setCookieHeaders;
        bool found = response.Headers.TryGetValues("Set-Cookie", out setCookieHeaders);
        if (found && setCookieHeaders != null)
        {
            foreach (string header in setCookieHeaders)
            {
                if (header.StartsWith(".AspNetCore.Antiforgery."))
                {
                    return header.Substring(0, header.IndexOf(';'));
                }
            }
        }
        throw new InvalidOperationException("No antiforgery cookie in the response.");
    }

    private static string ReadTokenFromHtml(string html)
    {
        string valueMarker = "value=\"";
        int fieldStart = html.IndexOf("name=\"__RequestVerificationToken\"");
        int valueStart = html.IndexOf(valueMarker, fieldStart) + valueMarker.Length;
        int valueEnd = html.IndexOf("\"", valueStart);
        return html.Substring(valueStart, valueEnd - valueStart);
    }
}
