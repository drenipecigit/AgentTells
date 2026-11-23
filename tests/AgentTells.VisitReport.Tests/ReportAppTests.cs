using AgentTells.Sensor;

namespace AgentTells.VisitReport.Tests;

// Runs the program in-process with StringWriters, so no process is started and no console is shared.
public class ReportAppTests : IDisposable
{
    private readonly TestFolder _folder = new TestFolder();
    private readonly StringWriter _output = new StringWriter();
    private readonly StringWriter _error = new StringWriter();

    public void Dispose()
    {
        _folder.Dispose();
    }

    private int Run(params string[] args)
    {
        return ReportApp.Run(args, _output, _error);
    }

    [Fact]
    public void NoArgument_IsWrongUsage()
    {
        int exitCode = Run();

        Assert.Equal(2, exitCode);
        Assert.StartsWith("Usage: ", _error.ToString());
        Assert.Equal("", _output.ToString());
    }

    [Fact]
    public void TwoArguments_IsWrongUsage()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);

        int exitCode = Run(path, path);

        Assert.Equal(2, exitCode);
        Assert.StartsWith("Usage: ", _error.ToString());
        Assert.Equal("", _output.ToString());
    }

    [Fact]
    public void MissingFile_IsExitCode1_WithAClearMessage_AndNoFileIsCreated()
    {
        string path = _folder.PathOf("missing.db");

        int exitCode = Run(path);

        Assert.Equal(1, exitCode);
        string error = _error.ToString();
        Assert.StartsWith("Could not read the log file \"", error);
        Assert.Contains("missing.db", error);
        Assert.EndsWith(": \"The file does not exist.\"\n", error);
        Assert.Equal("", _output.ToString());
        Assert.False(File.Exists(path));
        Assert.Empty(_folder.FileNames());
    }

    [Fact]
    public void ErrorMessage_ShowsThePathEscaped()
    {
        // On Windows the path has backslashes. They are shown doubled, like any other escaped text.
        string path = _folder.PathOf("missing.db");

        Run(path);

        Assert.Contains(path.Replace("\\", "\\\\"), _error.ToString());
    }

    [Fact]
    public void EmptyLog_PrintsZeroVisits()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);

        int exitCode = Run(path);

        Assert.Equal(0, exitCode);
        Assert.Equal("Visits: 0 (rows: 0)\n", _output.ToString());
        Assert.Equal("", _error.ToString());
    }

    [Fact]
    public void GoodLog_PrintsEveryVisit_WithScoreZero_BecauseThereAreNoRulesYet()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.CreateRealTable(path);
        LogRow browser = TestLogFile.MakeRow(1);
        browser.VisitorId = "0123456789abcdef0123456789abcdef";
        browser.VisitorCookieSent = true;
        TestLogFile.Insert(path, browser);
        LogRow curl = TestLogFile.MakeRow(2);
        curl.UserAgent = "curl/8.0";
        curl.VisitorId = "ffffffffffffffffffffffffffffffff";
        curl.VisitorCookieSent = false;
        TestLogFile.Insert(path, curl);

        int exitCode = Run(path);

        Assert.Equal(0, exitCode);
        string text = _output.ToString();
        Assert.StartsWith("Visits: 2 (rows: 2)\n", text);
        List<string> lines = new List<string>(text.Split('\n'));
        int scoreZero = 0;
        int noneHit = 0;
        foreach (string line in lines)
        {
            if (line == "  Score: 0")
            {
                scoreZero = scoreZero + 1;
            }
            if (line == "  Rules hit: (none)")
            {
                noneHit = noneHit + 1;
            }
        }
        Assert.Equal(2, scoreZero);
        Assert.Equal(2, noneHit);
        Assert.Contains("  Grouped by: cookie, VisitorId=\"0123456789abcdef0123456789abcdef\"", lines);
        Assert.Contains("  Grouped by: ClientIp + UserAgent, ClientIp=null UserAgent=\"curl/8.0\"", lines);
        Assert.Equal("", _error.ToString());
    }

    [Fact]
    public void BrokenLog_IsExitCode1_AndPrintsNoVisits()
    {
        string path = _folder.PathOf("requestlog.db");
        TestLogFile.Execute(path, "CREATE TABLE Something (Id INTEGER)");

        int exitCode = Run(path);

        Assert.Equal(1, exitCode);
        Assert.EndsWith(": \"The file has no RequestLog table.\"\n", _error.ToString());
        Assert.Equal("", _output.ToString());
    }
}
