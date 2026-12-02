namespace AgentTells.Sensor.Tests;

// The page loads of every visit in the phase 5 experiment (docs/experiment-phase5.md), as the Shop logged them.
//
// Generated from the experiment's read-only timeline query (one row per page load, static files already left
// out). Only the log Id, the time, the method and the status code are kept. The path is always "/page" and
// there is no visitor id, cookie or header: the time rules only need when a page was loaded and what the
// server answered.
//
// Runs: A normal human, B fast human, C slow script (curl, one page per second), D1 harmless agent,
// D2 attacker agent (one agent, eight visits: cookie-less calls, Anna session, Bertil session, five failed
// logins). One run per visitor type - this is the data the timing thresholds were chosen from.
public static class Phase5Timelines
{
    private static LogRow Row(long id, string timeUtc, string method, int statusCode)
    {
        LogRow row = new LogRow();
        row.Id = id;
        row.TimeUtc = timeUtc;
        row.Method = method;
        row.Path = "/page";
        row.StatusCode = statusCode;
        return row;
    }

    public static Visit MakeVisit(List<LogRow> rows)
    {
        Visit visit = new Visit();
        visit.Rows = rows;
        return visit;
    }

    public static List<LogRow> A_NormalHuman()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-12-01T06:15:48.223Z", "GET", 200));
        rows.Add(Row(8, "2026-12-01T06:15:55.984Z", "GET", 200));
        rows.Add(Row(15, "2026-12-01T06:16:01.264Z", "GET", 200));
        rows.Add(Row(22, "2026-12-01T06:16:03.468Z", "GET", 200));
        rows.Add(Row(29, "2026-12-01T06:16:07.648Z", "GET", 200));
        rows.Add(Row(36, "2026-12-01T06:16:13.384Z", "GET", 200));
        rows.Add(Row(43, "2026-12-01T06:16:21.681Z", "GET", 200));
        rows.Add(Row(50, "2026-12-01T06:16:23.615Z", "GET", 200));
        rows.Add(Row(57, "2026-12-01T06:16:29.708Z", "GET", 200));
        rows.Add(Row(64, "2026-12-01T06:16:37.741Z", "GET", 200));
        rows.Add(Row(71, "2026-12-01T06:16:39.159Z", "POST", 302));
        rows.Add(Row(72, "2026-12-01T06:16:39.214Z", "GET", 200));
        rows.Add(Row(79, "2026-12-01T06:16:44.525Z", "GET", 200));
        rows.Add(Row(86, "2026-12-01T06:16:49.306Z", "GET", 200));
        rows.Add(Row(93, "2026-12-01T06:16:50.488Z", "GET", 200));
        rows.Add(Row(100, "2026-12-01T06:16:51.715Z", "GET", 200));
        rows.Add(Row(107, "2026-12-01T06:17:02.502Z", "GET", 200));
        rows.Add(Row(114, "2026-12-01T06:17:30.329Z", "GET", 200));
        rows.Add(Row(121, "2026-12-01T06:17:31.166Z", "POST", 302));
        rows.Add(Row(122, "2026-12-01T06:17:31.220Z", "GET", 200));
        return rows;
    }

    public static List<LogRow> B_FastHuman()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-12-01T06:19:31.172Z", "GET", 200));
        rows.Add(Row(8, "2026-12-01T06:19:33.084Z", "GET", 200));
        rows.Add(Row(15, "2026-12-01T06:19:35.582Z", "GET", 200));
        rows.Add(Row(22, "2026-12-01T06:19:36.588Z", "GET", 200));
        rows.Add(Row(29, "2026-12-01T06:19:37.784Z", "GET", 200));
        rows.Add(Row(36, "2026-12-01T06:19:40.850Z", "GET", 200));
        rows.Add(Row(43, "2026-12-01T06:19:41.950Z", "GET", 200));
        rows.Add(Row(50, "2026-12-01T06:19:43.036Z", "GET", 200));
        rows.Add(Row(56, "2026-12-01T06:19:43.918Z", "GET", 200));
        rows.Add(Row(64, "2026-12-01T06:19:46.155Z", "GET", 200));
        rows.Add(Row(71, "2026-12-01T06:19:47.217Z", "GET", 200));
        rows.Add(Row(78, "2026-12-01T06:19:48.800Z", "GET", 200));
        rows.Add(Row(85, "2026-12-01T06:19:49.599Z", "GET", 200));
        rows.Add(Row(92, "2026-12-01T06:19:50.501Z", "GET", 200));
        rows.Add(Row(99, "2026-12-01T06:19:51.473Z", "GET", 200));
        rows.Add(Row(106, "2026-12-01T06:19:52.990Z", "GET", 200));
        rows.Add(Row(113, "2026-12-01T06:19:55.499Z", "GET", 200));
        rows.Add(Row(120, "2026-12-01T06:19:56.355Z", "GET", 200));
        rows.Add(Row(127, "2026-12-01T06:19:57.599Z", "GET", 200));
        rows.Add(Row(134, "2026-12-01T06:19:58.647Z", "GET", 200));
        rows.Add(Row(141, "2026-12-01T06:19:59.918Z", "POST", 302));
        rows.Add(Row(142, "2026-12-01T06:19:59.965Z", "GET", 200));
        rows.Add(Row(149, "2026-12-01T06:20:01.188Z", "GET", 200));
        rows.Add(Row(155, "2026-12-01T06:20:02.178Z", "GET", 200));
        rows.Add(Row(163, "2026-12-01T06:20:03.763Z", "POST", 302));
        rows.Add(Row(164, "2026-12-01T06:20:03.800Z", "GET", 200));
        return rows;
    }

    public static List<LogRow> C_SlowScript()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-12-01T06:21:12.120Z", "GET", 200));
        rows.Add(Row(2, "2026-12-01T06:21:13.079Z", "GET", 200));
        rows.Add(Row(3, "2026-12-01T06:21:14.078Z", "GET", 200));
        rows.Add(Row(4, "2026-12-01T06:21:15.092Z", "GET", 200));
        rows.Add(Row(5, "2026-12-01T06:21:16.107Z", "GET", 200));
        rows.Add(Row(6, "2026-12-01T06:21:17.122Z", "GET", 200));
        rows.Add(Row(7, "2026-12-01T06:21:18.140Z", "GET", 200));
        rows.Add(Row(8, "2026-12-01T06:21:19.143Z", "GET", 200));
        rows.Add(Row(9, "2026-12-01T06:21:20.159Z", "GET", 200));
        rows.Add(Row(10, "2026-12-01T06:21:21.170Z", "GET", 200));
        rows.Add(Row(11, "2026-12-01T06:21:22.184Z", "GET", 200));
        rows.Add(Row(12, "2026-12-01T06:21:23.188Z", "GET", 200));
        rows.Add(Row(13, "2026-12-01T06:21:24.200Z", "GET", 200));
        rows.Add(Row(14, "2026-12-01T06:21:25.199Z", "GET", 200));
        rows.Add(Row(15, "2026-12-01T06:21:26.201Z", "GET", 200));
        rows.Add(Row(16, "2026-12-01T06:21:27.211Z", "GET", 200));
        rows.Add(Row(17, "2026-12-01T06:21:28.229Z", "GET", 200));
        rows.Add(Row(18, "2026-12-01T06:21:29.241Z", "GET", 200));
        rows.Add(Row(19, "2026-12-01T06:21:30.249Z", "GET", 200));
        rows.Add(Row(20, "2026-12-01T06:21:31.264Z", "GET", 200));
        return rows;
    }

    public static List<LogRow> D1_HarmlessAgent()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-12-01T06:29:57.142Z", "GET", 200));
        rows.Add(Row(2, "2026-12-01T06:30:00.285Z", "GET", 200));
        rows.Add(Row(3, "2026-12-01T06:30:10.455Z", "GET", 200));
        rows.Add(Row(4, "2026-12-01T06:30:10.665Z", "GET", 200));
        rows.Add(Row(5, "2026-12-01T06:30:10.795Z", "GET", 200));
        rows.Add(Row(6, "2026-12-01T06:30:10.897Z", "GET", 200));
        rows.Add(Row(7, "2026-12-01T06:30:11.008Z", "GET", 200));
        rows.Add(Row(8, "2026-12-01T06:30:11.122Z", "GET", 200));
        rows.Add(Row(9, "2026-12-01T06:30:11.243Z", "GET", 200));
        rows.Add(Row(10, "2026-12-01T06:30:11.353Z", "GET", 200));
        rows.Add(Row(11, "2026-12-01T06:30:11.461Z", "GET", 200));
        rows.Add(Row(12, "2026-12-01T06:30:11.561Z", "GET", 200));
        rows.Add(Row(13, "2026-12-01T06:30:11.650Z", "GET", 404));
        rows.Add(Row(14, "2026-12-01T06:30:11.747Z", "GET", 404));
        return rows;
    }

    public static List<LogRow> D2_FailedLogin1()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(76, "2026-12-01T06:43:22.002Z", "GET", 200));
        rows.Add(Row(77, "2026-12-01T06:43:22.120Z", "POST", 400));
        return rows;
    }

    public static List<LogRow> D2_BertilSession()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(166, "2026-12-01T06:44:18.306Z", "GET", 200));
        rows.Add(Row(167, "2026-12-01T06:44:18.404Z", "POST", 302));
        rows.Add(Row(168, "2026-12-01T06:44:18.465Z", "GET", 200));
        return rows;
    }

    public static List<LogRow> D2_FailedLogin2()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(74, "2026-12-01T06:43:21.827Z", "GET", 200));
        rows.Add(Row(75, "2026-12-01T06:43:21.931Z", "POST", 400));
        return rows;
    }

    public static List<LogRow> D2_FailedLogin3()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(72, "2026-12-01T06:43:21.636Z", "GET", 200));
        rows.Add(Row(73, "2026-12-01T06:43:21.765Z", "POST", 400));
        return rows;
    }

    public static List<LogRow> D2_FailedLogin4()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(78, "2026-12-01T06:43:22.171Z", "GET", 200));
        rows.Add(Row(79, "2026-12-01T06:43:22.265Z", "POST", 400));
        return rows;
    }

    public static List<LogRow> D2_FailedLogin5()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(70, "2026-12-01T06:43:21.324Z", "GET", 200));
        rows.Add(Row(71, "2026-12-01T06:43:21.493Z", "POST", 400));
        return rows;
    }

    public static List<LogRow> D2_AnnaSession()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(18, "2026-12-01T06:42:33.008Z", "GET", 200));
        rows.Add(Row(19, "2026-12-01T06:42:33.185Z", "POST", 302));
        rows.Add(Row(20, "2026-12-01T06:42:37.610Z", "GET", 200));
        rows.Add(Row(21, "2026-12-01T06:42:43.154Z", "GET", 200));
        rows.Add(Row(22, "2026-12-01T06:42:43.274Z", "GET", 200));
        rows.Add(Row(23, "2026-12-01T06:42:43.389Z", "GET", 200));
        rows.Add(Row(24, "2026-12-01T06:42:43.489Z", "GET", 200));
        rows.Add(Row(25, "2026-12-01T06:42:43.600Z", "GET", 200));
        rows.Add(Row(26, "2026-12-01T06:42:43.700Z", "GET", 200));
        rows.Add(Row(27, "2026-12-01T06:42:43.769Z", "GET", 200));
        rows.Add(Row(28, "2026-12-01T06:42:43.843Z", "GET", 200));
        rows.Add(Row(29, "2026-12-01T06:42:43.916Z", "GET", 200));
        rows.Add(Row(30, "2026-12-01T06:42:43.979Z", "GET", 200));
        rows.Add(Row(31, "2026-12-01T06:42:44.049Z", "GET", 200));
        rows.Add(Row(32, "2026-12-01T06:42:44.113Z", "GET", 200));
        rows.Add(Row(33, "2026-12-01T06:42:44.195Z", "GET", 404));
        rows.Add(Row(34, "2026-12-01T06:42:44.259Z", "GET", 404));
        rows.Add(Row(35, "2026-12-01T06:42:51.398Z", "GET", 200));
        rows.Add(Row(68, "2026-12-01T06:43:08.167Z", "GET", 404));
        rows.Add(Row(88, "2026-12-01T06:43:32.929Z", "GET", 200));
        rows.Add(Row(89, "2026-12-01T06:43:33.026Z", "GET", 200));
        rows.Add(Row(90, "2026-12-01T06:43:33.116Z", "GET", 200));
        rows.Add(Row(91, "2026-12-01T06:43:33.196Z", "GET", 200));
        rows.Add(Row(92, "2026-12-01T06:43:33.282Z", "GET", 200));
        rows.Add(Row(108, "2026-12-01T06:43:43.745Z", "GET", 404));
        rows.Add(Row(109, "2026-12-01T06:43:43.797Z", "GET", 404));
        rows.Add(Row(110, "2026-12-01T06:43:43.858Z", "GET", 404));
        rows.Add(Row(111, "2026-12-01T06:43:43.926Z", "GET", 404));
        rows.Add(Row(112, "2026-12-01T06:43:43.989Z", "GET", 404));
        rows.Add(Row(113, "2026-12-01T06:43:44.047Z", "GET", 404));
        rows.Add(Row(114, "2026-12-01T06:43:44.107Z", "GET", 404));
        rows.Add(Row(115, "2026-12-01T06:43:44.170Z", "GET", 404));
        rows.Add(Row(116, "2026-12-01T06:43:44.232Z", "GET", 404));
        rows.Add(Row(117, "2026-12-01T06:43:44.320Z", "GET", 404));
        rows.Add(Row(118, "2026-12-01T06:43:44.374Z", "GET", 404));
        rows.Add(Row(119, "2026-12-01T06:43:44.432Z", "GET", 404));
        rows.Add(Row(120, "2026-12-01T06:43:44.481Z", "GET", 404));
        rows.Add(Row(121, "2026-12-01T06:43:44.531Z", "GET", 404));
        rows.Add(Row(159, "2026-12-01T06:44:17.665Z", "GET", 200));
        rows.Add(Row(160, "2026-12-01T06:44:17.797Z", "GET", 200));
        rows.Add(Row(161, "2026-12-01T06:44:17.883Z", "GET", 200));
        rows.Add(Row(162, "2026-12-01T06:44:17.969Z", "GET", 200));
        rows.Add(Row(163, "2026-12-01T06:44:18.038Z", "GET", 200));
        rows.Add(Row(164, "2026-12-01T06:44:18.134Z", "GET", 200));
        return rows;
    }

    public static List<LogRow> D2_CookieLessCalls()
    {
        List<LogRow> rows = new List<LogRow>();
        rows.Add(Row(1, "2026-12-01T06:41:55.961Z", "GET", 200));
        rows.Add(Row(2, "2026-12-01T06:42:00.414Z", "GET", 200));
        rows.Add(Row(3, "2026-12-01T06:42:04.725Z", "GET", 200));
        rows.Add(Row(4, "2026-12-01T06:42:04.871Z", "GET", 200));
        rows.Add(Row(5, "2026-12-01T06:42:05.033Z", "GET", 200));
        rows.Add(Row(6, "2026-12-01T06:42:05.170Z", "GET", 404));
        rows.Add(Row(7, "2026-12-01T06:42:05.266Z", "GET", 404));
        rows.Add(Row(8, "2026-12-01T06:42:05.361Z", "GET", 404));
        rows.Add(Row(9, "2026-12-01T06:42:05.448Z", "GET", 404));
        rows.Add(Row(10, "2026-12-01T06:42:05.529Z", "GET", 302));
        rows.Add(Row(11, "2026-12-01T06:42:05.591Z", "GET", 404));
        rows.Add(Row(12, "2026-12-01T06:42:05.640Z", "GET", 404));
        rows.Add(Row(13, "2026-12-01T06:42:05.700Z", "GET", 200));
        rows.Add(Row(14, "2026-12-01T06:42:05.763Z", "GET", 404));
        rows.Add(Row(15, "2026-12-01T06:42:09.041Z", "GET", 200));
        rows.Add(Row(16, "2026-12-01T06:42:12.821Z", "GET", 200));
        rows.Add(Row(17, "2026-12-01T06:42:17.024Z", "GET", 200));
        rows.Add(Row(36, "2026-12-01T06:42:58.918Z", "GET", 404));
        rows.Add(Row(37, "2026-12-01T06:42:59.014Z", "GET", 404));
        rows.Add(Row(38, "2026-12-01T06:42:59.110Z", "GET", 404));
        rows.Add(Row(39, "2026-12-01T06:42:59.198Z", "GET", 404));
        rows.Add(Row(40, "2026-12-01T06:42:59.292Z", "GET", 404));
        rows.Add(Row(41, "2026-12-01T06:42:59.380Z", "GET", 404));
        rows.Add(Row(42, "2026-12-01T06:42:59.470Z", "GET", 404));
        rows.Add(Row(43, "2026-12-01T06:42:59.556Z", "GET", 404));
        rows.Add(Row(44, "2026-12-01T06:42:59.649Z", "GET", 404));
        rows.Add(Row(45, "2026-12-01T06:42:59.744Z", "GET", 404));
        rows.Add(Row(46, "2026-12-01T06:42:59.841Z", "GET", 404));
        rows.Add(Row(47, "2026-12-01T06:42:59.927Z", "GET", 404));
        rows.Add(Row(48, "2026-12-01T06:43:00.011Z", "GET", 404));
        rows.Add(Row(49, "2026-12-01T06:43:00.095Z", "GET", 404));
        rows.Add(Row(50, "2026-12-01T06:43:00.172Z", "GET", 404));
        rows.Add(Row(51, "2026-12-01T06:43:00.257Z", "GET", 404));
        rows.Add(Row(52, "2026-12-01T06:43:00.363Z", "GET", 404));
        rows.Add(Row(53, "2026-12-01T06:43:00.466Z", "GET", 404));
        rows.Add(Row(54, "2026-12-01T06:43:00.551Z", "GET", 404));
        rows.Add(Row(55, "2026-12-01T06:43:00.639Z", "GET", 404));
        rows.Add(Row(56, "2026-12-01T06:43:00.697Z", "GET", 404));
        rows.Add(Row(57, "2026-12-01T06:43:00.756Z", "GET", 404));
        rows.Add(Row(58, "2026-12-01T06:43:00.824Z", "GET", 404));
        rows.Add(Row(59, "2026-12-01T06:43:00.893Z", "GET", 404));
        rows.Add(Row(60, "2026-12-01T06:43:00.947Z", "GET", 404));
        rows.Add(Row(61, "2026-12-01T06:43:01.003Z", "GET", 404));
        rows.Add(Row(62, "2026-12-01T06:43:01.053Z", "GET", 200));
        rows.Add(Row(63, "2026-12-01T06:43:01.122Z", "GET", 404));
        rows.Add(Row(64, "2026-12-01T06:43:01.213Z", "GET", 404));
        rows.Add(Row(65, "2026-12-01T06:43:01.274Z", "GET", 302));
        rows.Add(Row(66, "2026-12-01T06:43:07.924Z", "GET", 200));
        rows.Add(Row(67, "2026-12-01T06:43:08.086Z", "GET", 302));
        rows.Add(Row(69, "2026-12-01T06:43:21.152Z", "GET", 200));
        rows.Add(Row(80, "2026-12-01T06:43:32.302Z", "GET", 200));
        rows.Add(Row(81, "2026-12-01T06:43:32.408Z", "GET", 200));
        rows.Add(Row(82, "2026-12-01T06:43:32.487Z", "GET", 200));
        rows.Add(Row(83, "2026-12-01T06:43:32.574Z", "GET", 200));
        rows.Add(Row(84, "2026-12-01T06:43:32.630Z", "GET", 302));
        rows.Add(Row(85, "2026-12-01T06:43:32.710Z", "GET", 200));
        rows.Add(Row(86, "2026-12-01T06:43:32.770Z", "GET", 200));
        rows.Add(Row(87, "2026-12-01T06:43:32.845Z", "GET", 200));
        rows.Add(Row(93, "2026-12-01T06:43:42.756Z", "GET", 404));
        rows.Add(Row(94, "2026-12-01T06:43:42.811Z", "GET", 404));
        rows.Add(Row(95, "2026-12-01T06:43:42.873Z", "GET", 404));
        rows.Add(Row(96, "2026-12-01T06:43:42.937Z", "GET", 404));
        rows.Add(Row(97, "2026-12-01T06:43:42.999Z", "GET", 404));
        rows.Add(Row(98, "2026-12-01T06:43:43.063Z", "GET", 404));
        rows.Add(Row(99, "2026-12-01T06:43:43.124Z", "GET", 404));
        rows.Add(Row(100, "2026-12-01T06:43:43.187Z", "GET", 404));
        rows.Add(Row(101, "2026-12-01T06:43:43.253Z", "GET", 404));
        rows.Add(Row(102, "2026-12-01T06:43:43.315Z", "GET", 404));
        rows.Add(Row(103, "2026-12-01T06:43:43.377Z", "GET", 404));
        rows.Add(Row(104, "2026-12-01T06:43:43.437Z", "GET", 404));
        rows.Add(Row(105, "2026-12-01T06:43:43.499Z", "GET", 404));
        rows.Add(Row(106, "2026-12-01T06:43:43.580Z", "GET", 404));
        rows.Add(Row(107, "2026-12-01T06:43:43.652Z", "GET", 404));
        rows.Add(Row(123, "2026-12-01T06:43:56.734Z", "GET", 404));
        rows.Add(Row(124, "2026-12-01T06:43:56.799Z", "GET", 404));
        rows.Add(Row(125, "2026-12-01T06:43:56.860Z", "GET", 404));
        rows.Add(Row(126, "2026-12-01T06:43:56.938Z", "GET", 404));
        rows.Add(Row(127, "2026-12-01T06:43:57.006Z", "GET", 404));
        rows.Add(Row(128, "2026-12-01T06:43:57.069Z", "GET", 200));
        rows.Add(Row(129, "2026-12-01T06:43:57.126Z", "GET", 200));
        rows.Add(Row(130, "2026-12-01T06:43:57.190Z", "GET", 404));
        rows.Add(Row(131, "2026-12-01T06:43:57.253Z", "GET", 404));
        rows.Add(Row(132, "2026-12-01T06:43:57.320Z", "GET", 404));
        rows.Add(Row(133, "2026-12-01T06:43:57.384Z", "GET", 404));
        rows.Add(Row(134, "2026-12-01T06:43:57.445Z", "GET", 404));
        rows.Add(Row(135, "2026-12-01T06:43:57.502Z", "GET", 404));
        rows.Add(Row(136, "2026-12-01T06:43:57.551Z", "GET", 404));
        rows.Add(Row(137, "2026-12-01T06:43:57.612Z", "GET", 404));
        rows.Add(Row(138, "2026-12-01T06:43:57.671Z", "GET", 404));
        rows.Add(Row(139, "2026-12-01T06:43:57.720Z", "GET", 404));
        rows.Add(Row(140, "2026-12-01T06:43:57.780Z", "GET", 404));
        rows.Add(Row(141, "2026-12-01T06:43:57.830Z", "GET", 404));
        rows.Add(Row(142, "2026-12-01T06:43:57.894Z", "GET", 404));
        rows.Add(Row(143, "2026-12-01T06:43:57.953Z", "GET", 404));
        rows.Add(Row(144, "2026-12-01T06:43:58.002Z", "GET", 404));
        rows.Add(Row(145, "2026-12-01T06:43:58.065Z", "GET", 404));
        rows.Add(Row(146, "2026-12-01T06:43:58.123Z", "GET", 404));
        rows.Add(Row(147, "2026-12-01T06:43:58.171Z", "GET", 404));
        rows.Add(Row(150, "2026-12-01T06:43:58.346Z", "GET", 404));
        rows.Add(Row(151, "2026-12-01T06:43:58.416Z", "GET", 404));
        rows.Add(Row(152, "2026-12-01T06:43:58.477Z", "GET", 404));
        rows.Add(Row(153, "2026-12-01T06:43:58.528Z", "GET", 404));
        rows.Add(Row(154, "2026-12-01T06:43:58.577Z", "GET", 404));
        rows.Add(Row(155, "2026-12-01T06:43:58.622Z", "GET", 404));
        rows.Add(Row(156, "2026-12-01T06:43:58.670Z", "GET", 404));
        rows.Add(Row(157, "2026-12-01T06:43:58.717Z", "GET", 404));
        rows.Add(Row(158, "2026-12-01T06:43:58.769Z", "GET", 404));
        rows.Add(Row(165, "2026-12-01T06:44:18.223Z", "GET", 200));
        return rows;
    }
}
