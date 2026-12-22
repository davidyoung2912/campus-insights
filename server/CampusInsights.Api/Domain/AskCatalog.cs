namespace CampusInsights.Api.Domain;

/// <summary>Something a resident can ask of the office (industry expansion V2l). Each becomes a record on the Insights review that handles it; nothing changes until a person there acts.</summary>
public sealed record AskKind(string Code, string Label, string ReviewCode, string[] Choices);

public static class AskCatalog
{
    public static readonly IReadOnlyList<AskKind> Resident =
    [
        new("ARRIVAL_CONFIRM", "I am arriving as planned", "changes", []),
        new("CANCEL_REQUEST", "Ask to cancel my lease", "changes", ["TRANSFER_SCHOOL", "PERSONAL", "FINANCIAL", "OTHER"]),
        new("MATCH_PREFS", "My roommate preferences", "assignments", ["QUIET", "SOCIAL", "EARLY_RISER", "NIGHT_OWL"]),
        new("ROOM_ASK", "Ask to change room", "assignments", ["NOISE", "ROOMMATE", "ACCESSIBILITY", "OTHER"]),
        new("ADDON_ASK", "Ask for parking, a pet, furniture or storage", "addons", ["PARKING", "PET", "FURNITURE", "STORAGE"]),
        new("ACCOMMODATION_ASK", "Ask for an accommodation", "accommodations", ["GROUND_FLOOR", "ACCESSIBLE_ROOM", "ASSISTANCE_ANIMAL", "OTHER"]),
        new("LOCKOUT_REPORT", "I am locked out", "access", []),
        new("LOST_FOB", "I lost my key or fob", "access", []),
    ];

    /// <summary>Why a lead did not go ahead; the warehouse history uses the same codes.</summary>
    public static readonly IReadOnlyList<string> LossReasons = ["PRICE", "LOCATION", "NO_REPLY", "CHOSE_ELSEWHERE", "PLANS_CHANGED", "NO_AVAILABILITY"];

    public static AskKind? Find(string? code) => Resident.FirstOrDefault(k => k.Code == code);
}
