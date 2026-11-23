using AgentTells.Shop.RequestLogging;
using Microsoft.AspNetCore.Http;

namespace AgentTells.Tests;

public class VisitorIdTests
{
    private static bool IsLowercaseHex(string text)
    {
        foreach (char character in text)
        {
            bool isDigit = character >= '0' && character <= '9';
            bool isLetter = character >= 'a' && character <= 'f';
            if (!isDigit && !isLetter)
            {
                return false;
            }
        }
        return true;
    }

    [Fact]
    public void CookieName_IsAgentTellsVisitor()
    {
        Assert.Equal("AgentTells.Visitor", VisitorId.CookieName);
    }

    [Fact]
    public void CreateNew_Gives32LowercaseHexCharacters()
    {
        string id = VisitorId.CreateNew();

        Assert.Equal(32, id.Length);
        Assert.True(IsLowercaseHex(id), "Not lowercase hex: " + id);
    }

    [Fact]
    public void CreateNew_GivesADifferentIdEachTime()
    {
        string first = VisitorId.CreateNew();
        string second = VisitorId.CreateNew();

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void IsValid_IsTrue_ForANewId()
    {
        Assert.True(VisitorId.IsValid(VisitorId.CreateNew()));
    }

    [Fact]
    public void IsValid_IsTrue_ForEveryHexCharacter()
    {
        Assert.True(VisitorId.IsValid("0123456789abcdef0123456789abcdef"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0123456789abcdef0123456789abcde")]
    [InlineData("0123456789abcdef0123456789abcdef0")]
    [InlineData("0123456789ABCDEF0123456789ABCDEF")]
    [InlineData("0123456789abcdef0123456789abcdeg")]
    [InlineData("g123456789abcdef0123456789abcdef")]
    [InlineData("/123456789abcdef0123456789abcdef")]
    [InlineData(":123456789abcdef0123456789abcdef")]
    [InlineData("`123456789abcdef0123456789abcdef")]
    [InlineData("' OR 1=1 --")]
    [InlineData("0123456789abcdef 123456789abcdef")]
    public void IsValid_IsFalse_ForAnythingElse(string value)
    {
        Assert.False(VisitorId.IsValid(value));
    }

    [Fact]
    public void IsValid_IsFalse_ForNull()
    {
        Assert.False(VisitorId.IsValid(null));
    }

    [Fact]
    public void CookieOptions_OverHttp_AreHttpOnlyLaxSessionAndNotSecure()
    {
        CookieOptions options = VisitorId.MakeCookieOptions(false);

        Assert.True(options.HttpOnly);
        Assert.Equal(SameSiteMode.Lax, options.SameSite);
        Assert.Equal("/", options.Path);
        Assert.False(options.Secure);
        // No end date: a session cookie, forgotten when the browser closes.
        Assert.Null(options.Expires);
        Assert.Null(options.MaxAge);
    }

    [Fact]
    public void CookieOptions_OverHttps_AreSecure()
    {
        CookieOptions options = VisitorId.MakeCookieOptions(true);

        Assert.True(options.Secure);
        Assert.True(options.HttpOnly);
    }
}
