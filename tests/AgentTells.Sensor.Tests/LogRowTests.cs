namespace AgentTells.Sensor.Tests;

public class LogRowTests
{
    [Fact]
    public void NewRow_NotNullTextFields_StartEmpty()
    {
        LogRow row = new LogRow();

        Assert.Equal("", row.TimeUtc);
        Assert.Equal("", row.Method);
        Assert.Equal("", row.Path);
    }

    [Fact]
    public void NewRow_NumberFields_StartZero()
    {
        LogRow row = new LogRow();

        Assert.Equal(0, row.Id);
        Assert.Equal(0, row.StatusCode);
        Assert.Equal(0.0, row.DurationMs);
    }

    [Fact]
    public void NewRow_NullableFields_StartNull()
    {
        LogRow row = new LogRow();

        Assert.Null(row.ClientIp);
        Assert.Null(row.UserAgent);
        Assert.Null(row.Referer);
        Assert.Null(row.AcceptLanguage);
        Assert.Null(row.Accept);
        Assert.Null(row.SecFetchMode);
        Assert.Null(row.SecFetchDest);
        Assert.Null(row.VisitorId);
        Assert.Null(row.VisitorCookieSent);
        Assert.Null(row.UserId);
    }

    [Fact]
    public void EmptyUserAgent_StaysEmpty_AndIsNotNull()
    {
        LogRow row = new LogRow();
        row.UserAgent = "";

        Assert.NotNull(row.UserAgent);
        Assert.Equal("", row.UserAgent);
    }

    [Fact]
    public void EmptySecFetchDest_StaysEmpty_AndIsNotNull()
    {
        LogRow row = new LogRow();
        row.SecFetchDest = "";

        Assert.NotNull(row.SecFetchDest);
        Assert.Equal("", row.SecFetchDest);
    }

    [Fact]
    public void AllFields_KeepWhatIsSet()
    {
        LogRow row = new LogRow();
        row.Id = 7;
        row.TimeUtc = "2026-11-23T14:05:09.123Z";
        row.Method = "GET";
        row.Path = "/css/site.css";
        row.StatusCode = 200;
        row.DurationMs = 3.42;
        row.ClientIp = "127.0.0.1";
        row.UserAgent = "test-agent";
        row.Referer = "http://127.0.0.1:5000/";
        row.AcceptLanguage = "sv-SE";
        row.Accept = "text/css";
        row.SecFetchMode = "no-cors";
        row.SecFetchDest = "style";
        row.VisitorId = "0123456789abcdef0123456789abcdef";
        row.VisitorCookieSent = true;
        row.UserId = "1";

        Assert.Equal(7, row.Id);
        Assert.Equal("2026-11-23T14:05:09.123Z", row.TimeUtc);
        Assert.Equal("GET", row.Method);
        Assert.Equal("/css/site.css", row.Path);
        Assert.Equal(200, row.StatusCode);
        Assert.Equal(3.42, row.DurationMs);
        Assert.Equal("127.0.0.1", row.ClientIp);
        Assert.Equal("test-agent", row.UserAgent);
        Assert.Equal("http://127.0.0.1:5000/", row.Referer);
        Assert.Equal("sv-SE", row.AcceptLanguage);
        Assert.Equal("text/css", row.Accept);
        Assert.Equal("no-cors", row.SecFetchMode);
        Assert.Equal("style", row.SecFetchDest);
        Assert.Equal("0123456789abcdef0123456789abcdef", row.VisitorId);
        Assert.True(row.VisitorCookieSent);
        Assert.Equal("1", row.UserId);
    }
}
