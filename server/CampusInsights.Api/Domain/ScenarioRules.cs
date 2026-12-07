namespace CampusInsights.Api.Domain;

/// <summary>Scenario names, pure. A scenario belongs to the person who saved it and stores only its inputs; the figures are worked out again from the baseline and the person's current scope whenever it is opened.</summary>
public static class ScenarioRules
{
    public static string? NameProblem(string? name) =>
        string.IsNullOrWhiteSpace(name) ? "A scenario needs a name."
        : name.Trim().Length > Metrics.ScenarioParameters.MaxNameLength ? $"The name must be {Metrics.ScenarioParameters.MaxNameLength} characters or fewer." : null;
}
