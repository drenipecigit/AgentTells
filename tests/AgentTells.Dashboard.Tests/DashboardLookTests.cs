namespace AgentTells.Dashboard.Tests;

// Which color class a visit gets. At the sensor's threshold 6: 6 and up red, 3-5 yellow, 0-2 green.
public class DashboardLookTests
{
    [Theory]
    [InlineData(0, "normal")]
    [InlineData(2, "normal")]
    [InlineData(3, "nara")]
    [InlineData(5, "nara")]
    [InlineData(6, "misstankt")]
    [InlineData(22, "misstankt")]
    public void ScoreClass_AtThreshold6(int score, string expected)
    {
        Assert.Equal(expected, DashboardLook.ScoreClass(score, 6));
    }

    [Theory]
    [InlineData(6, "normal")]
    [InlineData(7, "nara")]
    [InlineData(9, "nara")]
    [InlineData(10, "misstankt")]
    public void ScoreClass_FollowsTheThresholdItIsGiven(int score, string expected)
    {
        Assert.Equal(expected, DashboardLook.ScoreClass(score, 10));
    }

    // The one compare against the threshold. At the threshold counts (mutant 148 in report 17).
    [Theory]
    [InlineData(6, 6, true)]
    [InlineData(5, 6, false)]
    [InlineData(10, 10, true)]
    [InlineData(9, 10, false)]
    [InlineData(22, 6, true)]
    [InlineData(0, 0, true)]
    public void IsSuspicious_AtOrAboveTheThreshold(int score, int threshold, bool expected)
    {
        Assert.Equal(expected, DashboardLook.IsSuspicious(score, threshold));
    }

    [Fact]
    public void ClassNames_AreTheOnesTheStylesheetUses()
    {
        Assert.Equal("misstankt", DashboardLook.Suspicious);
        Assert.Equal("nara", DashboardLook.Near);
        Assert.Equal("normal", DashboardLook.Normal);

        string css = File.ReadAllText(Path.Combine(RepoPaths.FindDashboardFolder(), "wwwroot", "css", "dashboard.css"));
        Assert.Contains(".misstankt", css);
        Assert.Contains(".nara", css);
        Assert.Contains(".normal", css);
    }
}
