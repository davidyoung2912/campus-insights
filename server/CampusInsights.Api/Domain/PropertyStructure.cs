namespace CampusInsights.Api.Domain;

/// <summary>
/// Pure rules for the structure of a property (Phase 16 part E): lifecycle state history (POR-008, DAT-004), site configuration (POR-006), annual targets (POR-007) and who may see a legal
/// entity's name (POR-003). Ranges and limits are starting values.
/// </summary>
public static class PropertyStructure
{
    public static readonly IReadOnlyList<string> LifecycleStates = ["ACQUISITION", "DEVELOPMENT", "LEASE_UP", "STABILIZED", "REPOSITIONING", "DISPOSITION", "OTHER"];

    public const string OnCampus = "ON_CAMPUS";
    public const string OffCampus = "OFF_CAMPUS";
    public const string MixedUse = "MIXED_USE";
    public const string ScatteredSite = "SCATTERED_SITE";
    public const string Unknown = "UNKNOWN";

    /// <summary>How far ahead a lifecycle change may be dated, in days.</summary>
    public const int MaxFutureDays = 365;
    public const int MaxNoteLength = 300;

    public sealed record TargetMetric(string Code, string Name, string Unit, decimal Min, decimal Max);

    /// <summary>The measures an annual target can be set on. Percentages are 0 to 100; NOI is a currency amount.</summary>
    public static readonly IReadOnlyList<TargetMetric> TargetMetrics =
    [
        new("OCC-005", "Physical occupancy", "PERCENT", 0, 100),
        new("OCC-006", "Preleasing percentage", "PERCENT", 0, 100),
        new("FIN-003", "Net operating income", "CURRENCY", 0, 1_000_000_000),
    ];

    public static TargetMetric? Metric(string? code) => TargetMetrics.FirstOrDefault(m => string.Equals(m.Code, code, StringComparison.OrdinalIgnoreCase));

    public readonly record struct SitePart(string SiteType, int Beds);

    /// <summary>
    /// A property with more than one site is scattered-site; with one site it is that site's type; with none it is unknown. The beds of its sites should add up to its capacity.
    /// </summary>
    public static string Configuration(IReadOnlyList<SitePart> sites) => sites.Count switch
    {
        0 => Unknown,
        1 => sites[0].SiteType,
        _ => ScatteredSite,
    };

    public static bool BedsReconcile(IReadOnlyList<SitePart> sites, int capacity) => sites.Count > 0 && sites.Sum(s => s.Beds) == capacity;

    /// <summary>A hierarchy or status row is in effect on a date when it started on or before it and has not ended before it.</summary>
    public static bool InEffect(DateOnly start, DateOnly? end, DateOnly asOf) => start <= asOf && (end is null || end.Value >= asOf);

    public static bool IsState(string? code) => code is not null && LifecycleStates.Contains(code, StringComparer.Ordinal);

    /// <summary>Why a lifecycle change cannot be recorded, by field, or an empty map. The new state starts the day given and ends the one before it.</summary>
    public static IReadOnlyDictionary<string, string> LifecycleProblems(string? state, DateOnly? date, string? note, string? currentState, DateOnly? currentStart, DateOnly today)
    {
        var e = new Dictionary<string, string>();
        if (!IsState(state)) e["stateCode"] = "Use one of: " + string.Join(", ", LifecycleStates) + ".";
        else if (state == currentState) e["stateCode"] = "The property is already in that state.";
        if (date is not { } d) e["effectiveDate"] = "A start date is required.";
        else if (currentStart is { } cs && d <= cs) e["effectiveDate"] = $"The date must be after the current state started on {cs:yyyy-MM-dd}.";
        else if (d > today.AddDays(MaxFutureDays)) e["effectiveDate"] = $"The date can be at most {MaxFutureDays} days ahead.";
        if (note is { Length: > MaxNoteLength }) e["note"] = $"Keep the note to {MaxNoteLength} characters.";
        return e;
    }

    public static IReadOnlyDictionary<string, string> TargetProblems(string? metricCode, decimal? value, string? yearCode)
    {
        var e = new Dictionary<string, string>();
        var m = Metric(metricCode);
        if (m is null) e["metricCode"] = "Use one of: " + string.Join(", ", TargetMetrics.Select(t => t.Code)) + ".";
        if (value is not { } v) e["targetValue"] = "A target value is required.";
        else if (m is not null && (v < m.Min || v > m.Max)) e["targetValue"] = $"The target must be between {m.Min:0.##} and {m.Max:0.##}.";
        if (string.IsNullOrWhiteSpace(yearCode) || yearCode.Length > 20) e["academicYearCode"] = "Give an academic year such as 2026-27.";
        return e;
    }

    /// <summary>A legal entity's name is confidential unless the entity is marked open or the caller may read investor or legal records.</summary>
    public static bool LegalEntityVisible(bool isConfidential, IReadOnlySet<string> permissions) =>
        !isConfidential || permissions.Contains("INVESTOR.READ") || permissions.Contains("LEGAL.READ");

    /// <summary>A target is decided by someone other than the person who proposed it.</summary>
    public static bool MayDecideTarget(long deciderKey, long proposerKey) => deciderKey != proposerKey;
}
