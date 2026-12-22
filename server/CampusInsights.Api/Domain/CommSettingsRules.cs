namespace CampusInsights.Api.Domain;

/// <summary>Choices and cover (MYW-05, 06; ATT-03). Pure checks; each returns the problem, or null.</summary>
public static class CommSettingsRules
{
    /// <summary>The longest one absence may run. Starting value, untuned.</summary>
    public const int MaxCoverDays = 60;
    public const string AllKinds = "*";

    /// <summary>The app list cannot be turned off, so only outward channels are chosen.</summary>
    public static readonly IReadOnlyList<string> Channels = [NotificationChannels.Email, NotificationChannels.Slack];
    public static readonly IReadOnlyList<string> MuteSubjects = ["PROPERTY", "ACTION", "EXCEPTION", "FINDING", "NOTE"];
    public static readonly IReadOnlyList<string> SnoozeSubjects = ["ACTION", "EXCEPTION", "FINDING"];

    public static string? PreferenceProblem(string? kind, string? channel, string? mode) =>
        kind != AllKinds && CommCatalog.Find(kind ?? "") is null ? "Choose a kind from the list."
        : !Channels.Contains(channel) ? "Choose a channel from the list."
        : !CommModes.All.Contains(mode) ? "Choose as it happens, daily summary or off."
        : null;

    public static string? QuietProblem(int? start, int? end) =>
        start is null && end is null ? null
        : start is null || end is null ? "Give both a start and an end for quiet hours."
        : start is < 0 or > 1439 || end is < 0 or > 1439 ? "Quiet hours are minutes of the day."
        : null;

    public static string? CoverProblem(DateOnly start, DateOnly end, DateOnly today) =>
        end < start ? "The last day is before the first."
        : end < today ? "Those days have passed."
        : end.DayNumber - start.DayNumber >= MaxCoverDays ? $"Cover runs for at most {MaxCoverDays} days."
        : null;
}
