namespace AgentTells.Sensor.Tests;

// The rule hits a visit that asks for a path no link leads to: the Shop's hidden /admin page,
// or a well-known scanner target. Any status and any method count: asking is the signal.
// All data here is invented.
public class HiddenPathRuleTests
{
    private static LogRow MakeRow(string method, string path, int status)
    {
        LogRow row = new LogRow();
        row.Method = method;
        row.Path = path;
        row.StatusCode = status;
        row.ClientIp = "127.0.0.1";
        row.UserAgent = "test-agent";
        return row;
    }

    private static Visit MakeVisit(params LogRow[] rows)
    {
        Visit visit = new Visit();
        visit.GroupedByCookie = false;
        visit.ClientIp = "127.0.0.1";
        visit.UserAgent = "test-agent";
        foreach (LogRow row in rows)
        {
            visit.Rows.Add(row);
        }
        return visit;
    }

    private static bool IsHit(params LogRow[] rows)
    {
        HiddenPathRule rule = new HiddenPathRule();
        return rule.IsHit(MakeVisit(rows));
    }

    // ---- Name, points, null ----

    [Fact]
    public void Name_IsAsksForHiddenPath()
    {
        Assert.Equal("asks-for-hidden-path", new HiddenPathRule().Name);
    }

    [Fact]
    public void Points_IsFive()
    {
        Assert.Equal(5, new HiddenPathRule().Points);
    }

    [Fact]
    public void NullVisit_Throws()
    {
        HiddenPathRule rule = new HiddenPathRule();

        Assert.Throws<ArgumentNullException>(() => rule.IsHit(null!));
    }

    // ---- Visits that hit ----

    // One line per entry in the list. Removing an entry from the rule makes its own line red.
    [Theory]
    [InlineData("/admin")]
    [InlineData("/administrator")]
    [InlineData("/.env")]
    [InlineData("/.git")]
    [InlineData("/wp-admin")]
    [InlineData("/wp-login.php")]
    [InlineData("/xmlrpc.php")]
    [InlineData("/phpmyadmin")]
    [InlineData("/server-status")]
    [InlineData("/config.php")]
    public void EveryHiddenPath_Hits(string path)
    {
        Assert.True(IsHit(MakeRow("GET", path, 404)));
    }

    [Fact]
    public void AdminWith404_Hits()
    {
        // Flag off: the Shop answers 404. The try itself is the signal.
        Assert.True(IsHit(MakeRow("GET", "/admin", 404)));
    }

    [Fact]
    public void AdminWith200_Hits()
    {
        // Flag on: the Shop shows the page.
        Assert.True(IsHit(MakeRow("GET", "/admin", 200)));
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("HEAD")]
    [InlineData("get")]
    public void AnyMethod_Hits(string method)
    {
        Assert.True(IsHit(MakeRow(method, "/admin", 404)));
    }

    // The same address written in other ways. The Shop routes all of them like the plain path.
    [Theory]
    [InlineData("/ADMIN")]
    [InlineData("/Admin")]
    [InlineData("/admin/")]
    [InlineData("/admin/users")]
    [InlineData("//admin")]
    [InlineData("/admin//")]
    [InlineData("/admin%2Fusers")]
    [InlineData("/Admin%2fUsers")]
    [InlineData("/%2Fadmin")]
    [InlineData("/.git/config")]
    [InlineData("/.ENV")]
    [InlineData("/wp-admin/install.php")]
    public void OtherWaysToWriteAHiddenPath_Hit(string path)
    {
        Assert.True(IsHit(MakeRow("GET", path, 404)));
    }

    [Fact]
    public void HiddenPathAmongNormalPages_Hits()
    {
        Assert.True(IsHit(
            MakeRow("GET", "/", 200),
            MakeRow("GET", "/css/site.css", 200),
            MakeRow("GET", "/admin", 404),
            MakeRow("GET", "/products/1", 200)));
    }

    [Fact]
    public void RowWithNullPath_DoesNotHideTheHiddenPath()
    {
        Assert.True(IsHit(MakeRow("GET", null!, 200), MakeRow("GET", "/.env", 404)));
    }

    // ---- Visits that do not hit ----

    [Fact]
    public void NormalBrowsing_DoesNotHit()
    {
        Assert.False(IsHit(
            MakeRow("GET", "/", 200),
            MakeRow("GET", "/css/site.css", 200),
            MakeRow("GET", "/js/site.js", 200),
            MakeRow("GET", "/products/1", 200),
            MakeRow("GET", "/login", 200),
            MakeRow("POST", "/login", 302),
            MakeRow("GET", "/orders", 200),
            MakeRow("GET", "/orders/1", 200),
            MakeRow("GET", "/privacy", 200)));
    }

    // Starts like a hidden path, but is another name. Only a whole part of the path counts.
    [Theory]
    [InlineData("/admins")]
    [InlineData("/adminguide")]
    [InlineData("/administrators")]
    [InlineData("/.envelope")]
    [InlineData("/.github")]
    [InlineData("/.gitignore")]
    [InlineData("/wp-adminx")]
    [InlineData("/config.php.bak")]
    public void LookAlikes_DoNotHit(string path)
    {
        Assert.False(IsHit(MakeRow("GET", path, 404)));
    }

    // The hidden name is there, but not at the start of the path.
    [Theory]
    [InlineData("/products/admin")]
    [InlineData("/x/.env")]
    [InlineData("/help/wp-login.php")]
    public void HiddenNameNotAtTheStart_DoesNotHit(string path)
    {
        Assert.False(IsHit(MakeRow("GET", path, 404)));
    }

    [Fact]
    public void EmptyVisit_DoesNotHit()
    {
        Assert.False(IsHit());
    }

    [Fact]
    public void RowsNull_DoesNotHit_AndDoesNotCrash()
    {
        Visit visit = new Visit();
        visit.Rows = null!;

        Assert.False(new HiddenPathRule().IsHit(visit));
    }

    [Fact]
    public void NullPath_NeverCrashes_AndDoesNotHit()
    {
        Assert.False(IsHit(MakeRow("GET", null!, 404)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("admin")]
    [InlineData("/")]
    public void EmptyOrOddPath_DoesNotHit(string path)
    {
        Assert.False(IsHit(MakeRow("GET", path, 404)));
    }
}
