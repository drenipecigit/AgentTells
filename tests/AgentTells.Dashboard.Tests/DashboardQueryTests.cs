using AgentTells.Sensor;

namespace AgentTells.Dashboard.Tests;

// The allow lists for the page's choices. Only exact values pass; everything else gives the default.
public class DashboardQueryTests
{
    [Theory]
    [InlineData("5", 5)]
    [InlineData("6", 6)]
    [InlineData("8", 8)]
    [InlineData("10", 10)]
    public void ReadThreshold_TheFourChoices(string text, int expected)
    {
        Assert.Equal(expected, DashboardQuery.ReadThreshold(text));
    }

    // Numbers are never parsed: "06" or " 6" are not 6, and 7 is not on the list.
    [Theory]
    [InlineData("7")]
    [InlineData("06")]
    [InlineData(" 6")]
    [InlineData("6 ")]
    [InlineData("+6")]
    // "08" and "+8" are 8 to a number parser, but not on the list: they must give the default, not 8.
    // ("06" and "+6" alone can not show that, because a parser reads them as 6, the default anyway.)
    [InlineData("08")]
    [InlineData("+8")]
    [InlineData("-1")]
    [InlineData("6.0")]
    [InlineData("999999999999")]
    [InlineData("<script>")]
    [InlineData("zzqq<b>")]
    [InlineData("")]
    [InlineData(null)]
    public void ReadThreshold_AnythingElse_IsTheSensorsThreshold(string? text)
    {
        Assert.Equal(Suspicion.FromScore, DashboardQuery.ReadThreshold(text));
    }

    [Theory]
    [InlineData("alla", "alla")]
    [InlineData("misstankta", "misstankta")]
    [InlineData("normala", "normala")]
    [InlineData("MISSTANKTA", "alla")]
    [InlineData("Normala", "alla")]
    [InlineData(" misstankta", "alla")]
    [InlineData("zzqq<b>", "alla")]
    [InlineData("", "alla")]
    [InlineData(null, "alla")]
    public void ReadFilter_OnlyTheThreeWords(string? text, string expected)
    {
        Assert.Equal(expected, DashboardQuery.ReadFilter(text));
    }

    [Theory]
    [InlineData("1", true)]
    [InlineData("true", false)]
    [InlineData("on", false)]
    [InlineData("01", false)]
    [InlineData("1 ", false)]
    [InlineData("0", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ReadLive_OnlyOne(string? text, bool expected)
    {
        Assert.Equal(expected, DashboardQuery.ReadLive(text));
    }

    [Theory]
    [InlineData("alla", 0, true)]
    [InlineData("alla", 22, true)]
    [InlineData("misstankta", 6, true)]
    [InlineData("misstankta", 5, false)]
    [InlineData("normala", 5, true)]
    [InlineData("normala", 6, false)]
    public void Shows_FollowsIsSuspicious_AtThreshold6(string filter, int score, bool expected)
    {
        Assert.Equal(expected, DashboardQuery.Shows(filter, score, 6));
    }

    [Fact]
    public void Shows_FollowsTheThresholdItIsGiven()
    {
        Assert.False(DashboardQuery.Shows("misstankta", 8, 10));
        Assert.True(DashboardQuery.Shows("normala", 8, 10));
    }

    [Fact]
    public void Link_IsBuiltFromTheChosenValues()
    {
        Assert.Equal("/?grans=8&visa=alla", DashboardQuery.Link(8, "alla", false));
        Assert.Equal("/?grans=10&visa=misstankta&live=1", DashboardQuery.Link(10, "misstankta", true));
    }

    [Fact]
    public void Thresholds_AreTheFourChoices_InOrder()
    {
        Assert.Equal(new List<int> { 5, 6, 8, 10 }, DashboardQuery.Thresholds());
    }

    [Fact]
    public void LinkClass_MarksTheActiveChoice()
    {
        Assert.Equal("val aktiv", DashboardQuery.LinkClass(true));
        Assert.Equal("val", DashboardQuery.LinkClass(false));
    }
}
