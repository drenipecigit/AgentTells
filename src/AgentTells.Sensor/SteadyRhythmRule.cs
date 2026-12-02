namespace AgentTells.Sensor;

// Hits a visit whose page loads come at an almost fixed beat: at least 10 gaps, a median gap of 0.5 s or
// more, and a coefficient of variation (CV) below 0.1.
//
// A person reads some pages longer than others, so the gaps vary a lot. A script with "sleep 1" between
// requests asks at the same beat every time. In phase 5 the slow script had CV 0.013, the fast human 0.54
// and the normal human 1.16. The median alone did not separate them (1.01 s against 1.10 s) - the spread did.
//
// CV = sample standard deviation / mean. It is "how much the gaps vary, compared with their size", so the
// same limit works for a script that waits 1 s and one that waits 5 s.
//
// The median must be at least 0.5 s: fast bursts are the job of too-fast and short-dwell.
// Redirect gaps are NOT left out here: a very short redirect gap only makes the rhythm less steady.
//
// Page loads and their times come from PageLoads, the same definition too-fast uses.
//
// Easy to avoid on purpose: a script that adds random pauses never hits.
public class SteadyRhythmRule : IRule
{
    public const int PointsWhenHit = 3;

    // Fewer gaps than this say too little about a rhythm.
    public const int MinimumGaps = 10;

    public const double MinimumMedianSeconds = 0.5;

    // A CV below this is "steady".
    public const double CvLimit = 0.1;

    public string Name { get; } = "steady-rhythm";

    public int Points { get; } = PointsWhenHit;

    public bool IsHit(Visit visit)
    {
        ArgumentNullException.ThrowIfNull(visit);

        // Earliest first.
        List<PageLoad> loads = PageLoads.InTimeOrder(visit);

        // The gaps in seconds, in time order.
        List<double> gaps = new List<double>();
        for (int i = 1; i < loads.Count; i++)
        {
            TimeSpan gap = loads[i].Time - loads[i - 1].Time;
            gaps.Add(gap.TotalSeconds);
        }

        if (gaps.Count < MinimumGaps)
        {
            return false;
        }

        if (Median(gaps) < MinimumMedianSeconds)
        {
            return false;
        }

        // The median is at least 0.5 s and no gap is negative, so the mean is above 0: no division by zero.
        double mean = Mean(gaps);
        double cv = SampleStandardDeviation(gaps, mean) / mean;
        if (cv < CvLimit)
        {
            return true;
        }
        return false;
    }

    // The middle value of the sorted gaps. With an even count: the mean of the two middle values.
    private static double Median(List<double> gaps)
    {
        // A copy, so the gaps themselves are not reordered.
        List<double> sorted = new List<double>(gaps);
        sorted.Sort();

        int middle = sorted.Count / 2;
        if (sorted.Count % 2 == 1)
        {
            return sorted[middle];
        }
        return (sorted[middle - 1] + sorted[middle]) / 2;
    }

    private static double Mean(List<double> gaps)
    {
        double sum = 0;
        foreach (double gap in gaps)
        {
            sum = sum + gap;
        }
        return sum / gaps.Count;
    }

    // The sample standard deviation: divided by (count - 1), as in the phase 5 measurements.
    // The rule only gets here with at least 10 gaps, so count - 1 is never 0.
    private static double SampleStandardDeviation(List<double> gaps, double mean)
    {
        double sumOfSquares = 0;
        foreach (double gap in gaps)
        {
            double difference = gap - mean;
            sumOfSquares = sumOfSquares + (difference * difference);
        }
        return Math.Sqrt(sumOfSquares / (gaps.Count - 1));
    }
}
