namespace AgentTells.Sensor.Tests;

public class VisitGrouperTests
{
    private const string IdA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string IdB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
    private const string IdC = "cccccccccccccccccccccccccccccccc";

    // A hand-made row. Only the fields the grouper looks at are set; Id tells the rows apart.
    private static LogRow MakeRow(long id, bool? cookieSent, string? visitorId, string? ip, string? userAgent)
    {
        LogRow row = new LogRow();
        row.Id = id;
        row.Method = "GET";
        row.Path = "/";
        row.StatusCode = 200;
        row.VisitorCookieSent = cookieSent;
        row.VisitorId = visitorId;
        row.ClientIp = ip;
        row.UserAgent = userAgent;
        return row;
    }

    private static List<long> RowIds(Visit visit)
    {
        List<long> ids = new List<long>();
        foreach (LogRow row in visit.Rows)
        {
            ids.Add(row.Id);
        }
        return ids;
    }

    // ---- basics ----

    [Fact]
    public void EmptyList_GivesNoVisits()
    {
        List<Visit> visits = VisitGrouper.Group(new List<LogRow>());

        Assert.Empty(visits);
    }

    [Fact]
    public void NullList_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => VisitGrouper.Group(null!));
    }

    // ---- rows with the cookie ----

    [Fact]
    public void ThreeCookieRows_SameId_GiveOneCookieVisit_InInputOrder()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(2, true, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(3, true, IdA, "127.0.0.1", "browser"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Single(visits);
        Assert.True(visits[0].GroupedByCookie);
        Assert.Equal(IdA, visits[0].VisitorId);
        Assert.Null(visits[0].ClientIp);
        Assert.Null(visits[0].UserAgent);
        Assert.Equal(new List<long> { 1, 2, 3 }, RowIds(visits[0]));
    }

    [Fact]
    public void TwoIds_Interleaved_GiveTwoVisits_InFirstSeenOrder()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(2, true, IdB, "127.0.0.1", "browser"));
        rows.Add(MakeRow(3, true, IdA, "127.0.0.1", "browser"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Equal(2, visits.Count);
        Assert.Equal(IdA, visits[0].VisitorId);
        Assert.Equal(new List<long> { 1, 3 }, RowIds(visits[0]));
        Assert.Equal(IdB, visits[1].VisitorId);
        Assert.Equal(new List<long> { 2 }, RowIds(visits[1]));
    }

    [Fact]
    public void SameId_DifferentIpAndUserAgent_StillOneVisit()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(2, true, IdA, "10.0.0.2", "browser"));
        rows.Add(MakeRow(3, true, IdA, "127.0.0.1", "other"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Single(visits);
        Assert.Equal(new List<long> { 1, 2, 3 }, RowIds(visits[0]));
    }

    // ---- rows without the cookie: grouped on IP + User-Agent ----

    [Fact]
    public void Curl_ThreeRowsWithoutCookie_NewIdEachTime_GiveOneClientVisit()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, "127.0.0.1", "curl/8.0"));
        rows.Add(MakeRow(2, false, IdB, "127.0.0.1", "curl/8.0"));
        rows.Add(MakeRow(3, false, IdC, "127.0.0.1", "curl/8.0"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Single(visits);
        Assert.False(visits[0].GroupedByCookie);
        Assert.Null(visits[0].VisitorId);
        Assert.Equal("127.0.0.1", visits[0].ClientIp);
        Assert.Equal("curl/8.0", visits[0].UserAgent);
        Assert.Equal(new List<long> { 1, 2, 3 }, RowIds(visits[0]));
    }

    [Fact]
    public void NoCookie_SameIp_DifferentUserAgent_GiveTwoVisits()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, "127.0.0.1", "agent-one"));
        rows.Add(MakeRow(2, false, IdB, "127.0.0.1", "agent-two"));

        Assert.Equal(2, VisitGrouper.Group(rows).Count);
    }

    [Fact]
    public void NoCookie_SameUserAgent_DifferentIp_GiveTwoVisits()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, "127.0.0.1", "agent"));
        rows.Add(MakeRow(2, false, IdB, "127.0.0.2", "agent"));

        Assert.Equal(2, VisitGrouper.Group(rows).Count);
    }

    [Fact]
    public void NoCookie_UserAgentNull_AndUserAgentEmpty_GiveTwoVisits()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, "127.0.0.1", null));
        rows.Add(MakeRow(2, false, IdB, "127.0.0.1", ""));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Equal(2, visits.Count);
        Assert.Null(visits[0].UserAgent);
        Assert.Equal("", visits[1].UserAgent);
    }

    [Fact]
    public void NoCookie_IpNull_AndIpEmpty_GiveTwoVisits()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, null, "agent"));
        rows.Add(MakeRow(2, false, IdB, "", "agent"));

        Assert.Equal(2, VisitGrouper.Group(rows).Count);
    }

    [Fact]
    public void NoCookie_TwoRowsWithUserAgentNull_SameIp_GiveOneVisit()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, "127.0.0.1", null));
        rows.Add(MakeRow(2, false, IdB, "127.0.0.1", null));

        Assert.Single(VisitGrouper.Group(rows));
    }

    [Fact]
    public void NoCookie_UserAgentDiffersOnlyInCase_GiveTwoVisits()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, "127.0.0.1", "curl"));
        rows.Add(MakeRow(2, false, IdB, "127.0.0.1", "Curl"));

        Assert.Equal(2, VisitGrouper.Group(rows).Count);
    }

    [Fact]
    public void CookieSentNull_IsGroupedOnIpAndUserAgent()
    {
        // null = the logging system has no visitor cookie at all.
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, null, null, "127.0.0.1", "agent"));
        rows.Add(MakeRow(2, null, null, "127.0.0.1", "agent"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Single(visits);
        Assert.False(visits[0].GroupedByCookie);
    }

    [Fact]
    public void CookieSentTrue_ButNoId_IsGroupedOnIpAndUserAgent()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, null, "127.0.0.1", "agent"));
        rows.Add(MakeRow(2, true, "", "127.0.0.1", "agent"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Single(visits);
        Assert.False(visits[0].GroupedByCookie);
        Assert.Null(visits[0].VisitorId);
    }

    [Fact]
    public void CookieRow_AndNoCookieRow_SameIpAndUserAgent_NeverMix()
    {
        // Row 2's id never comes back, so it is a client row. Row 1 is a cookie row. Keys never mix.
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, IdA, "127.0.0.1", "agent"));
        rows.Add(MakeRow(2, false, IdB, "127.0.0.1", "agent"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Equal(2, visits.Count);
        Assert.True(visits[0].GroupedByCookie);
        Assert.False(visits[1].GroupedByCookie);
    }

    [Fact]
    public void NoCookieRowFirst_ThenCookieRow_SameIpAndUserAgent_NeverMix()
    {
        // Same as above, the other order: the cookie row must not join the client visit that already exists.
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdB, "127.0.0.1", "agent"));
        rows.Add(MakeRow(2, true, IdA, "127.0.0.1", "agent"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Equal(2, visits.Count);
        Assert.False(visits[0].GroupedByCookie);
        Assert.True(visits[1].GroupedByCookie);
    }

    [Fact]
    public void IpAndUserAgent_AreNeverGluedTogether()
    {
        // "a|b" + "c" and "a" + "b|c" would look the same if the two were joined with "|".
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, "a|b", "c"));
        rows.Add(MakeRow(2, false, IdB, "a", "b|c"));

        Assert.Equal(2, VisitGrouper.Group(rows).Count);
    }

    // ---- the first request from a browser (alternative B) ----

    [Fact]
    public void FirstRequestWithoutCookie_JoinsTheVisit_WhenItsIdComesBack()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(2, true, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(3, true, IdA, "127.0.0.1", "browser"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Single(visits);
        Assert.True(visits[0].GroupedByCookie);
        Assert.Equal(IdA, visits[0].VisitorId);
        Assert.Equal(new List<long> { 1, 2, 3 }, RowIds(visits[0]));
    }

    [Fact]
    public void RowWithoutCookie_LaterInTheList_StillJoins()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(2, false, IdA, "127.0.0.1", "browser"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Single(visits);
        Assert.Equal(new List<long> { 1, 2 }, RowIds(visits[0]));
    }

    [Fact]
    public void CookieSentNull_WithAnIdThatComesBack_AlsoJoins()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, null, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(2, true, IdA, "127.0.0.1", "browser"));

        Assert.Single(VisitGrouper.Group(rows));
    }

    [Fact]
    public void RowWithoutCookie_WhoseIdNeverComesBack_StaysAClientVisit()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(2, false, IdB, "127.0.0.1", "curl"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Equal(2, visits.Count);
        Assert.False(visits[1].GroupedByCookie);
        Assert.Equal("curl", visits[1].UserAgent);
    }

    [Fact]
    public void RowWithoutCookie_WithIdA_DoesNotJoinTheVisitOfIdB()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, IdB, "127.0.0.1", "browser"));
        rows.Add(MakeRow(2, false, IdA, "127.0.0.1", "browser"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Equal(2, visits.Count);
        Assert.Equal(IdB, visits[0].VisitorId);
        Assert.False(visits[1].GroupedByCookie);
    }

    [Fact]
    public void RowWithoutCookie_AndWithoutId_StaysAClientVisit()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, IdA, "127.0.0.1", "browser"));
        rows.Add(MakeRow(2, false, null, "127.0.0.1", "browser"));
        rows.Add(MakeRow(3, false, "", "127.0.0.1", "browser"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Equal(2, visits.Count);
        Assert.True(visits[0].GroupedByCookie);
        Assert.False(visits[1].GroupedByCookie);
        Assert.Equal(new List<long> { 2, 3 }, RowIds(visits[1]));
    }

    [Fact]
    public void RowWithoutCookie_JoinsByIdEvenWithOtherIpAndUserAgent()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, false, IdA, "10.0.0.2", "first"));
        rows.Add(MakeRow(2, true, IdA, "127.0.0.1", "browser"));

        Assert.Single(VisitGrouper.Group(rows));
    }

    // ---- what the grouper cannot see ----

    [Fact]
    public void ForgedIds_ThreeMadeUpIds_GiveThreeCookieVisits()
    {
        // The Shop accepts any 32-char lowercase hex value, so a client can make up a new id
        // for every request. The grouper cannot tell a forged id from a real one.
        List<LogRow> rows = new List<LogRow>();
        rows.Add(MakeRow(1, true, IdA, "127.0.0.1", "agent"));
        rows.Add(MakeRow(2, true, IdB, "127.0.0.1", "agent"));
        rows.Add(MakeRow(3, true, IdC, "127.0.0.1", "agent"));

        List<Visit> visits = VisitGrouper.Group(rows);

        Assert.Equal(3, visits.Count);
        Assert.True(visits[0].GroupedByCookie);
        Assert.True(visits[1].GroupedByCookie);
        Assert.True(visits[2].GroupedByCookie);
    }
}
