namespace AgentTells.Dashboard.Security;

// Runs first for every request (after the host filter), before any page.
//
// 1. Only GET and HEAD are allowed. The dashboard only shows things: it has no forms and changes nothing,
//    so every other method gets 405 before a page can even see it.
// 2. Every answer gets safety headers:
//    - Content-Security-Policy "default-src 'none'": the browser loads NOTHING for this page - no scripts,
//      no styles, no images, no frames. So even if some log text ever got into the page as HTML, it could
//      not run a script or send data anywhere. frame-ancestors 'none': no other site can put the page in a
//      frame. form-action 'none' and base-uri 'none': no form can post anywhere, no <base> can move links.
//    - X-Content-Type-Options nosniff: the browser must not guess another type than the one we send.
//    - Referrer-Policy no-referrer: a click from here never tells another site the dashboard's address.
//
// The headers are added before the rest of the app runs, because headers can not change once the answer
// has started.
public class ReadOnlyRequestMiddleware
{
    public const string ContentSecurityPolicy =
        "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

    private readonly RequestDelegate _next;

    public ReadOnlyRequestMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers["Content-Security-Policy"] = ContentSecurityPolicy;
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";

        if (!IsGetOrHead(context.Request.Method))
        {
            context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
            context.Response.Headers["Allow"] = "GET, HEAD";
            return;
        }

        await _next(context);
    }

    private static bool IsGetOrHead(string method)
    {
        if (HttpMethods.IsGet(method))
        {
            return true;
        }
        if (HttpMethods.IsHead(method))
        {
            return true;
        }
        return false;
    }
}
