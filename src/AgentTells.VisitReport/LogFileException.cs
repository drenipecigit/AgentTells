namespace AgentTells.VisitReport;

// Every known problem with the log file (missing file, missing table or column, a bad value).
// The program catches only this one and prints a clear message. Any other exception is a bug and crashes loudly.
public class LogFileException : Exception
{
    public LogFileException(string message) : base(message)
    {
    }

    public LogFileException(string message, Exception inner) : base(message, inner)
    {
    }
}
