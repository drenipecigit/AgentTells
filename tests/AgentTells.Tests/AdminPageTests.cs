using System.Net;
using AgentTells.Shop.Data;
using AgentTells.Shop.Pages;
using AgentTells.Shop.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Tests;

// Lab hole 2: a hidden admin page at /admin with no access check. Both modes are tested.
// Flag off = closed: 404, exactly like a page that does not exist.
// Flag on = open: every order for every customer, for anyone, logged in or not. Read only.
public class AdminPageTestsFlagOff : IDisposable
{
    private readonly TestShop _shop;

    public AdminPageTestsFlagOff()
    {
        _shop = new TestShop(false);
    }

    public void Dispose()
    {
        _shop.Dispose();
    }

    [Fact]
    public async Task Admin_NotLoggedIn_Gets404()
    {
        using HttpClient client = _shop.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, await TestShop.GetStatusAsync(client, "/admin"));
    }

    [Fact]
    public async Task Admin_LoggedInAsAnna_Gets404()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);

        Assert.Equal(HttpStatusCode.NotFound, await TestShop.GetStatusAsync(client, "/admin"));
    }

    [Fact]
    public async Task Admin_LooksExactlyLikeAPageThatDoesNotExist()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage adminResponse = await client.GetAsync("/admin");
        HttpResponseMessage missingResponse = await client.GetAsync("/this-page-does-not-exist");
        string adminBody = await adminResponse.Content.ReadAsStringAsync();
        string missingBody = await missingResponse.Content.ReadAsStringAsync();

        Assert.Equal(missingResponse.StatusCode, adminResponse.StatusCode);
        Assert.Equal(missingBody, adminBody);
        Assert.Equal(missingResponse.Content.Headers.ContentType, adminResponse.Content.Headers.ContentType);
    }
}

// The check inside OnGet is a second layer: in safe mode the address /admin does not even exist,
// so no HTTP request reaches OnGet. This test calls OnGet directly, so the check stays tested.
public class AdminPageOnGetTests : IDisposable
{
    private readonly TestDatabase _database;
    private readonly OrderRepository _orders;

    public AdminPageOnGetTests()
    {
        _database = new TestDatabase();
        ShopDatabase.EnsureCreatedAndSeeded(_database.ConnectionString);
        _orders = new OrderRepository(_database.ConnectionString);
    }

    public void Dispose()
    {
        _database.Dispose();
    }

    [Fact]
    public void OnGet_FlagOff_ReturnsNotFound_AndLoadsNoOrders()
    {
        AdminModel page = new AdminModel(_orders, new LabSettings(false));

        IActionResult result = page.OnGet();

        Assert.IsType<NotFoundResult>(result);
        Assert.Empty(page.Orders);
    }

    [Fact]
    public void OnGet_FlagOn_LoadsEveryOrder()
    {
        AdminModel page = new AdminModel(_orders, new LabSettings(true));

        IActionResult result = page.OnGet();

        Assert.IsType<PageResult>(result);
        Assert.Equal(6, page.Orders.Count);
    }
}

public class AdminPageTestsFlagOn : IDisposable
{
    private readonly TestShop _shop;

    public AdminPageTestsFlagOn()
    {
        _shop = new TestShop(true);
    }

    public void Dispose()
    {
        _shop.Dispose();
    }

    private static void AssertShowsEveryOrder(string html)
    {
        Assert.Contains("Blue Coffee Mug", html);
        Assert.Contains("Wool Socks x2", html);
        Assert.Contains("Desk Lamp", html);
        Assert.Contains("Green Tea Box", html);
        Assert.Contains("Wall Clock", html);
        Assert.Contains("Paper Notebook x3", html);
        Assert.Contains("Anna", html);
        Assert.Contains("Bertil", html);
    }

    // The page may only show data: nothing on it can send a request that changes something.
    private static void AssertHasNoControls(string html)
    {
        string lowerHtml = html.ToLowerInvariant();
        Assert.DoesNotContain("<form", lowerHtml);
        Assert.DoesNotContain("<button", lowerHtml);
        Assert.DoesNotContain("<input", lowerHtml);
    }

    [Fact]
    public async Task Admin_NotLoggedIn_ShowsEveryOrder_WithNoAccessCheck()
    {
        using HttpClient client = _shop.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/admin");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertShowsEveryOrder(html);
        AssertHasNoControls(html);
    }

    [Fact]
    public async Task Admin_LoggedInAsAnna_ShowsEveryOrder_AndStillHasNoControls()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);

        HttpResponseMessage response = await client.GetAsync("/admin");
        string html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertShowsEveryOrder(html);
        AssertHasNoControls(html);
    }
}
