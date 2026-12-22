namespace CampusInsights.Api.Domain;

/// <summary>
/// Write-once commentary (collaboration C7, COM-01..07). Pure rules: the subjects, the states, who may read, write and review, when a figure has moved and the draft made from figures.
/// Money follows finance access: a variance subject or a summary above a property needs it.
/// </summary>
public static class CommentaryRules
{
    public const string Draft = "DRAFT";
    public const string Submitted = "SUBMITTED";
    public const string Reviewed = "REVIEWED";
    public const string Locked = "LOCKED";

    public const string PropertyLevel = "PROPERTY";
    public const string RegionLevel = "REGION";
    public const string PortfolioLevel = "PORTFOLIO";

    public const string Overall = "OVERALL";
    public const string Leasing = "LEASING";

    public const int MaxLength = 600;
    public const int MinWhatLength = 10;

    /// <summary>How far actual or budget must move after review before the block is flagged. A starting value.</summary>
    public const decimal ChangedBy = 1m;

    /// <summary>Subjects without a money figure.</summary>
    public static readonly IReadOnlyList<(string Code, string Label)> Narrative =
        [(Overall, "Overall"), (Leasing, "Leasing"), ("OCCUPANCY", "Occupancy"), ("OPERATIONS", "Operations")];

    public static bool IsMoney(string subjectCode) => Narrative.All(n => n.Code != subjectCode);

    public static string Label(string subjectCode) =>
        Narrative.FirstOrDefault(n => n.Code == subjectCode).Label ?? ReviewCatalog.Words(subjectCode);

    /// <summary>The words in one field that are too long or missing, or null.</summary>
    public static (string Field, string Problem)? Problem(string? what, string? why, string? doing, string? help, bool submitting)
    {
        foreach (var (field, text) in new[] { ("what", what), ("why", why), ("doing", doing), ("help", help) })
            if ((text?.Trim().Length ?? 0) > MaxLength) return (field, $"Keep this to {MaxLength} characters.");
        if ((what?.Trim().Length ?? 0) < MinWhatLength) return ("what", "Say what happened.");
        if (!submitting) return null;
        if (string.IsNullOrWhiteSpace(why)) return ("why", "Say why, or that it is not yet known.");
        if (string.IsNullOrWhiteSpace(doing)) return ("doing", "Say what is being done, or that nothing is needed.");
        return null;
    }

    /// <summary>Only a narrative block about a property can be read without finance access.</summary>
    public static bool MayRead(string level, string subjectCode, bool finance) => finance || (level == PropertyLevel && !IsMoney(subjectCode));

    /// <summary>Summaries above a property are a leader's to write.</summary>
    public static bool MayWrite(string level, string subjectCode, bool finance, bool actions, bool leads) =>
        actions && MayRead(level, subjectCode, finance) && (level == PropertyLevel || leads);

    public static bool MayReview(string level, string subjectCode, bool finance, bool leads, long userKey, long authorKey) =>
        leads && userKey != authorKey && MayRead(level, subjectCode, finance);

    public static bool Changed(decimal? actualThen, decimal? budgetThen, decimal? actualNow, decimal? budgetNow) =>
        actualThen is { } a && budgetThen is { } b && (Math.Abs((actualNow ?? 0) - a) >= ChangedBy || Math.Abs((budgetNow ?? 0) - b) >= ChangedBy);

    /// <summary>A draft of "what happened" from the figures and the open actions (COM-07). It states no cause; a person edits and submits it.</summary>
    public static string DraftFromFigures(string subjectCode, decimal actual, decimal budget, int openActions)
    {
        var c = System.Globalization.CultureInfo.InvariantCulture;
        var difference = actual - budget;
        var share = budget == 0 ? "" : string.Create(c, $" ({Math.Abs(difference) / Math.Abs(budget) * 100:0.0}%)");
        var side = difference >= 0 ? "above" : "below";
        var actions = openActions switch { 0 => "No actions are open at this property.", 1 => "1 action is open at this property.", _ => $"{openActions} actions are open at this property." };
        return string.Create(c, $"{Label(subjectCode)} was {actual:N0} against a budget of {budget:N0}: {Math.Abs(difference):N0}{share} {side} budget. {actions}");
    }
}
