namespace AgentTells.Dashboard.Tests;

// The fixed severity scale (decision F-4): Info 0, Low 1-2, Medium 3-5, High 6-9, Critical 10+.
public class SeverityTests
{
    [Theory]
    [InlineData(0, SeverityLevel.Info)]
    [InlineData(1, SeverityLevel.Low)]
    [InlineData(2, SeverityLevel.Low)]
    [InlineData(3, SeverityLevel.Medium)]
    [InlineData(5, SeverityLevel.Medium)]
    [InlineData(6, SeverityLevel.High)]
    [InlineData(9, SeverityLevel.High)]
    [InlineData(10, SeverityLevel.Critical)]
    [InlineData(22, SeverityLevel.Critical)]
    public void FromScore_FollowsTheFixedScale(int score, SeverityLevel expected)
    {
        Assert.Equal(expected, Severity.FromScore(score));
    }

    // The calibrated visits from task 3.15.
    [Theory]
    [InlineData(0, SeverityLevel.Info)]
    [InlineData(5, SeverityLevel.Medium)]
    [InlineData(6, SeverityLevel.High)]
    [InlineData(8, SeverityLevel.High)]
    [InlineData(13, SeverityLevel.Critical)]
    public void FromScore_TheCalibratedVisits(int score, SeverityLevel expected)
    {
        Assert.Equal(expected, Severity.FromScore(score));
    }

    [Theory]
    [InlineData(SeverityLevel.Info, "info")]
    [InlineData(SeverityLevel.Low, "lag")]
    [InlineData(SeverityLevel.Medium, "medel")]
    [InlineData(SeverityLevel.High, "hog")]
    [InlineData(SeverityLevel.Critical, "kritisk")]
    public void ClassName_IsInTheStylesheet(SeverityLevel level, string expected)
    {
        Assert.Equal(expected, Severity.ClassName(level));

        string css = File.ReadAllText(Path.Combine(RepoPaths.FindDashboardFolder(), "wwwroot", "css", "dashboard.css"));
        Assert.Contains(".allvarlighet." + expected + " {", css);
    }
}
