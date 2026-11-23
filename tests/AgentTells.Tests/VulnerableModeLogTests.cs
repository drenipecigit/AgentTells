using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;

namespace AgentTells.Tests;

// When the flag is on, the app must warn clearly at startup.
public class VulnerableModeLogTests
{
    [Fact]
    public void FlagOn_LogsVulnerableModeWarningAtStartup()
    {
        List<string> messages = StartAppAndCollectLogs(true);

        bool foundWarning = false;
        foreach (string message in messages)
        {
            if (message.StartsWith("Warning: ") && message.Contains("VULNERABLE MODE ON"))
            {
                foundWarning = true;
            }
        }
        Assert.True(foundWarning, "No VULNERABLE MODE ON warning. Log: " + string.Join(" | ", messages));
    }

    [Fact]
    public void FlagNotSet_DoesNotLogVulnerableMode()
    {
        List<string> messages = StartAppAndCollectLogs(false);

        foreach (string message in messages)
        {
            Assert.DoesNotContain("VULNERABLE MODE", message);
        }
        // Make sure we really collected the startup log, so the loop above checked something.
        Assert.NotEmpty(messages);
    }

    private static List<string> StartAppAndCollectLogs(bool turnFlagOn)
    {
        using TestDatabase database = new TestDatabase();
        using TestDatabase logDatabase = new TestDatabase("requestlog-test-");
        CollectingLoggerProvider logs = new CollectingLoggerProvider();
        LogSettings settings = new LogSettings(database.FilePath, logDatabase.FilePath, logs, turnFlagOn);
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>();
        using WebApplicationFactory<Program> factoryWithSettings = factory.WithWebHostBuilder(settings.Apply);

        // Creating a client starts the app, which runs all of Program.cs.
        using HttpClient client = factoryWithSettings.CreateClient();

        return logs.GetMessages();
    }

    // Holds the values so the settings method can use them (a named method instead of a lambda).
    private class LogSettings
    {
        private readonly string _databasePath;
        private readonly string _logDatabasePath;
        private readonly CollectingLoggerProvider _logs;
        private readonly bool _turnFlagOn;

        public LogSettings(string databasePath, string logDatabasePath, CollectingLoggerProvider logs, bool turnFlagOn)
        {
            _databasePath = databasePath;
            _logDatabasePath = logDatabasePath;
            _logs = logs;
            _turnFlagOn = turnFlagOn;
        }

        public void Apply(IWebHostBuilder builder)
        {
            builder.UseSetting("urls", "http://127.0.0.1:5000");
            builder.UseSetting("Shop:DatabasePath", _databasePath);
            builder.UseSetting("RequestLog:DatabasePath", _logDatabasePath);
            if (_turnFlagOn)
            {
                builder.UseSetting("Shop:EnableVulnerabilities", "true");
            }
            builder.ConfigureLogging(AddCollector);
        }

        private void AddCollector(ILoggingBuilder logging)
        {
            logging.AddProvider(_logs);
        }
    }
}
