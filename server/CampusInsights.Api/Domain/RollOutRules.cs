namespace CampusInsights.Api.Domain;

/// <summary>One roll-out's progress, counted from its actions.</summary>
public sealed record RollOutProgress(int Total, int Done, int Blocked, int Late, int Open);

/// <summary>A roll-out across properties (collaboration C10, CAS-09): one lead, one action per property under one initiative code. Pure checks and counting.</summary>
public static class RollOutRules
{
    /// <summary>Starting values, untuned.</summary>
    public const int MinProperties = 2, MaxProperties = 20, MaxTitle = 200, MaxDescription = 1000;

    public static string? Problem(string? title, string? description, int properties, DateOnly? due, DateOnly today) =>
        title?.Trim() is not { Length: > 0 and <= MaxTitle } ? $"Give a title of up to {MaxTitle} characters."
        : description is { Length: > MaxDescription } ? $"Keep the description to {MaxDescription} characters."
        : properties < MinProperties ? "Choose at least two properties. For one, use New action."
        : properties > MaxProperties ? $"Choose at most {MaxProperties} properties."
        : due is { } d && d < today ? "That date has passed."
        : null;

    /// <summary>The code every action of the roll-out carries: the day and the start of the roll-out's public id.</summary>
    public static string Code(DateOnly today, Guid id) => $"PB-{today:yyyyMMdd}-{id.ToString("N")[..8].ToUpperInvariant()}";

    /// <summary>Done is completed; a cancelled action is left out. Late is open and past its date.</summary>
    public static RollOutProgress Count(IReadOnlyCollection<(string StatusCode, DateOnly? Due)> actions, DateOnly today)
    {
        var live = actions.Where(a => a.StatusCode != Lifecycle.Cancelled).ToList();
        var done = live.Count(a => a.StatusCode == Lifecycle.Completed);
        var open = live.Where(a => a.StatusCode != Lifecycle.Completed).ToList();
        return new RollOutProgress(live.Count, done, open.Count(a => a.StatusCode == Lifecycle.Blocked), open.Count(a => a.Due is { } d && d < today), open.Count);
    }
}
