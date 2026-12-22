namespace CampusInsights.Api.Domain;

/// <summary>Starting values for the renewal offer (Campus Living CL11). Untuned; listed in docs/kpi-fixtures.md section 44e. The seed uses the same uplifts.</summary>
public static class LivingRenewalParameters
{
    public const string WordingVersion = "1";
}

public sealed record RenewalAnswer(string Code, string Label, string Description);
public sealed record RenewalExitReason(string Code, string Label);

/// <summary>The figures of one offer, monthly. <see cref="EarlyBy"/> is the last day of the lower rate; <see cref="ClosesOn"/> is the last day an answer is taken.</summary>
public sealed record RenewalTerms(decimal CurrentRent, decimal EarlyRent, decimal StandardRent, decimal TransferRent, decimal UpgradeRent, DateOnly EarlyBy, DateOnly ClosesOn);

/// <summary>
/// The renewal answers, pure (plan CL11). An answer records what the resident intends; it never signs or ends a lease. It is taken only with an explicit tick and the wording version
/// that was shown, can be changed until the offer closes, and the server works out the rate. A reason for leaving is optional and is never shown to roommates.
/// </summary>
public static class LivingRenewalRules
{
    public const string Stay = "STAY", Transfer = "TRANSFER", Upgrade = "UPGRADE", Leave = "LEAVE";

    public static readonly IReadOnlyList<RenewalAnswer> Answers =
    [
        new(Stay, "Stay in my bed", "Keep the same bed in the same home for another term."),
        new(Transfer, "Move to another home here", "Ask to move to a different home in the same building. The property team confirms what is free."),
        new(Upgrade, "Upgrade my room", "Ask for a larger room or a private bathroom. The property team confirms what is free."),
        new(Leave, "Move out when my lease ends", "You will not renew. Your current lease and its end date do not change."),
    ];

    public static readonly IReadOnlyList<RenewalExitReason> ExitReasons =
    [
        new("GRADUATING", "I am graduating or leaving school"), new("PRICE", "The price"), new("MAINTENANCE", "Repairs and upkeep"),
        new("LOCATION", "The location"), new("ROOMMATES", "Roommates"), new("OTHER", "Something else"),
    ];

    public const string Wording = "I understand this records what I intend to do. It does not sign or end a lease, and the property team will confirm the next step with me.";
    public const string Note = "Rents are per month and are the figures in your offer. Nothing is signed or paid here. You can change your answer until the offer closes, and the rate is the one for the day you answer.";
    public const string GroupNote = "You can see who in your household has answered, never what they answered or why.";

    public static bool IsAnswer(string? code) => Answers.Any(a => a.Code == code);

    /// <summary>The monthly rent an answer carries on a day, or null for leaving.</summary>
    public static decimal? Rent(string answer, RenewalTerms t, DateOnly today) => answer switch
    {
        Stay => today <= t.EarlyBy ? t.EarlyRent : t.StandardRent,
        Transfer => t.TransferRent,
        Upgrade => t.UpgradeRent,
        _ => null,
    };

    /// <summary>CLOSED after the closing day, else DECIDED once answered, else OPEN.</summary>
    public static string Status(DateOnly closesOn, DateOnly today, bool answered) => today > closesOn ? "CLOSED" : answered ? "DECIDED" : "OPEN";

    public static (string Field, string Message)? Check(string? answer, string? reason, bool confirmed, string? wordingVersion)
    {
        if (!IsAnswer(answer)) return ("answer", "Choose one of the answers.");
        if (!string.IsNullOrEmpty(reason) && (answer != Leave || ExitReasons.All(r => r.Code != reason))) return ("reason", "A reason is only for moving out, from the list.");
        if (!confirmed) return ("confirmed", "Tick the box to say you understand before you send your answer.");
        if (wordingVersion != LivingRenewalParameters.WordingVersion) return ("confirmed", "The wording changed after you opened it. Reload, read it again, then confirm.");
        return null;
    }
}
