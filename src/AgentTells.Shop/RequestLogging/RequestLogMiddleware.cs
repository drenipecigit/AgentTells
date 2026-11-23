using System.Diagnostics;
using System.Globalization;
using AgentTells.Shop.Security;

namespace AgentTells.Shop.RequestLogging;

// Writes one row to the request log for every request that reaches the app:
// pages, static files (CSS, JS, images), 404s, redirects and failed logins.
// It is added first in Program.cs, so everything after it passes through here.
//
// It never logs the query string, form content, the request body or any cookie value,
// except the visitor id that this middleware made itself.
public class RequestLogMiddleware
{
    // Values from the client can be any length. We keep at most this many characters.
    public const int MaxTextLength = 2000;

    private readonly RequestDelegate _next;
    private readonly RequestLogWriter _writer;
    private readonly ILogger<RequestLogMiddleware> _logger;

    public RequestLogMiddleware(RequestDelegate next, RequestLogWriter writer, ILogger<RequestLogMiddleware> logger)
    {
        _next = next;
        _writer = writer;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Taken when the request starts. "Z" means UTC.
        string timeUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);
        Stopwatch stopwatch = Stopwatch.StartNew();

        // The visitor cookie. Only the value of this ONE cookie is read; no other cookie is touched.
        string? cookieValue = context.Request.Cookies[VisitorId.CookieName];
        bool cookieSent = false;
        string visitorId = "";
        if (cookieValue != null && VisitorId.IsValid(cookieValue))
        {
            cookieSent = true;
            visitorId = cookieValue;
        }

        // Missing or invalid: make a new id and set the cookie. This must happen before _next,
        // because the headers are sent as soon as the app starts writing the answer.
        if (!cookieSent)
        {
            visitorId = VisitorId.CreateNew();
            CookieOptions options = VisitorId.MakeCookieOptions(context.Request.IsHttps);
            context.Response.Cookies.Append(VisitorId.CookieName, visitorId, options);
        }

        // Let the rest of the app answer the request first, so we know the real status code
        // and who is logged in (UseAuthentication runs further in).
        await _next(context);

        RequestLogEntry entry = new RequestLogEntry();
        entry.TimeUtc = timeUtc;
        entry.Method = Shorten(context.Request.Method);
        entry.Path = Shorten(context.Request.Path.Value);
        entry.StatusCode = context.Response.StatusCode;
        entry.DurationMs = stopwatch.Elapsed.TotalMilliseconds;
        entry.ClientIp = GetClientIp(context);
        entry.UserAgent = GetHeader(context, "User-Agent");
        entry.Referer = GetHeader(context, "Referer");
        entry.AcceptLanguage = GetHeader(context, "Accept-Language");
        entry.Accept = GetHeader(context, "Accept");
        entry.SecFetchMode = GetHeader(context, "Sec-Fetch-Mode");
        entry.SecFetchDest = GetHeader(context, "Sec-Fetch-Dest");
        entry.VisitorId = visitorId;
        entry.VisitorCookieSent = cookieSent;
        entry.UserId = GetUserId(context);

        // The log must never break the shop: if writing fails, the visitor still gets the answer,
        // and the error goes to the console log. Only the write is inside the try, never _next,
        // so errors from the app itself are not hidden here.
        try
        {
            _writer.Write(entry);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Could not write the request log. The request was still answered.");
        }
    }

    // null when the header was not sent at all. Otherwise the text exactly as it came (cut to the max length).
    private static string? GetHeader(HttpContext context, string headerName)
    {
        if (!context.Request.Headers.ContainsKey(headerName))
        {
            return null;
        }

        string value = context.Request.Headers[headerName].ToString();
        return Shorten(value);
    }

    private static string? GetClientIp(HttpContext context)
    {
        if (context.Connection.RemoteIpAddress == null)
        {
            return null;
        }
        return context.Connection.RemoteIpAddress.ToString();
    }

    private static string? GetUserId(HttpContext context)
    {
        int? customerId = CustomerClaims.FindCustomerId(context.User);
        if (customerId == null)
        {
            return null;
        }
        return customerId.Value.ToString(CultureInfo.InvariantCulture);
    }

    // Cuts the text to MaxTextLength characters, so one client can't fill the disk with huge values.
    private static string Shorten(string? text)
    {
        if (text == null)
        {
            return "";
        }

        if (text.Length > MaxTextLength)
        {
            return text.Substring(0, MaxTextLength);
        }

        return text;
    }
}
