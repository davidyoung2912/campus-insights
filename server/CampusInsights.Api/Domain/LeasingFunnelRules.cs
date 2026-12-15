namespace CampusInsights.Api.Domain;

/// <summary>
/// LSG6 rules for the staff side of the Campus Leasing funnel (pure, tested). A person with <c>LEASING.MANAGE</c> marks a new lead contacted once, and records the outcome of a booked tour once its day has
/// come. Neither is undone and nothing is inferred by the clock: a tour whose time has passed stays unrecorded until a person says what happened, so a no-show is never guessed.
/// </summary>
public static class LeasingFunnelRules
{
    public const string Attended = "ATTENDED", NoShow = "NO_SHOW";
    public static readonly IReadOnlyList<string> Outcomes = [Attended, NoShow];

    /// <summary>Most waiting leads and tours listed for a person to work, oldest first.</summary>
    public const int QueueLimit = 20;

    public static bool IsOutcome(string? code) => code is Attended or NoShow;

    /// <summary>Only a lead still NEW can be marked contacted.</summary>
    public static bool CanMarkContacted(string leadStatus) => leadStatus == "NEW";

    /// <summary>An outcome is recorded only for a BOOKED tour on or after its day (the day has come: today counts).</summary>
    public static bool CanRecordOutcome(string tourStatus, DateOnly slotDate, DateOnly today) => tourStatus == "BOOKED" && slotDate <= today;

    public static string OutcomeLabel(string code) => code switch { Attended => "Attended", NoShow => "No-show", _ => "Not recorded" };

    /// <summary>"Overdue" once the response time has passed with no contact; used only to order and flag the queue.</summary>
    public static bool Overdue(DateTime createdAtUtc, DateTime nowUtc, int responseHours) => nowUtc - createdAtUtc >= TimeSpan.FromHours(responseHours);
}
