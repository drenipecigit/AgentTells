namespace AgentTells.Sensor;

// The one place that says when a visit is "suspicious". Every program that shows visits uses this.
//
// Calibrated in task 3.11 on six real visits (two in a real Chrome browser, four tools) and five hand-made
// disguised ones. At 6:
// - a normal browser (0) and a curious human who types /admin once (5) are NOT suspicious,
// - every tool that reads pages with curl-like headers (8 or more) IS,
// - a disguised agent that walks order ids (6) or scrapes fast without CSS (6) IS,
// - known misses: a disguised agent that only probes /admin (5), or scrapes slowly without CSS (3).
public static class Suspicion
{
    public const int FromScore = 6;
}
