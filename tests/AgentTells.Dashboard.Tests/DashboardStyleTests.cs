using System.Net;

namespace AgentTells.Dashboard.Tests;

// The dashboard's own stylesheet: the only file it serves besides the page.
// The policy allows styles only from the dashboard itself (style-src 'self'), so the file must be served
// by the dashboard, with the same safety headers as the page, and it must load nothing else.
public class DashboardStyleTests : IDisposable
{
    private const string StylesheetPath = "/css/dashboard.css";

    private readonly TestFolder _folder = new TestFolder();
    private readonly string _logPath;
    private readonly TestDashboard _dashboard;

    public DashboardStyleTests()
    {
        _logPath = _folder.PathOf("requestlog.db");
        _dashboard = new TestDashboard(_logPath);
    }

    public void Dispose()
    {
        _dashboard.Dispose();
        _folder.Dispose();
    }

    private static string StylesheetFile()
    {
        return Path.Combine(RepoPaths.FindDashboardFolder(), "wwwroot", "css", "dashboard.css");
    }

    [Fact]
    public async Task Stylesheet_IsServed_AsCss_WithTheSafetyHeaders()
    {
        using HttpClient client = _dashboard.CreateClient();

        HttpResponseMessage response = await client.GetAsync(StylesheetPath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/css", response.Content.Headers.ContentType!.MediaType);
        Assert.True(response.Headers.Contains("Content-Security-Policy"));
        Assert.Equal("nosniff", string.Join(",", response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("no-referrer", string.Join(",", response.Headers.GetValues("Referrer-Policy")));
    }

    [Fact]
    public async Task Stylesheet_Post_Is405()
    {
        using HttpClient client = _dashboard.CreateClient();
        HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, StylesheetPath);

        HttpResponseMessage response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal("GET, HEAD", string.Join(", ", response.Content.Headers.Allow));
    }

    [Fact]
    public void Wwwroot_HoldsExactlyTheOneStylesheet()
    {
        // Everything in wwwroot is served to anyone who asks. Only the stylesheet may be there:
        // no script file, no copied library, nothing else.
        string wwwroot = Path.Combine(RepoPaths.FindDashboardFolder(), "wwwroot");
        string[] files = Directory.GetFiles(wwwroot, "*", SearchOption.AllDirectories);

        Assert.Single(files);
        Assert.Equal(Path.GetFullPath(StylesheetFile()), Path.GetFullPath(files[0]));
    }

    [Fact]
    public void Stylesheet_IsAscii_AndLoadsNothingElse()
    {
        string text = File.ReadAllText(StylesheetFile());

        Assert.True(text.Length > 0, "The stylesheet is empty");
        foreach (char c in text)
        {
            bool printable = c >= ' ' && c <= '~';
            bool whitespace = c == '\n' || c == '\r' || c == '\t';
            Assert.True(printable || whitespace, "Not ASCII: \\u" + ((int)c).ToString("X4"));
        }

        // url() and @import would make the browser fetch something (blocked by the policy anyway, but it
        // must not even be tried). expression() is an old way to run script from CSS.
        Assert.DoesNotContain("url(", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@import", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expression", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Page_LinksTheOwnStylesheet_Once_AndHasNoInlineStyle()
    {
        TestLogFile.CreateRealTable(_logPath);
        using HttpClient client = _dashboard.CreateClient();

        string text = await client.GetStringAsync("/");

        Assert.Equal(1, CountOccurrences(text, "<link "));
        Assert.Equal(1, CountOccurrences(text, "<link rel=\"stylesheet\" href=\"/css/dashboard.css\" />"));
        Assert.DoesNotContain("style=", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<style", text, StringComparison.OrdinalIgnoreCase);
    }

    private static int CountOccurrences(string text, string part)
    {
        int count = 0;
        int start = text.IndexOf(part, StringComparison.Ordinal);
        while (start >= 0)
        {
            count = count + 1;
            start = text.IndexOf(part, start + part.Length, StringComparison.Ordinal);
        }
        return count;
    }
}
