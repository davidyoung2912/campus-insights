namespace CampusInsights.Api.Domain;

/// <summary>A season. Leasing seasons move the coming fall's signings; the others add work that the chosen staffing gets through.</summary>
public sealed record SeasonRule(string Code, string Title, string Description, int ShockPercent, int DefaultWeeks, bool Leasing);

public sealed record LeverRule(string Code, string Label, string Unit, decimal Min, decimal Max, decimal Standard);

/// <summary>The seasons that can be played and the choices a player has (industry expansion V7a and V7g). The constants are starting values and untuned.</summary>
public static class SeasonCatalog
{
    public const string LeaseUp = "LEASEUP";
    public const string Storm = "STORM";
    public const string Turns = "TURNS";
    public const string RateShock = "RATESHOCK";
    public const string Enrolment = "ENROLMENT";

    public const string Rent = "RENT";
    public const string Concession = "CONCESSION";
    public const string FollowUp = "FOLLOWUP";
    public const string Hours = "HOURS";
    public const string Crews = "CREWS";

    public const int MinWeeks = 2;
    public const int MaxWeeks = 12;

    public static readonly IReadOnlyList<SeasonRule> All =
    [
        new(LeaseUp, "Lease-up crunch", "Demand for the coming fall falls, and weekly signings with it, unless something is done.", 15, 8, true),
        new(Storm, "Storm week", "A storm brings urgent work orders. Staff hours and outside crews decide how fast they are cleared, and what that costs.", 0, 2, false),
        new(Turns, "Turn weekend", "Many units must be turned at once. Staff hours and outside crews decide how many are ready in time.", 0, 2, false),
        new(RateShock, "Rate shock", "Utility and insurance costs rise. A rent change can answer some of it, at the price of signings.", 0, 8, true),
        new(Enrolment, "Enrolment fall", "The university admits fewer students, and demand for the coming fall drops sharply.", 30, 8, true),
    ];

    public static readonly IReadOnlyList<LeverRule> Levers =
    [
        new(Rent, "Asking rent change", "%", -5, 8, 0),
        new(Concession, "Concession per new lease", "$", 0, 600, 0),
        new(FollowUp, "Follow-up speed (0 slow, 1 standard, 2 fast)", "", 0, 2, 1),
        new(Hours, "Extra staff hours a week", "h", 0, 40, 0),
        new(Crews, "Call in outside crews (0 no, 1 yes)", "", 0, 1, 0),
    ];

    public static SeasonRule? Find(string code) => All.FirstOrDefault(s => s.Code == code);
    public static LeverRule? Lever(string code) => Levers.FirstOrDefault(l => l.Code == code);

    /// <summary>The choices that do something in a season.</summary>
    public static IReadOnlyList<LeverRule> LeversFor(string season) =>
        Find(season) is { Leasing: false } ? Levers.Where(l => l.Code is Hours or Crews).ToList() : Levers.Where(l => l.Code != Crews).ToList();
}
