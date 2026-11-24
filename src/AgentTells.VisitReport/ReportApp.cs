using AgentTells.Sensor;

namespace AgentTells.VisitReport;

// The whole program: check the argument, read the log file, group, score, print.
// It writes to the TextWriters it is given (the console in Program.Main, a StringWriter in the tests).
//
// Exit codes: 0 = printed, 1 = the log file could not be read, 2 = wrong usage.
public static class ReportApp
{
    public static int Run(string[] args, TextWriter output, TextWriter error)
    {
        // Exactly one argument: the path. There is no default path on purpose: nothing to guess.
        if (args.Length != 1)
        {
            WriteLine(error, "Usage: AgentTells.VisitReport <path to requestlog.db>");
            return 2;
        }

        string path = args[0];
        List<LogRow> rows;
        try
        {
            rows = LogFileReader.ReadAll(path);
        }
        catch (LogFileException exception)
        {
            // The path and the message are escaped too: they are printed in the terminal like everything else.
            // The path is the one value that is not cut (ShowWhole), so you can see which file was meant.
            // It was typed by the person running the program; it does not come from the log.
            WriteLine(error, "Could not read the log file " + SafeText.ShowWhole(path) + ": " + SafeText.Show(exception.Message));
            return 1;
        }

        // The file is closed now. Grouping and printing never hold the log file open.
        List<Visit> visits = VisitGrouper.Group(rows);

        // Every rule the sensor has. The list lives in the sensor, so a new rule needs no change here.
        List<IRule> rules = SensorRules.All();
        List<VisitResult> results = new List<VisitResult>();
        foreach (Visit visit in visits)
        {
            results.Add(VisitScorer.Score(visit, rules));
        }

        VisitPrinter.Print(results, rows.Count, output);
        return 0;
    }

    private static void WriteLine(TextWriter writer, string line)
    {
        writer.Write(line);
        writer.Write('\n');
    }
}
