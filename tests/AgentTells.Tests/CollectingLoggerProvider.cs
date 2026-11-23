using Microsoft.Extensions.Logging;

namespace AgentTells.Tests;

// A logger for tests: it saves every log message in a list, so a test can look at them.
public class CollectingLoggerProvider : ILoggerProvider
{
    private readonly List<string> _messages = new List<string>();

    // The app logs from several threads, so every read and write of the list takes the lock.
    private readonly object _lock = new object();

    public ILogger CreateLogger(string categoryName)
    {
        return new CollectingLogger(this);
    }

    public void Add(LogLevel level, string message)
    {
        lock (_lock)
        {
            _messages.Add(level.ToString() + ": " + message);
        }
    }

    // Returns a copy, so the caller can loop over it while the app keeps logging.
    public List<string> GetMessages()
    {
        lock (_lock)
        {
            return new List<string>(_messages);
        }
    }

    public void Dispose()
    {
    }

    private class CollectingLogger : ILogger
    {
        private readonly CollectingLoggerProvider _provider;

        public CollectingLogger(CollectingLoggerProvider provider)
        {
            _provider = provider;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            _provider.Add(logLevel, formatter(state, exception));
        }
    }
}
