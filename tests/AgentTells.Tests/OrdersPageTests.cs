using System.Net;

namespace AgentTells.Tests;

// /orders and /orders/{id}: you must be logged in, and you only see your own orders.
// Anna owns orders 1, 3, 5. Bertil owns orders 2, 4, 6.
public class OrdersPageTests : IDisposable
{
    private readonly TestShop _shop;

    public OrdersPageTests()
    {
        _shop = new TestShop();
    }

    public void Dispose()
    {
        _shop.Dispose();
    }

    [Fact]
    public async Task NotLoggedIn_OrdersList_RedirectsToLogin()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/orders");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", TestShop.GetRedirectPath(response));
    }

    [Fact]
    public async Task NotLoggedIn_OrderPage_RedirectsToLogin()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/orders/1");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", TestShop.GetRedirectPath(response));
    }

    [Fact]
    public async Task Anna_OrdersList_ShowsOnlyAnnasOrders()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);

        HttpResponseMessage response = await client.GetAsync("/orders");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Blue Coffee Mug", html);
        Assert.Contains("Desk Lamp", html);
        Assert.Contains("Wall Clock", html);
        Assert.Contains("href=\"/orders/1\"", html);
        Assert.DoesNotContain("Wool Socks", html);
        Assert.DoesNotContain("Green Tea Box", html);
        Assert.DoesNotContain("Paper Notebook", html);
        Assert.DoesNotContain("href=\"/orders/2\"", html);
    }

    [Fact]
    public async Task Bertil_OrdersList_ShowsOnlyBertilsOrders()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 2);

        HttpResponseMessage response = await client.GetAsync("/orders");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Wool Socks x2", html);
        Assert.Contains("Green Tea Box", html);
        Assert.Contains("Paper Notebook x3", html);
        Assert.DoesNotContain("Blue Coffee Mug", html);
        Assert.DoesNotContain("Desk Lamp", html);
        Assert.DoesNotContain("Wall Clock", html);
    }

    [Fact]
    public async Task Anna_OwnOrder_Gets200()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);

        HttpResponseMessage response = await client.GetAsync("/orders/1");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Blue Coffee Mug", html);
        Assert.Contains("129.00 SEK", html);
        Assert.Contains("Anna", html);
    }

    [Fact]
    public async Task Anna_BertilsOrder_Gets404()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);

        HttpResponseMessage response = await client.GetAsync("/orders/2");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("Wool Socks", html);
    }

    [Fact]
    public async Task Anna_UnknownOrder_Gets404()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);

        HttpResponseMessage response = await client.GetAsync("/orders/999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
