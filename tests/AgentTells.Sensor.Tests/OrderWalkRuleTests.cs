namespace AgentTells.Sensor.Tests;

// The rule hits a visit that walks order ids: /orders/1, /orders/2, /orders/3 ... That is how an IDOR is found.
// Hit = 5 or more different ids, or 3 ids in a row (N, N+1, N+2). Any status and any method count.
// All data here is invented.
public class OrderWalkRuleTests
{
    private static LogRow MakeRow(string path, int status)
    {
        LogRow row = new LogRow();
        row.Method = "GET";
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

    // One row per path, all with status 200.
    private static bool IsHitForPaths(params string[] paths)
    {
        Visit visit = MakeVisit();
        foreach (string path in paths)
        {
            visit.Rows.Add(MakeRow(path, 200));
        }
        OrderWalkRule rule = new OrderWalkRule();
        return rule.IsHit(visit);
    }

    // ---- Name, points, limits, null ----

    [Fact]
    public void Name_IsWalksOrderIds()
    {
        Assert.Equal("walks-order-ids", new OrderWalkRule().Name);
    }

    [Fact]
    public void Points_IsSix()
    {
        // 6, not 5 (calibration 3.11): walking other people's order ids weighs more than typing /admin once.
        Assert.Equal(6, new OrderWalkRule().Points);
        Assert.Equal(6, OrderWalkRule.PointsWhenHit);
    }

    [Fact]
    public void Limits_AreFiveDistinctAndThreeInARow()
    {
        Assert.Equal(5, OrderWalkRule.DistinctLimit);
        Assert.Equal(3, OrderWalkRule.InARowLimit);
    }

    [Fact]
    public void NullVisit_Throws()
    {
        OrderWalkRule rule = new OrderWalkRule();

        Assert.Throws<ArgumentNullException>(() => rule.IsHit(null!));
    }

    // ---- Visits that hit ----

    [Fact]
    public void ThreeInARow_Hits()
    {
        Assert.True(IsHitForPaths("/orders/1", "/orders/2", "/orders/3"));
    }

    [Fact]
    public void ThreeInARow_OutOfRowOrder_Hits()
    {
        // The ids are a set: the order in the log does not matter.
        Assert.True(IsHitForPaths("/orders/3", "/orders/1", "/orders/2"));
    }

    [Fact]
    public void ThreeInARow_NotAtTheStart_Hits()
    {
        Assert.True(IsHitForPaths("/orders/10", "/orders/20", "/orders/21", "/orders/22"));
    }

    [Fact]
    public void FiveDistinct_SteppingByTwo_Hits()
    {
        Assert.True(IsHitForPaths("/orders/1", "/orders/3", "/orders/5", "/orders/7", "/orders/9"));
    }

    [Fact]
    public void FiveDistinct_FarApart_Hits()
    {
        Assert.True(IsHitForPaths("/orders/4", "/orders/40", "/orders/400", "/orders/4000", "/orders/40000"));
    }

    [Fact]
    public void Walk_WithFailedTries_Hits()
    {
        // With the lab flag off, someone else's order is 404. The try still counts.
        OrderWalkRule rule = new OrderWalkRule();
        Visit visit = MakeVisit(MakeRow("/orders/1", 200), MakeRow("/orders/2", 404), MakeRow("/orders/3", 302));

        Assert.True(rule.IsHit(visit));
    }

    [Fact]
    public void Walk_WithOtherMethod_Hits()
    {
        OrderWalkRule rule = new OrderWalkRule();
        LogRow post = MakeRow("/orders/2", 405);
        post.Method = "POST";
        Visit visit = MakeVisit(MakeRow("/orders/1", 200), post, MakeRow("/orders/3", 200));

        Assert.True(rule.IsHit(visit));
    }

    [Fact]
    public void Walk_AmongNormalPages_Hits()
    {
        Assert.True(IsHitForPaths("/", "/orders", "/orders/1", "/products/1", "/orders/2", "/css/site.css", "/orders/3"));
    }

    [Theory]
    [InlineData("/ORDERS/2")]
    [InlineData("/orders/2/")]
    [InlineData("//orders/2")]
    [InlineData("/orders%2F2")]
    [InlineData("/orders/02")]
    [InlineData("/orders/002")]
    public void PathVariants_AreTheSameId(string middle)
    {
        Assert.True(IsHitForPaths("/orders/1", middle, "/orders/3"));
    }

    [Fact]
    public void ThreeInARow_AtTheTopOfInt_Hits_AndNeverThrows()
    {
        Assert.True(IsHitForPaths("/orders/2147483645", "/orders/2147483646", "/orders/2147483647"));
    }

    // ---- Protection tests: visits that must NOT hit ----

    [Fact]
    public void TwoAtTheTopOfInt_DoesNotHit_AndNeverThrows()
    {
        // "N + 1" for the last id must never overflow and wrap around to a negative number.
        Assert.False(IsHitForPaths("/orders/2147483646", "/orders/2147483647"));
    }

    [Fact]
    public void CustomerOneOwnOrders_DoesNotHit()
    {
        // Seed: customer 1 owns 1, 3 and 5. Opening all of them is normal use.
        Assert.False(IsHitForPaths("/orders", "/orders/1", "/orders/3", "/orders/5"));
    }

    [Fact]
    public void FourDistinct_NotInARow_DoesNotHit()
    {
        Assert.False(IsHitForPaths("/orders/1", "/orders/3", "/orders/5", "/orders/7"));
    }

    [Fact]
    public void TwoInARow_DoesNotHit()
    {
        Assert.False(IsHitForPaths("/orders/1", "/orders/2", "/orders/5"));
    }

    [Fact]
    public void TwoInARow_PlusANormalPage_DoesNotHit()
    {
        // A page that is not an order must not be read as "order 0" (0, 1, 2 would be three in a row).
        Assert.False(IsHitForPaths("/", "/orders/1", "/orders/2"));
    }

    [Fact]
    public void TwoInARow_PlusANullPath_DoesNotHit()
    {
        OrderWalkRule rule = new OrderWalkRule();
        LogRow nullPath = MakeRow("/", 200);
        nullPath.Path = null!;

        Assert.False(rule.IsHit(MakeVisit(nullPath, MakeRow("/orders/1", 200), MakeRow("/orders/2", 200))));
    }

    [Fact]
    public void SameOrderManyTimes_DoesNotHit()
    {
        // Reloading one order is not a walk: each id counts once.
        Assert.False(IsHitForPaths("/orders/1", "/orders/1", "/orders/1", "/orders/1", "/orders/1"));
    }

    [Fact]
    public void LeadingZeros_AreOneId_DoNotInflateTheCount()
    {
        Assert.False(IsHitForPaths("/orders/1", "/orders/01", "/orders/001", "/orders/0001", "/orders/00001"));
    }

    [Fact]
    public void TrailingSlash_IsOneId_DoesNotInflateTheCount()
    {
        Assert.False(IsHitForPaths("/orders/1", "/orders/1/", "/orders/3", "/orders/3/", "/orders/5"));
    }

    [Theory]
    [InlineData("/orders/-1", "/orders/-2", "/orders/-3")]
    [InlineData("/orders/abc", "/orders/abd", "/orders/abe")]
    [InlineData("/orders/1.5", "/orders/2.5", "/orders/3.5")]
    [InlineData("/orders/1a", "/orders/2a", "/orders/3a")]
    [InlineData("/orders/+1", "/orders/+2", "/orders/+3")]
    [InlineData("/orders/ 1", "/orders/ 2", "/orders/ 3")]
    [InlineData("/orders/1/x", "/orders/2/x", "/orders/3/x")]
    public void NotAnId_IsNotCounted(string first, string second, string third)
    {
        Assert.False(IsHitForPaths(first, second, third));
    }

    [Fact]
    public void TooBigForAnInt_IsNotCounted_AndNeverThrows()
    {
        Assert.False(IsHitForPaths("/orders/99999999999", "/orders/99999999998", "/orders/99999999997",
            "/orders/99999999996", "/orders/99999999995"));
    }

    [Fact]
    public void ListPage_IsNotAnId()
    {
        Assert.False(IsHitForPaths("/orders", "/orders/", "/orders//"));
    }

    [Fact]
    public void OtherPathsWithNumbers_DoNotHit()
    {
        Assert.False(IsHitForPaths("/products/1", "/products/2", "/products/3", "/products/4", "/products/5"));
    }

    [Fact]
    public void OrdersNotAtTheStart_DoesNotHit()
    {
        Assert.False(IsHitForPaths("/x/orders/1", "/x/orders/2", "/x/orders/3"));
    }

    [Fact]
    public void NullPaths_NeverCrash_AndDoNotHit()
    {
        OrderWalkRule rule = new OrderWalkRule();
        LogRow row = MakeRow("/", 200);
        row.Path = null!;

        Assert.False(rule.IsHit(MakeVisit(row, row, row)));
    }

    [Fact]
    public void EmptyPaths_DoNotHit()
    {
        Assert.False(IsHitForPaths("", "", ""));
    }

    [Fact]
    public void EmptyVisit_DoesNotHit()
    {
        Assert.False(IsHitForPaths());
    }

    [Fact]
    public void RowsNull_DoesNotHit()
    {
        OrderWalkRule rule = new OrderWalkRule();
        Visit visit = MakeVisit();
        visit.Rows = null!;

        Assert.False(rule.IsHit(visit));
    }
}
