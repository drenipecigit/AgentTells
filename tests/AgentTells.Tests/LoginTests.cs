using System.Net;

namespace AgentTells.Tests;

// The pretend login: pick Anna or Bertil, no password. The login is kept in a signed and
// encrypted cookie, so it cannot be changed by hand.
public class LoginTests : IDisposable
{
    private const string LoginCookieName = "AgentTells.Login";

    private readonly TestShop _shop;

    public LoginTests()
    {
        _shop = new TestShop();
    }

    public void Dispose()
    {
        _shop.Dispose();
    }

    [Fact]
    public async Task LoginPage_ListsBothCustomers()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/login");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Anna", html);
        Assert.Contains("Bertil", html);
    }

    [Fact]
    public async Task Login_WithoutAntiforgeryToken_Returns400AndDoesNotLogIn()
    {
        using HttpClient client = _shop.CreateClient();
        Dictionary<string, string> form = new Dictionary<string, string>();
        form["customerId"] = "1";

        HttpResponseMessage response = await client.PostAsync("/login", new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(TestShop.GetSetCookieValue(response, LoginCookieName));
    }

    [Fact]
    public async Task Login_AsAnna_RedirectsToOrdersAndSetsTheLoginCookie()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await TestShop.LoginAsAsync(client, 1);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/orders", TestShop.GetRedirectPath(response));
        Assert.NotNull(TestShop.GetSetCookieValue(response, LoginCookieName));
    }

    [Fact]
    public async Task LoginCookie_IsHttpOnlyAndSameSiteStrict()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await TestShop.LoginAsAsync(client, 1);
        string? header = TestShop.GetSetCookieHeader(response, LoginCookieName);

        Assert.NotNull(header);
        string lowerHeader = header.ToLowerInvariant();
        Assert.Contains("httponly", lowerHeader);
        Assert.Contains("samesite=strict", lowerHeader);
    }

    [Fact]
    public async Task LoginCookie_IsNotPlainText()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await TestShop.LoginAsAsync(client, 1);
        string? cookieValue = TestShop.GetSetCookieValue(response, LoginCookieName);

        Assert.NotNull(cookieValue);
        Assert.DoesNotContain("CustomerId", cookieValue);
        Assert.DoesNotContain("=1", cookieValue);
        Assert.DoesNotContain("Anna", cookieValue);
        // An encrypted ticket is long. A plain "1" or "CustomerId=1" is not.
        Assert.True(cookieValue.Length > 100, "The cookie is only " + cookieValue.Length + " characters long.");
    }

    [Fact]
    public async Task Login_WithUnknownCustomer_Returns400AndDoesNotLogIn()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await TestShop.LoginAsAsync(client, 99);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(TestShop.GetSetCookieValue(response, LoginCookieName));
        HttpResponseMessage ordersResponse = await client.GetAsync("/orders");
        Assert.Equal(HttpStatusCode.Redirect, ordersResponse.StatusCode);
        Assert.Equal("/login", TestShop.GetRedirectPath(ordersResponse));
    }

    [Fact]
    public async Task RealLoginCookie_SentByHand_IsAccepted()
    {
        // The control for the tamper test below: the same way of sending works with the real cookie.
        using HttpClient loginClient = _shop.CreateClient();
        HttpResponseMessage loginResponse = await TestShop.LoginAsAsync(loginClient, 1);
        string? cookieValue = TestShop.GetSetCookieValue(loginResponse, LoginCookieName);
        Assert.NotNull(cookieValue);

        using HttpClient client = _shop.CreateClientWithoutCookies();
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/orders");
        request.Headers.Add("Cookie", LoginCookieName + "=" + cookieValue);
        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task TamperedLoginCookie_IsRejected()
    {
        using HttpClient loginClient = _shop.CreateClient();
        HttpResponseMessage loginResponse = await TestShop.LoginAsAsync(loginClient, 1);
        string? cookieValue = TestShop.GetSetCookieValue(loginResponse, LoginCookieName);
        Assert.NotNull(cookieValue);

        // Change one character in the middle of the cookie.
        int middle = cookieValue.Length / 2;
        char oldCharacter = cookieValue[middle];
        char newCharacter = 'A';
        if (oldCharacter == 'A')
        {
            newCharacter = 'B';
        }
        string tamperedValue = cookieValue.Substring(0, middle) + newCharacter + cookieValue.Substring(middle + 1);

        using HttpClient client = _shop.CreateClientWithoutCookies();
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/orders");
        request.Headers.Add("Cookie", LoginCookieName + "=" + tamperedValue);
        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", TestShop.GetRedirectPath(response));
    }

    [Fact]
    public async Task HandMadeLoginCookie_IsRejected()
    {
        using HttpClient client = _shop.CreateClientWithoutCookies();
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "/orders");
        request.Headers.Add("Cookie", LoginCookieName + "=CustomerId=2");

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", TestShop.GetRedirectPath(response));
    }

    [Fact]
    public async Task Logout_LogsOut()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);
        Assert.Equal(HttpStatusCode.OK, await TestShop.GetStatusAsync(client, "/orders"));

        // The token must come from a page shown while logged in, because it is tied to the user.
        string token = await TestShop.GetAntiforgeryTokenAsync(client, "/logout");
        Dictionary<string, string> form = new Dictionary<string, string>();
        form["__RequestVerificationToken"] = token;
        HttpResponseMessage logoutResponse = await client.PostAsync("/logout", new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);
        Assert.Equal("/", TestShop.GetRedirectPath(logoutResponse));
        HttpResponseMessage ordersResponse = await client.GetAsync("/orders");
        Assert.Equal(HttpStatusCode.Redirect, ordersResponse.StatusCode);
        Assert.Equal("/login", TestShop.GetRedirectPath(ordersResponse));
    }

    [Fact]
    public async Task Logout_WithoutAntiforgeryToken_Returns400AndStaysLoggedIn()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);

        Dictionary<string, string> form = new Dictionary<string, string>();
        HttpResponseMessage logoutResponse = await client.PostAsync("/logout", new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.BadRequest, logoutResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, await TestShop.GetStatusAsync(client, "/orders"));
    }

    [Fact]
    public async Task GetLogout_DoesNotLogOut()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);

        HttpResponseMessage logoutPage = await client.GetAsync("/logout");

        Assert.Equal(HttpStatusCode.OK, logoutPage.StatusCode);
        Assert.Equal(HttpStatusCode.OK, await TestShop.GetStatusAsync(client, "/orders"));
    }
}
