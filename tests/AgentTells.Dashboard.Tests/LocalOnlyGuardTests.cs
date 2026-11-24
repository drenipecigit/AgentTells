using AgentTells.Dashboard.Security;

namespace AgentTells.Dashboard.Tests;

public class LocalOnlyGuardTests
{
    [Fact]
    public void AllInterfacesUrl_IsNotLoopback()
    {
        string[] urls = { "http://0.0.0.0:5000" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.False(result);
    }

    [Fact]
    public void HttpLoopbackUrl_IsLoopback()
    {
        string[] urls = { "http://127.0.0.1:5000" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.True(result);
    }

    [Fact]
    public void HttpsLoopbackUrl_IsLoopback()
    {
        string[] urls = { "https://127.0.0.1:5001" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.True(result);
    }

    [Fact]
    public void OneBadUrlInTheList_IsNotLoopback()
    {
        string[] urls = { "http://127.0.0.1:5000", "http://0.0.0.0:5001" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.False(result);
    }

    [Fact]
    public void LocalhostName_IsNotAccepted()
    {
        string[] urls = { "http://localhost:5000" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.False(result);
    }

    [Fact]
    public void Ipv6Loopback_IsNotAccepted()
    {
        string[] urls = { "http://[::1]:5000" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.False(result);
    }

    [Fact]
    public void LanAddress_IsNotLoopback()
    {
        string[] urls = { "http://192.168.1.10:5000" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.False(result);
    }

    [Fact]
    public void StarWildcard_IsNotLoopback()
    {
        string[] urls = { "http://*:5000" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.False(result);
    }

    [Fact]
    public void PlusWildcard_IsNotLoopback()
    {
        string[] urls = { "http://+:5000" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.False(result);
    }

    [Fact]
    public void TextThatIsNotAUrl_IsNotLoopback()
    {
        string[] urls = { "not a url" };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.False(result);
    }

    [Fact]
    public void EmptyList_IsNotLoopback()
    {
        string[] urls = { };

        bool result = LocalOnlyGuard.AreAllUrlsLoopback(urls);

        Assert.False(result);
    }
}
