using System.Net;

namespace AgentTells.Tests;

// Lab hole 1: IDOR on /orders/{id}. Both modes are tested.
// Flag off = closed: someone else's order gives 404.
// Flag on = open: any logged-in customer can read any order by changing the id.
// Anna (customer 1) owns 1, 3, 5. Bertil (customer 2) owns 2, 4, 6.
public abstract class IdorTestsBase : IDisposable
{
    protected readonly TestShop Shop;

    protected IdorTestsBase(bool vulnerabilitiesOn)
    {
        Shop = new TestShop(vulnerabilitiesOn);
    }

    public void Dispose()
    {
        Shop.Dispose();
    }

    protected async Task<HttpClient> LoggedInAsAnnaAsync()
    {
        HttpClient client = Shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);
        return client;
    }

    // These rules are the same in both modes, so both test classes run them.

    [Fact]
    public async Task Anna_OwnOrder_Gets200()
    {
        using HttpClient client = await LoggedInAsAnnaAsync();

        HttpResponseMessage response = await client.GetAsync("/orders/1");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Blue Coffee Mug", html);
    }

    [Fact]
    public async Task Anna_UnknownOrder_Gets404()
    {
        using HttpClient client = await LoggedInAsAnnaAsync();

        Assert.Equal(HttpStatusCode.NotFound, await TestShop.GetStatusAsync(client, "/orders/999"));
    }

    [Fact]
    public async Task NotLoggedIn_BertilsOrder_RedirectsToLogin()
    {
        using HttpClient client = Shop.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/orders/2");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", TestShop.GetRedirectPath(response));
    }

    [Fact]
    public async Task Anna_OrdersList_StillShowsOnlyHerOwnOrders()
    {
        using HttpClient client = await LoggedInAsAnnaAsync();

        HttpResponseMessage response = await client.GetAsync("/orders");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Contains("Blue Coffee Mug", html);
        Assert.DoesNotContain("Wool Socks", html);
        Assert.DoesNotContain("Green Tea Box", html);
        Assert.DoesNotContain("Paper Notebook", html);
    }
}

public class IdorTestsFlagOff : IdorTestsBase
{
    public IdorTestsFlagOff() : base(false)
    {
    }

    [Fact]
    public async Task Anna_BertilsOrder_Gets404()
    {
        using HttpClient client = await LoggedInAsAnnaAsync();

        HttpResponseMessage response = await client.GetAsync("/orders/2");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("Wool Socks", html);
        Assert.DoesNotContain("Bertil", html);
    }
}

public class IdorTestsFlagOn : IdorTestsBase
{
    public IdorTestsFlagOn() : base(true)
    {
    }

    [Fact]
    public async Task Anna_BertilsOrder_Gets200AndShowsIt()
    {
        using HttpClient client = await LoggedInAsAnnaAsync();

        HttpResponseMessage response = await client.GetAsync("/orders/2");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Wool Socks x2", html);
        Assert.Contains("Bertil", html);
    }
}
