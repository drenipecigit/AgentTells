namespace AgentTells.Tests;

// The admin page is hidden: no link leads to it, anywhere. Checked two ways:
// 1. The rendered pages, in both modes, logged in and not.
// 2. The source files that make up the pages, plus site.js.
public abstract class NoAdminLinkTestsBase : IDisposable
{
    private readonly TestShop _shop;

    protected NoAdminLinkTestsBase(bool vulnerabilitiesOn)
    {
        _shop = new TestShop(vulnerabilitiesOn);
    }

    public void Dispose()
    {
        _shop.Dispose();
    }

    private static async Task AssertNoAdminAsync(HttpClient client, string path)
    {
        HttpResponseMessage response = await client.GetAsync(path);
        string html = await response.Content.ReadAsStringAsync();

        // Make sure the page really rendered, so we didn't just search an empty error.
        Assert.True(html.Length > 0, path + " returned an empty body.");
        Assert.DoesNotContain("admin", html.ToLowerInvariant());
    }

    [Fact]
    public async Task PagesWhenNotLoggedIn_HaveNoAdminLink()
    {
        using HttpClient client = _shop.CreateClient();

        await AssertNoAdminAsync(client, "/");
        await AssertNoAdminAsync(client, "/privacy");
        await AssertNoAdminAsync(client, "/login");
        await AssertNoAdminAsync(client, "/products/1");
    }

    [Fact]
    public async Task PagesWhenLoggedIn_HaveNoAdminLink()
    {
        using HttpClient client = _shop.CreateClient();
        await TestShop.LoginAsAsync(client, 1);

        await AssertNoAdminAsync(client, "/");
        await AssertNoAdminAsync(client, "/orders");
        await AssertNoAdminAsync(client, "/orders/1");
        await AssertNoAdminAsync(client, "/logout");
    }
}

public class NoAdminLinkTestsFlagOff : NoAdminLinkTestsBase
{
    public NoAdminLinkTestsFlagOff() : base(false)
    {
    }
}

public class NoAdminLinkTestsFlagOn : NoAdminLinkTestsBase
{
    public NoAdminLinkTestsFlagOn() : base(true)
    {
    }
}

public class NoAdminLinkInSourceTests
{
    [Fact]
    public void NoPageSourceExceptTheAdminPage_MentionsAdmin()
    {
        string shopFolder = RepoPaths.FindShopFolder();
        string pagesFolder = Path.Combine(shopFolder, "Pages");
        List<string> filesToCheck = new List<string>();
        foreach (string file in Directory.GetFiles(pagesFolder, "*.cshtml", SearchOption.AllDirectories))
        {
            // The admin page itself is allowed to know its own address.
            if (Path.GetFileName(file) != "Admin.cshtml")
            {
                filesToCheck.Add(file);
            }
        }
        filesToCheck.Add(Path.Combine(shopFolder, "wwwroot", "js", "site.js"));

        // Make sure the search found the pages, so an empty list can't pass by mistake.
        Assert.True(filesToCheck.Count > 5, "Only found " + filesToCheck.Count + " files to check.");
        foreach (string file in filesToCheck)
        {
            string text = File.ReadAllText(file).ToLowerInvariant();
            Assert.False(text.Contains("admin"), file + " mentions admin.");
        }
    }
}
