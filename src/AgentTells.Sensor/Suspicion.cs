namespace AgentTells.Sensor;

// The one place that says when a visit is "suspicious". Every program that shows visits uses this.
//
// Calibrated in task 3.11 on six real visits (two in a real Chrome browser, four tools) and five hand-made
// disguised ones. At 6:
// - a normal browser (0) and a curious human who types /admin once (5) are NOT suspicious,
// - every tool that reads pages with curl-like headers (8 or more) IS,
// - a disguised agent that walks order ids (6) or scrapes fast without CSS (6) IS,
// - known miss: a disguised agent that only probes /admin (5).
// - since plan 22 (short-dwell, steady-rhythm), a disguised agent that scrapes slowly without CSS at a fixed
//   beat is caught (3 + 3 = 6). With random pauses it is still missed (3).
// The threshold 6 was not changed by plan 22.
public static class Suspicion
{
    public const int FromScore = 6;
}
