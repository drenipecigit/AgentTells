using AgentTells.Sensor;
using AgentTells.VisitReport;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Primitives;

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

    // The score from which a visit counts as suspicious ON THE PAGE. The sensor's own threshold, unless the
    // person chose a what-if threshold with ?grans= (only 5, 6, 8 or 10). It only changes what the page
    // shows: the color, the "Misstankta" card, the filter and the marker. The sensor, its threshold and
    // the severity scale are never changed by it.
    public int Threshold { get; private set; } = Suspicion.FromScore;

    // The sensor's own threshold, shown next to a chosen one.
    public int SensorThreshold
    {
        get { return Suspicion.FromScore; }
    }

    // Which visits are listed: DashboardQuery.FilterAll, FilterSuspicious or FilterNotSuspicious.
    public string Filter { get; private set; } = DashboardQuery.FilterAll;

    // true = the page reloads itself every 10 seconds (a meta refresh, no JavaScript).
    public bool Live { get; private set; }

    // How many visits are at or above Threshold (all visits, not only the listed ones).
    public int SuspiciousCount { get; private set; }

    // The visits the filter lets through, each with its number in the full list.
    public List<ShownVisit> Shown { get; private set; } = new List<ShownVisit>();

    // For the rule chart: on how many visits each rule hit.
    public List<RuleCount> RuleCounts { get; private set; } = new List<RuleCount>();

    // Highest score first.
    public List<VisitResult> Results { get; private set; } = new List<VisitResult>();

    // A GET only reads. It never changes anything.
    public void OnGet()
    {
        // The choices first, so even the error page keeps them (live mode then shows when the file is back).
        Threshold = DashboardQuery.ReadThreshold(OnlyValue("grans"));
        Filter = DashboardQuery.ReadFilter(OnlyValue("visa"));
        Live = DashboardQuery.ReadLive(OnlyValue("live"));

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

        for (int i = 0; i < Results.Count; i++)
        {
            VisitResult result = Results[i];
            if (DashboardQuery.Shows(Filter, result.Score, Threshold))
            {
                ShownVisit shown = new ShownVisit();
                shown.Number = i + 1;
                shown.Result = result;
                Shown.Add(shown);
            }
        }

        RuleCounts = DashboardGraphics.RuleCounts(Results);
    }

    // The parameter's value only when it is in the query exactly once. Missing, or sent twice
    // (?grans=5&grans=8), gives null, and the reader then picks the default. No guessing which one counts.
    private string? OnlyValue(string name)
    {
        StringValues values = Request.Query[name];
        if (values.Count == 1)
        {
            return values[0];
        }
        return null;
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
