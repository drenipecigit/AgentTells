using AgentTells.Shop.Data;

namespace AgentTells.Tests;

public class PriceFormatterTests
{
    [Fact]
    public void Format_ShowsKronorAndTwoDecimals()
    {
        Assert.Equal("129.00 SEK", PriceFormatter.Format(12900));
    }

    [Fact]
    public void Format_ShowsCents()
    {
        Assert.Equal("19.99 SEK", PriceFormatter.Format(1999));
    }

    [Fact]
    public void Format_PadsSmallCentsWithAZero()
    {
        Assert.Equal("0.05 SEK", PriceFormatter.Format(5));
    }

    [Fact]
    public void Format_ShowsZero()
    {
        Assert.Equal("0.00 SEK", PriceFormatter.Format(0));
    }
}
