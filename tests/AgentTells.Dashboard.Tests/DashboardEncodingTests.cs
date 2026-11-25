using AgentTells.Sensor;

namespace AgentTells.Dashboard.Tests;

// Everything in the log is attacker text. The page must show it as text and never let it become HTML.
// Two layers: SafeText makes odd characters visible (ESC, the right-to-left mark U+202E, ...) and cuts long
// values, and Razor's @
// HTML-encodes everything (< becomes &lt;). These tests are green from the start (the page was built that way),
// so they were forced red once by putting Html.Raw into the view.
public class DashboardEncodingTests : IDisposable
{
    private readonly TestFolder _folder = new TestFolder();
    private readonly string _logPath;
    private readonly TestDashboard _dashboard;

    public DashboardEncodingTests()
    {
        _logPath = _folder.PathOf("requestlog.db");
        _dashboard = new TestDashboard(_logPath);
    }

    public void Dispose()
    {
        _dashboard.Dispose();
        _folder.Dispose();
    }

    private const string ScriptTag = "<script>alert(1)</script>";
    private const string ImageTag = "\"><img src=x onerror=alert(1)>";

    // One row with attacker text in every text column the log has.
    private void WriteAttackRow(bool cookie)
    {
        TestLogFile.CreateRealTable(_logPath);
        LogRow row = TestLogFile.MakeRow(1);
        row.TimeUtc = ScriptTag;
        row.Method = ImageTag;
        row.Path = "/" + ScriptTag;
        row.ClientIp = "1.2.3.4" + ImageTag;
        row.UserAgent = ScriptTag + " it's & \u001B[2J";
        row.Referer = "javascript:alert(1)" + ImageTag;
        row.AcceptLanguage = "\u202Eevil";
        row.Accept = "text/html\r\nX-Fake: 1";
        row.SecFetchMode = ScriptTag;
        row.SecFetchDest = ImageTag;
        row.UserId = ScriptTag;
        if (cookie)
        {
            row.VisitorId = ScriptTag;
            row.VisitorCookieSent = true;
        }
        TestLogFile.Insert(_logPath, row);
    }

    private async Task<string> GetPageText()
    {
        using HttpClient client = _dashboard.CreateClient();
        HttpResponseMessage response = await client.GetAsync("/");
        return await response.Content.ReadAsStringAsync();
    }

    // The timeline's tooltip (an SVG <title>) is log text in a new place. Same two layers there.
    // The time must be readable, or the row gets no dot and no tooltip.
    [Fact]
    public async Task AttackText_InATimelineTooltip_IsEncoded()
    {
        TestLogFile.CreateRealTable(_logPath);
        LogRow row = TestLogFile.MakeRow(1);
        row.Method = ImageTag;
        row.Path = "/" + ScriptTag;
        TestLogFile.Insert(_logPath, row);

        string text = await GetPageText();

        Assert.Contains(
            "<title>&quot;2026-11-23T14:05:09.123Z&quot; &quot;\\&quot;&gt;&lt;img src=x onerror=alert(1)&gt;&quot; " +
            "&quot;/&lt;script&gt;alert(1)&lt;/script&gt;&quot; 200</title>", text);
        Assert.DoesNotContain("<script", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AttackText_NeverBecomesATag(bool cookie)
    {
        WriteAttackRow(cookie);

        string text = await GetPageText();

        // The page has no script or img tags of its own, so any one would come from the log.
        Assert.DoesNotContain("<script", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", text);
        Assert.Contains("&lt;img src=x onerror=alert(1)&gt;", text);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AttackText_IsShownInQuotes_WithQuotesEscaped(bool cookie)
    {
        WriteAttackRow(cookie);

        string text = await GetPageText();

        // SafeText writes " inside a value as \" and puts the value in quotes; Razor writes " as &quot;.
        // So a value can never close an attribute or fake its own end quote.
        Assert.Contains("&quot;\\&quot;&gt;&lt;img", text);
        Assert.Contains("it&#x27;s &amp; ", text);
    }

    [Fact]
    public async Task ControlAndDirectionCharacters_AreShownAsText()
    {
        WriteAttackRow(false);

        string text = await GetPageText();

        // Ordinal: a culture compare ignores control characters, so it would "find" them in any text.
        Assert.DoesNotContain("\u001B", text, StringComparison.Ordinal);
        Assert.DoesNotContain("\u202E", text, StringComparison.Ordinal);
        Assert.Contains("\\u001B[2J", text);
        Assert.Contains("\\u202Eevil", text);
        // The CR LF inside the Accept value is shown as text, it does not start a new line in the value.
        Assert.Contains("text/html\\u000D\\u000AX-Fake: 1", text);
    }

    [Fact]
    public async Task EveryCharacterOfThePage_IsPrintableAsciiOrALineBreak()
    {
        WriteAttackRow(true);

        string text = await GetPageText();

        foreach (char c in text)
        {
            bool lineBreak = c == '\n' || c == '\r';
            bool printable = c >= ' ' && c <= '~';
            Assert.True(lineBreak || printable, "Raw character " + ((int)c).ToString("X4") + " in the page");
        }
    }

    [Fact]
    public async Task LongValue_IsCut()
    {
        TestLogFile.CreateRealTable(_logPath);
        LogRow row = TestLogFile.MakeRow(1);
        row.Path = "/" + new string('A', 1999);
        TestLogFile.Insert(_logPath, row);

        string text = await GetPageText();

        Assert.Contains("...(cut, 2000 chars)", text);
        Assert.DoesNotContain(new string('A', 101), text);
    }

    // ---- The source: no way to write raw HTML, no forms, no scripts ----

    [Theory]
    [InlineData("Html.Raw")]
    [InlineData("HtmlString")]
    [InlineData("IHtmlContent")]
    [InlineData("MarkupString")]
    [InlineData("<form")]
    [InlineData("<script")]
    // Inline styles would need the policy opened with its unsafe keyword. Sizes and colors are SVG
    // attributes and CSS classes instead.
    [InlineData("style=")]
    [InlineData("<style")]
    [InlineData("javascript:")]
    [InlineData("<iframe")]
    [InlineData("<object")]
    [InlineData("<embed")]
    [InlineData("unsafe-inline")]
    [InlineData("unsafe-eval")]
    public void DashboardSource_NeverHas(string forbidden)
    {
        // A plain text search, so it also hits comments. That is on purpose (the same rule as the sensor scan).
        string[] files = Directory.GetFiles(RepoPaths.FindDashboardFolder(), "*.*", SearchOption.AllDirectories);
        int checkedFiles = 0;
        foreach (string file in files)
        {
            if (file.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                continue;
            }
            if (file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                continue;
            }
            if (!file.EndsWith(".cs", StringComparison.Ordinal) && !file.EndsWith(".cshtml", StringComparison.Ordinal))
            {
                continue;
            }

            checkedFiles = checkedFiles + 1;
            string text = File.ReadAllText(file);
            Assert.False(text.Contains(forbidden, StringComparison.OrdinalIgnoreCase),
                Path.GetFileName(file) + " contains " + forbidden);
        }

        // Control: the scan really looked at the source (Program.cs, the page, the page model, ...).
        Assert.True(checkedFiles >= 5, "Only " + checkedFiles + " files were scanned");
    }
}
