namespace AgentTells.VisitReport.Tests;

// Control characters are written as (char)0x1B and so on, and the expected escapes are built from
// Backslash + "u" + hex. That way this source file itself stays plain ASCII.
public class SafeTextTests
{
    private const string Quote = "\"";
    private const string Backslash = "\\";

    private static string Escaped(string hex)
    {
        return Backslash + "u" + hex;
    }

    [Fact]
    public void Null_IsTheWordNull_WithoutQuotes()
    {
        Assert.Equal("null", SafeText.Show(null));
    }

    [Fact]
    public void Empty_IsTwoQuotes()
    {
        Assert.Equal(Quote + Quote, SafeText.Show(""));
    }

    [Fact]
    public void NullAndEmpty_LookDifferent()
    {
        Assert.NotEqual(SafeText.Show(null), SafeText.Show(""));
    }

    [Fact]
    public void PlainText_IsQuoted_AndOtherwiseUnchanged()
    {
        Assert.Equal(Quote + "curl/8.0" + Quote, SafeText.Show("curl/8.0"));
    }

    [Fact]
    public void SpaceAndTilde_TheEdgesOfPrintableAscii_PassAsTheyAre()
    {
        Assert.Equal(Quote + " ~" + Quote, SafeText.Show(" ~"));
    }

    [Theory]
    [InlineData(0x00, "0000")] // NUL
    [InlineData(0x09, "0009")] // tab
    [InlineData(0x0A, "000A")] // \n: could start a fake line
    [InlineData(0x0D, "000D")] // \r: could overwrite the start of the line
    [InlineData(0x1B, "001B")] // ESC: starts terminal control sequences
    [InlineData(0x1F, "001F")] // last control character before space
    [InlineData(0x7F, "007F")] // DEL
    [InlineData(0x80, "0080")] // first C1 control character
    [InlineData(0x9B, "009B")] // C1 "CSI": some terminals treat it like ESC [
    [InlineData(0xE5, "00E5")] // a-ring: not ASCII, so shown as a code too
    [InlineData(0x202E, "202E")] // right-to-left override: can make text read backwards
    public void EveryCharacterOutsidePrintableAscii_IsShownAsItsCode(int code, string hex)
    {
        string value = "a" + (char)code + "b";

        Assert.Equal(Quote + "a" + Escaped(hex) + "b" + Quote, SafeText.Show(value));
    }

    [Fact]
    public void Quote_IsEscaped()
    {
        Assert.Equal(Quote + "a" + Backslash + Quote + "b" + Quote, SafeText.Show("a\"b"));
    }

    [Fact]
    public void Backslash_IsEscaped()
    {
        Assert.Equal(Quote + "a" + Backslash + Backslash + "b" + Quote, SafeText.Show("a\\b"));
    }

    [Fact]
    public void AValueCanNotFakeItsOwnEndQuote()
    {
        // An attacker User-Agent that tries to end the value and add a fake field after it.
        string shown = SafeText.Show("x\" Score=99 \"");

        Assert.Equal(Quote + "x" + Backslash + Quote + " Score=99 " + Backslash + Quote + Quote, shown);
    }

    [Fact]
    public void AValueCanNotFakeAnEscape()
    {
        // The text \u001B typed as six plain characters must not look like an escaped ESC.
        string shown = SafeText.Show(Backslash + "u001B");

        Assert.Equal(Quote + Backslash + Backslash + "u001B" + Quote, shown);
    }

    [Fact]
    public void ExactlyMaxLength_IsNotCut()
    {
        string value = new string('a', 100);

        Assert.Equal(Quote + value + Quote, SafeText.Show(value));
    }

    [Fact]
    public void OneMoreThanMaxLength_IsCut_AndSaysHowLongItWas()
    {
        string value = new string('a', 101);

        Assert.Equal(Quote + new string('a', 100) + Quote + "...(cut, 101 chars)", SafeText.Show(value));
    }

    [Fact]
    public void LongControlText_IsCutBeforeEscaping()
    {
        string value = new string((char)0x1B, 2000);
        string expectedInside = "";
        for (int i = 0; i < 100; i++)
        {
            expectedInside = expectedInside + Escaped("001B");
        }

        Assert.Equal(Quote + expectedInside + Quote + "...(cut, 2000 chars)", SafeText.Show(value));
    }

    [Fact]
    public void CuttingNeverSplitsAnEscape()
    {
        // Character number 100 (the last one kept) is a quote. It is kept whole: backslash + quote.
        string value = new string('a', 99) + "\"" + "bbbb";

        string expected = Quote + new string('a', 99) + Backslash + Quote + Quote + "...(cut, 104 chars)";
        Assert.Equal(expected, SafeText.Show(value));
    }

    [Fact]
    public void MaxLength_Is100()
    {
        Assert.Equal(100, SafeText.MaxLength);
    }

    // ShowWhole: the same escaping, but never cut. Only for the path in an error message.

    [Fact]
    public void ShowWhole_Null_IsTheWordNull()
    {
        Assert.Equal("null", SafeText.ShowWhole(null));
    }

    [Fact]
    public void ShowWhole_EscapesEscAndCarriageReturn()
    {
        string value = "a" + (char)0x1B + "[2J" + (char)0x0D + "b";

        Assert.Equal(Quote + "a" + Escaped("001B") + "[2J" + Escaped("000D") + "b" + Quote, SafeText.ShowWhole(value));
    }

    [Fact]
    public void ShowWhole_EscapesQuoteAndBackslash()
    {
        string value = "C:\\logs\\\"x\".db";

        string expected = Quote + "C:" + Backslash + Backslash + "logs" + Backslash + Backslash +
            Backslash + Quote + "x" + Backslash + Quote + ".db" + Quote;
        Assert.Equal(expected, SafeText.ShowWhole(value));
    }

    [Fact]
    public void ShowWhole_APathOf300Characters_IsShownWhole()
    {
        string path = new string('p', 289) + "/missing.db";
        Assert.Equal(300, path.Length);

        string shown = SafeText.ShowWhole(path);

        Assert.Equal(Quote + path + Quote, shown);
        Assert.DoesNotContain("...(cut", shown);
    }

    // ShowWhole never cuts, so a 2000-char attacker value from the log would be printed whole.
    // That is why it may only be used for the path the person running the program typed, never for a log value.
    // Plain text search over the source, like the sensor's dependency scan.
    [Fact]
    public void ShowWhole_IsUsedOnlyOnce_InReportApp_ForThePath()
    {
        string folder = RepoPaths.FindVisitReportFolder();
        string[] files = Directory.GetFiles(folder, "*.cs", SearchOption.TopDirectoryOnly);
        Assert.NotEmpty(files);

        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            string text = File.ReadAllText(file);
            if (name == "SafeText.cs")
            {
                continue;
            }
            if (name == "ReportApp.cs")
            {
                Assert.Equal(1, CountOccurrences(text, "ShowWhole("));
                Assert.Contains("SafeText.ShowWhole(path)", text);
                continue;
            }
            Assert.False(text.Contains("ShowWhole", StringComparison.Ordinal), name + " uses ShowWhole");
        }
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
