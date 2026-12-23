namespace CampusInsights.Api.Domain;

public sealed record SeasonRule(string Code, string Title, string Description, int ShockPercent, int DefaultWeeks);

public sealed record LeverRule(string Code, string Label, string Unit, decimal Min, decimal Max, decimal Standard);

/// <summary>The seasons that can be played and the choices a player has (industry expansion V7a). The constants are starting values and untuned.</summary>
public static class SeasonCatalog
{
    public const string LeaseUp = "LEASEUP";
    public const string Rent = "RENT";
    public const string Concession = "CONCESSION";
    public const string FollowUp = "FOLLOWUP";
    public const string Hours = "HOURS";

    public const int MinWeeks = 2;
    public const int MaxWeeks = 12;

    public static readonly IReadOnlyList<SeasonRule> All =
    [
        new(LeaseUp, "Lease-up crunch", "Demand for the coming fall falls, and weekly signings with it, unless something is done.", 15, 8),
    ];

    public static readonly IReadOnlyList<LeverRule> Levers =
    [
        new(Rent, "Asking rent change", "%", -5, 8, 0),
        new(Concession, "Concession per new lease", "$", 0, 600, 0),
        new(FollowUp, "Follow-up speed (0 slow, 1 standard, 2 fast)", "", 0, 2, 1),
        new(Hours, "Extra leasing hours a week", "h", 0, 40, 0),
    ];

    public static SeasonRule? Find(string code) => All.FirstOrDefault(s => s.Code == code);
    public static LeverRule? Lever(string code) => Levers.FirstOrDefault(l => l.Code == code);
}
