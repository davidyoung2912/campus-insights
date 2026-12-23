using CampusInsights.Api.Auth;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain;

public sealed record PlannerInputRule(string Name, string Label, int Value, int Min, int Max);

/// <summary>A planner: who may see its proposal, who may accept it, and what a person may enter.</summary>
public sealed record PlannerRule(string Code, string Title, string Owner, string Description, string[] ReadPermissions, string AcceptPermission, bool NeedsProperty, PlannerInputRule[] Inputs);

public static class PlannerCatalog
{
    public const string Rooms = "rooms";
    public const string Turns = "turns";
    public const string MoveDays = "movedays";
    public const string Technician = "technician";
    public const string Capital = "capital";
    public const string Vendor = "vendor";

    public static readonly IReadOnlyList<PlannerRule> All =
    [
        new(Rooms, "Room assignment", "Property Manager", "Proposes a bed for everyone signed for next fall.", [PermissionCodes.LeasingRead], PermissionCodes.ActionsWrite, true, []),
        new(Turns, "Turn schedule", "Facilities", "Orders unit turns across crews against move-in dates.", [PermissionCodes.OperationsRead], PermissionCodes.TurnsWork, true,
            [new("crews", "Crews available", PlannerDefaults.Crews, 1, 20)]),
        new(MoveDays, "Move weekend", "Property Manager", "Desk staff for each arrival slot of the next move day.", [PermissionCodes.OperationsRead], PermissionCodes.ActionsWrite, true,
            [new("perStaff", "Arrivals a person can take in an hour", PlannerDefaults.ArrivalsPerStaffPerHour, 1, 60)]),
        new(Technician, "Technician day", "Facilities", "Orders open work by building.", [PermissionCodes.OperationsRead], PermissionCodes.TurnsWork, true,
            [new("perDay", "Jobs a day", PlannerDefaults.JobsPerDay, 1, 40)]),
        new(Capital, "Capital allocation", "Asset Manager", "Which capital requests a budget would fund.", [PermissionCodes.FinanceRead], PermissionCodes.PlanReview, false,
            [new("budget", "Budget", PlannerDefaults.CapitalBudget, 1000, 100_000_000)]),
        new(Vendor, "Vendor award", "Procurement", "A choice among the quotes on open work.", [PermissionCodes.OperationsRead], PermissionCodes.ActionsWrite, true, []),
    ];

    public static PlannerRule? Find(string? code) => All.FirstOrDefault(p => p.Code == code);

    /// <summary>The entered values, or each starting value; anything out of range is an error for that input.</summary>
    public static (Dictionary<string, int> Values, Dictionary<string, string[]> Errors) Read(PlannerRule rule, IReadOnlyDictionary<string, string?>? input)
    {
        var values = new Dictionary<string, int>(StringComparer.Ordinal);
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var i in rule.Inputs)
        {
            var text = input?.GetValueOrDefault(i.Name);
            if (string.IsNullOrWhiteSpace(text)) values[i.Name] = i.Value;
            else if (int.TryParse(text, out var n) && n >= i.Min && n <= i.Max) values[i.Name] = n;
            else errors[i.Name] = [$"{i.Label}: a whole number from {i.Min} to {i.Max}."];
        }
        return (values, errors);
    }
}
