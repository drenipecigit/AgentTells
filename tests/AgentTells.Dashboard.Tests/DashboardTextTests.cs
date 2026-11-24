using AgentTells.Sensor;

namespace AgentTells.Dashboard.Tests;

// The small text helpers the page uses. Same rules as the visit report's printer.
public class DashboardTextTests
{
    [Fact]
    public void TrueFalseOrNull_ShowsAllThree()
    {
        Assert.Equal("true", DashboardText.TrueFalseOrNull(true));
        Assert.Equal("false", DashboardText.TrueFalseOrNull(false));
        Assert.Equal("null", DashboardText.TrueFalseOrNull(null));
    }

    [Fact]
    public void YesOrNo_ShowsBoth()
    {
        Assert.Equal("yes", DashboardText.YesOrNo(true));
        Assert.Equal("no", DashboardText.YesOrNo(false));
    }

    [Fact]
    public void Numbers_UseInvariantCulture()
    {
        // On a Swedish machine the current culture would write 1,50.
        Assert.Equal("1234567", DashboardText.Number(1234567));
        Assert.Equal("1.50", DashboardText.Duration(1.5));
        Assert.Equal("0.00", DashboardText.Duration(0));
    }

    [Fact]
    public void Show_IsSafeTextShow()
    {
        Assert.Equal("null", DashboardText.Show(null));
        Assert.Equal("\"\"", DashboardText.Show(""));
        Assert.Equal("\"a\\u001Bb\"", DashboardText.Show("a\u001Bb"));
    }

    [Fact]
    public void DescribeGrouping_ByCookie_AndByIpAndUserAgent()
    {
        Visit byCookie = new Visit();
        byCookie.GroupedByCookie = true;
        byCookie.VisitorId = "abc";
        Visit byIp = new Visit();
        byIp.GroupedByCookie = false;
        byIp.ClientIp = "127.0.0.1";
        byIp.UserAgent = null;

        Assert.Equal("cookie, VisitorId=\"abc\"", DashboardText.DescribeGrouping(byCookie));
        Assert.Equal("ClientIp + UserAgent, ClientIp=\"127.0.0.1\" UserAgent=null", DashboardText.DescribeGrouping(byIp));
    }

    [Fact]
    public void DescribeRulesHit_NoneOrAList()
    {
        Assert.Equal("(none)", DashboardText.DescribeRulesHit(new List<string>()));
        Assert.Equal("\"a\", \"b\"", DashboardText.DescribeRulesHit(new List<string> { "a", "b" }));
    }
}
