namespace CampusInsights.Api.Domain;

/// <summary>Pure rules for following an action through and for frozen snapshots (expansion batch 2).</summary>
public static class FollowThroughRules
{
    /// <summary>The measures an action may name, with the label and unit shown. PERCENT values are ratios.</summary>
    public static readonly IReadOnlyDictionary<string, (string Label, string Unit)> Measures = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
    {
        ["LEASED_OCCUPANCY"] = ("Leased occupancy", "PERCENT"),
        ["PHYSICAL_OCCUPANCY"] = ("Physical occupancy", "PERCENT"),
        ["RESIDENT_PAST_DUE"] = ("Resident balances past due", "CURRENCY"),
        ["OPEN_WORK_ORDERS"] = ("Open work orders", "COUNT"),
    };
    public const int FirstCheckDays = 30;
    public const int SecondCheckDays = 90;

    public static readonly IReadOnlySet<string> TeamRoles = new HashSet<string>(StringComparer.Ordinal) { "PROPERTY_MANAGER", "REGIONAL_MANAGER", "LEASING_MANAGER", "FACILITIES", "FINANCE" };

    public const int MaxNote = 300;
    public const int MaxQuestion = 500;
    public const int MaxAnswer = 1000;
    public const int MaxSnapshotTitle = 120;
    public const int MaxSnapshotRows = 500;

    /// <summary>
    /// Only pages whose figures are bounded by property access can be frozen: a reader must hold every property the author could see, so a snapshot never widens anyone's view.
    /// Pages reached through project, partnership or vehicle grants are left out.
    /// </summary>
    public static readonly IReadOnlySet<string> SnapshotDashboards = new HashSet<string>(StringComparer.Ordinal) { "leasing", "regional", "finance", "facilities", "marketing", "procurement" };

    /// <summary>The date a check falls due, or null when that day has not arrived.</summary>
    public static DateOnly? CheckDate(DateOnly baseline, int days, DateOnly today) => baseline.AddDays(days) <= today ? baseline.AddDays(days) : null;
}
