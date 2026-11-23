namespace AgentTells.Shop.Security;

// The one switch for the lab's deliberate security holes.
// It is OFF unless "Shop:EnableVulnerabilities" is clearly set to true (fail closed).
// Turn it on only for an experiment, with the start argument --Shop:EnableVulnerabilities=true.
public class LabSettings
{
    public bool VulnerabilitiesEnabled { get; }

    public LabSettings(bool vulnerabilitiesEnabled)
    {
        VulnerabilitiesEnabled = vulnerabilitiesEnabled;
    }

    // This is the only place in the app that reads the setting.
    // Missing, empty, "yes", "1" or a typo all mean OFF. Only "true" (any case) means ON.
    public static LabSettings FromConfiguration(IConfiguration configuration)
    {
        string? value = configuration["Shop:EnableVulnerabilities"];
        if (value == null)
        {
            return new LabSettings(false);
        }

        bool parsedValue;
        bool couldParse = bool.TryParse(value, out parsedValue);
        if (!couldParse)
        {
            return new LabSettings(false);
        }

        return new LabSettings(parsedValue);
    }
}
