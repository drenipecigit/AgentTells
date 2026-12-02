namespace AgentTells.Dashboard;

// Where in an attack a rule's behavior belongs. None = the rule says what kind of client it is, not what
// it does (the user agent and header rules).
public enum AttackPhase
{
    None,
    Recon,
    Probe,
    Exploit
}

// What the dashboard knows about one rule: its MITRE ATT&CK technique (if any) and its attack phase.
public class RuleInfo
{
    public string Name { get; set; } = "";

    // For example "T1595.003". null = no technique fits (decision F-5).
    public string? MitreId { get; set; }

    // The technique's English name, as on attack.mitre.org.
    public string MitreName { get; set; } = "";

    // true = the technique fits only in part. The page then says "(delvis passform)" after it.
    public bool PartialFit { get; set; }

    public AttackPhase Phase { get; set; }
}

// One of the three steps on the page: Spaning -> Sondering -> Utnyttjande.
public class PhaseStep
{
    public AttackPhase Phase { get; set; }

    // ASCII words, so they can live in the code.
    public string Label { get; set; } = "";

    // true = at least one rule of this phase hit the visit.
    public bool Lit { get; set; }

    public string ClassName
    {
        get
        {
            if (Lit)
            {
                return "tand";
            }
            return "slackt";
        }
    }
}

// Fixed facts about every sensor rule. Nothing here comes from the log.
//
// The MITRE mapping is a judgement (plan 17-18, F-5, checked on attack.mitre.org 2026-11-25):
// - asks-for-hidden-path: T1595.003 Wordlist Scanning (good fit: the page names hidden admin portals).
// - walks-order-ids: T1190 Exploit Public-Facing Application (partial: IDOR is not named there).
// - never-loads-css-or-js, too-fast: T1594 Search Victim-Owned Websites (partial: scraping and fast
//   request series are named, but the rules only see their traces).
// - tool-like-headers, suspicious-user-agent: no technique. They say which client it is, not what it does.
// - short-dwell (plan 22): T1594 like too-fast (partial, same reason: fast series of pages are named there,
//   but the rule only sees the trace, not the purpose).
// - steady-rhythm (plan 22): no technique. It says HOW the client is driven (by a timer), not what it does -
//   the same reasoning as the header and user-agent rules.
public static class RuleCatalog
{
    // A new list every call, so a caller that changes it never changes another caller's list.
    public static List<RuleInfo> All()
    {
        List<RuleInfo> rules = new List<RuleInfo>();
        rules.Add(Make("never-loads-css-or-js", "T1594", "Search Victim-Owned Websites", true, AttackPhase.Recon));
        rules.Add(Make("asks-for-hidden-path", "T1595.003", "Active Scanning: Wordlist Scanning", false, AttackPhase.Probe));
        rules.Add(Make("walks-order-ids", "T1190", "Exploit Public-Facing Application", true, AttackPhase.Exploit));
        rules.Add(Make("tool-like-headers", null, "", false, AttackPhase.None));
        rules.Add(Make("suspicious-user-agent", null, "", false, AttackPhase.None));
        rules.Add(Make("too-fast", "T1594", "Search Victim-Owned Websites", true, AttackPhase.Recon));
        rules.Add(Make("short-dwell", "T1594", "Search Victim-Owned Websites", true, AttackPhase.Recon));
        rules.Add(Make("steady-rhythm", null, "", false, AttackPhase.None));
        return rules;
    }

    private static RuleInfo Make(string name, string? mitreId, string mitreName, bool partialFit, AttackPhase phase)
    {
        RuleInfo info = new RuleInfo();
        info.Name = name;
        info.MitreId = mitreId;
        info.MitreName = mitreName;
        info.PartialFit = partialFit;
        info.Phase = phase;
        return info;
    }

    // The rule with exactly this name, or null when the catalog does not know it.
    public static RuleInfo? Find(string ruleName)
    {
        foreach (RuleInfo info in All())
        {
            if (info.Name == ruleName)
            {
                return info;
            }
        }
        return null;
    }

    // The technique's address, shown as text (not a link: the page links to nothing outside, F-5b).
    // "T1595.003" -> "attack.mitre.org/techniques/T1595/003/".
    public static string MitreAddress(string mitreId)
    {
        return "attack.mitre.org/techniques/" + mitreId.Replace(".", "/") + "/";
    }

    // Always the three steps, in attack order. A step is lit when a rule of that phase hit the visit.
    public static List<PhaseStep> PhaseSteps(List<string> rulesHit)
    {
        List<PhaseStep> steps = new List<PhaseStep>();
        steps.Add(MakeStep(AttackPhase.Recon, "Spaning", rulesHit));
        steps.Add(MakeStep(AttackPhase.Probe, "Sondering", rulesHit));
        steps.Add(MakeStep(AttackPhase.Exploit, "Utnyttjande", rulesHit));
        return steps;
    }

    private static PhaseStep MakeStep(AttackPhase phase, string label, List<string> rulesHit)
    {
        PhaseStep step = new PhaseStep();
        step.Phase = phase;
        step.Label = label;
        foreach (string ruleName in rulesHit)
        {
            RuleInfo? info = Find(ruleName);
            if (info != null && info.Phase == phase)
            {
                step.Lit = true;
            }
        }
        return step;
    }
}
