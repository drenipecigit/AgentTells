using AgentTells.Shop.Security;
using Microsoft.Extensions.Configuration;

namespace AgentTells.Tests;

// The flag is fail closed: only a value that reads as true turns the lab holes on.
public class LabSettingsTests
{
    private static LabSettings ReadFlag(string? value)
    {
        Dictionary<string, string?> settings = new Dictionary<string, string?>();
        if (value != null)
        {
            settings["Shop:EnableVulnerabilities"] = value;
        }
        ConfigurationBuilder builder = new ConfigurationBuilder();
        builder.AddInMemoryCollection(settings);
        return LabSettings.FromConfiguration(builder.Build());
    }

    [Fact]
    public void Missing_IsOff()
    {
        Assert.False(ReadFlag(null).VulnerabilitiesEnabled);
    }

    [Fact]
    public void False_IsOff()
    {
        Assert.False(ReadFlag("false").VulnerabilitiesEnabled);
    }

    [Fact]
    public void True_IsOn()
    {
        Assert.True(ReadFlag("true").VulnerabilitiesEnabled);
    }

    [Fact]
    public void TrueWithCapitalT_IsOn()
    {
        // A JSON true is read by .NET configuration as the text "True".
        Assert.True(ReadFlag("True").VulnerabilitiesEnabled);
    }

    [Fact]
    public void Empty_IsOff()
    {
        Assert.False(ReadFlag("").VulnerabilitiesEnabled);
    }

    [Fact]
    public void Yes_IsOff()
    {
        Assert.False(ReadFlag("yes").VulnerabilitiesEnabled);
    }

    [Fact]
    public void One_IsOff()
    {
        Assert.False(ReadFlag("1").VulnerabilitiesEnabled);
    }

    [Fact]
    public void Typo_IsOff()
    {
        Assert.False(ReadFlag("ture").VulnerabilitiesEnabled);
    }
}
