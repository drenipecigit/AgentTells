using AgentTells.Shop.RequestLogging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;

namespace AgentTells.Tests;

// Calls the middleware directly, with no HttpClient in between.
// The test client rewrites some headers before sending them (for example it turns
// "sv-SE,sv;q=0.9" into "sv-SE, sv; q=0.9"), so "stored exactly as it came" is proven here.
public class RequestLogMiddlewareTests : IDisposable
{
    private readonly TestDatabase _logDatabase;
    private readonly RequestLogMiddleware _middleware;

    public RequestLogMiddlewareTests()
    {
        _logDatabase = new TestDatabase("requestlog-test-");
        RequestLogDatabase.EnsureCreated(_logDatabase.ConnectionString);
        RequestLogWriter writer = new RequestLogWriter(_logDatabase.ConnectionString);
        _middleware = new RequestLogMiddleware(AnswerWith200, writer, NullLogger<RequestLogMiddleware>.Instance);
    }

    public void Dispose()
    {
        _logDatabase.Dispose();
    }

    // Stands in for the rest of the app.
    private static Task AnswerWith200(HttpContext context)
    {
        context.Response.StatusCode = 200;
        return Task.CompletedTask;
    }

    private static DefaultHttpContext MakeContext()
    {
        DefaultHttpContext context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/";
        return context;
    }

    [Fact]
    public async Task RawHeaders_AreStoredByteForByte()
    {
        DefaultHttpContext context = MakeContext();
        context.Request.Headers["User-Agent"] = "Mozilla/5.0 (Windows NT 10.0; Win64; x64)";
        context.Request.Headers["Referer"] = "http://127.0.0.1/products/1";
        context.Request.Headers["Accept-Language"] = "sv-SE,sv;q=0.9,en;q=0.8";
        context.Request.Headers["Accept"] = "text/html,application/xhtml+xml,*/*;q=0.8";
        context.Request.Headers["Sec-Fetch-Mode"] = "navigate";
        context.Request.Headers["Sec-Fetch-Dest"] = "document";

        await _middleware.InvokeAsync(context);

        RequestLogEntry row = RequestLogReader.ReadAll(_logDatabase.ConnectionString)[0];
        Assert.Equal("Mozilla/5.0 (Windows NT 10.0; Win64; x64)", row.UserAgent);
        Assert.Equal("http://127.0.0.1/products/1", row.Referer);
        Assert.Equal("sv-SE,sv;q=0.9,en;q=0.8", row.AcceptLanguage);
        Assert.Equal("text/html,application/xhtml+xml,*/*;q=0.8", row.Accept);
        Assert.Equal("navigate", row.SecFetchMode);
        Assert.Equal("document", row.SecFetchDest);
    }

    // A header that came as two separate values is stored as one text, joined with ",".
    [Fact]
    public async Task HeaderWithTwoValues_IsJoinedWithComma()
    {
        DefaultHttpContext context = MakeContext();
        context.Request.Headers["Accept"] = new StringValues(new string[] { "text/html", "text/css" });

        await _middleware.InvokeAsync(context);

        RequestLogEntry row = RequestLogReader.ReadAll(_logDatabase.ConnectionString)[0];
        Assert.Equal("text/html,text/css", row.Accept);
    }

    // A header that was sent but is empty stays "" (not NULL), so it differs from "not sent".
    [Fact]
    public async Task EmptyHeader_IsStoredAsEmptyText_NotNull()
    {
        DefaultHttpContext context = MakeContext();
        context.Request.Headers["Referer"] = "";

        await _middleware.InvokeAsync(context);

        RequestLogEntry row = RequestLogReader.ReadAll(_logDatabase.ConnectionString)[0];
        Assert.Equal("", row.Referer);
        Assert.Null(row.UserAgent);
    }

    [Fact]
    public async Task ClientIp_IsStored_WhenKnown()
    {
        DefaultHttpContext context = MakeContext();
        context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");

        await _middleware.InvokeAsync(context);

        Assert.Equal("127.0.0.1", RequestLogReader.ReadAll(_logDatabase.ConnectionString)[0].ClientIp);
    }

    [Fact]
    public async Task ClientIp_IsNull_WhenUnknown()
    {
        DefaultHttpContext context = MakeContext();

        await _middleware.InvokeAsync(context);

        Assert.Null(RequestLogReader.ReadAll(_logDatabase.ConnectionString)[0].ClientIp);
    }
}
