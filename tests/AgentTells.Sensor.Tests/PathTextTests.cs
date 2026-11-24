namespace AgentTells.Sensor.Tests;

// PathText.Normalize cleans a path before a rule compares it.
// All paths here are invented attacker text.
public class PathTextTests
{
    [Fact]
    public void Null_StaysNull()
    {
        Assert.Null(PathText.Normalize(null));
    }

    [Fact]
    public void Empty_StaysEmpty()
    {
        Assert.Equal("", PathText.Normalize(""));
    }

    [Fact]
    public void NormalPath_IsUnchanged()
    {
        Assert.Equal("/products/1", PathText.Normalize("/products/1"));
    }

    // ---- lower case ----

    [Theory]
    [InlineData("/ADMIN", "/admin")]
    [InlineData("/AdMiN/Users", "/admin/users")]
    [InlineData("/.ENV", "/.env")]
    public void UpperCase_BecomesLowerCase(string path, string expected)
    {
        Assert.Equal(expected, PathText.Normalize(path));
    }

    // ---- encoded slash ----

    [Theory]
    [InlineData("/admin%2Fusers", "/admin/users")]
    [InlineData("/admin%2fusers", "/admin/users")]
    [InlineData("%2Fadmin", "/admin")]
    public void EncodedSlash_BecomesSlash(string path, string expected)
    {
        Assert.Equal(expected, PathText.Normalize(path));
    }

    // ---- double slashes ----

    [Theory]
    [InlineData("//admin", "/admin")]
    [InlineData("///admin//x", "/admin/x")]
    [InlineData("/admin//", "/admin/")]
    public void RepeatedSlashes_BecomeOne(string path, string expected)
    {
        Assert.Equal(expected, PathText.Normalize(path));
    }

    // An encoded slash next to a real one must also end up as one slash.
    [Theory]
    [InlineData("/%2Fadmin", "/admin")]
    [InlineData("%2F%2Fadmin", "/admin")]
    public void EncodedAndRealSlashes_BecomeOne(string path, string expected)
    {
        Assert.Equal(expected, PathText.Normalize(path));
    }

    // Only %2F is decoded. Every other code is left as it is (the server already decoded those).
    [Fact]
    public void OtherPercentCodes_AreLeftAlone()
    {
        Assert.Equal("/%61dmin", PathText.Normalize("/%61dmin"));
    }
}
