namespace AgentTells.VisitReport;

// The program's start. A normal class inside a namespace (not top-level statements), so its name never
// clashes with the Shop's Program class in a test project that references both.
// All the work is in ReportApp, so the tests can run it without starting a process.
//
// Use: dotnet run --project src/AgentTells.VisitReport -- <path to requestlog.db>
public static class Program
{
    public static int Main(string[] args)
    {
        return ReportApp.Run(args, Console.Out, Console.Error);
    }
}
