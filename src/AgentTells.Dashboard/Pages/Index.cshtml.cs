using AgentTells.Sensor;
using AgentTells.VisitReport;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AgentTells.Dashboard.Pages;

// The only page. Every GET reads the log file again (nothing is cached), then groups and scores the visits
// exactly like the visit report, and sorts them so the highest score comes first.
//
// The file is read with LogFileReader from the visit report: File.Exists first, then a read-only connection
// with no pool, so the dashboard can never write to the file, never create it, and never keep it locked.
public class IndexModel : PageModel
{
    private readonly DashboardSettings _settings;

    public IndexModel(DashboardSettings settings)
    {
        _settings = settings;
    }

    public string LogPath
    {
        get { return _settings.LogPath; }
    }

    // Set when the file could not be read. Then nothing else is shown.
    public string? ErrorMessage { get; private set; }

    public int RowCount { get; private set; }

    // The score from which a visit counts as suspicious on the page: the sensor's own threshold.
    public int Threshold
    {
        get { return Suspicion.FromScore; }
    }

    // How many visits are at or above Threshold.
    public int SuspiciousCount { get; private set; }

    // For the rule chart: on how many visits each rule hit.
    public List<RuleCount> RuleCounts { get; private set; } = new List<RuleCount>();

    // Highest score first.
    public List<VisitResult> Results { get; private set; } = new List<VisitResult>();

    // A GET only reads. It never changes anything.
    public void OnGet()
    {
        List<LogRow> rows;
        try
        {
            rows = LogFileReader.ReadAll(_settings.LogPath);
        }
        catch (LogFileException exception)
        {
            // 503 = "the page can not do its job right now", so a person or a monitor sees it is not working.
            ErrorMessage = exception.Message;
            Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }

        RowCount = rows.Count;

        // The file is closed now. Grouping and scoring never hold it open.
        List<IRule> rules = SensorRules.All();
        foreach (Visit visit in VisitGrouper.Group(rows))
        {
            Results.Add(VisitScorer.Score(visit, rules));
        }

        Results.Sort(CompareForDisplay);

        foreach (VisitResult result in Results)
        {
            if (DashboardLook.IsSuspicious(result.Score, Threshold))
            {
                SuspiciousCount = SuspiciousCount + 1;
            }
        }

        RuleCounts = DashboardGraphics.RuleCounts(Results);
    }

    // Used by Sort: a negative number puts "first" before "second".
    // Highest score first. The same score: the visit whose first row came first in the log (lower Id) first.
    // Ids are unique, so the order is always the same.
    public static int CompareForDisplay(VisitResult first, VisitResult second)
    {
        if (first.Score > second.Score)
        {
            return -1;
        }
        if (first.Score < second.Score)
        {
            return 1;
        }

        long firstId = first.Visit.Rows[0].Id;
        long secondId = second.Visit.Rows[0].Id;
        if (firstId < secondId)
        {
            return -1;
        }
        if (firstId > secondId)
        {
            return 1;
        }
        return 0;
    }
}
