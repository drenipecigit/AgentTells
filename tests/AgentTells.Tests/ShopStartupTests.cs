using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AgentTells.Tests;

// Starts the real Shop (Program.cs) in memory. TestServer opens no network socket.
public class ShopStartupTests
{
    [Fact]
    public void Shop_RefusesToStart_WhenUrlIsAllInterfaces()
    {
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factoryWithBadUrl = factory.WithWebHostBuilder(UseAllInterfacesUrl);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => factoryWithBadUrl.CreateClient());

        // Make sure it was our guard that stopped the start, not some other error.
        Assert.Contains("Refusing to start", error.Message);
        Assert.Contains("http://0.0.0.0:5000", error.Message);
    }

    private static void UseAllInterfacesUrl(IWebHostBuilder builder)
    {
        builder.UseSetting("urls", "http://0.0.0.0:5000");
    }
}
