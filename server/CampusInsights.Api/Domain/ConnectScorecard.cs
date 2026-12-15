namespace CampusInsights.Api.Domain;

/// <summary>
/// The agreed measures of a Campus Connect partner scorecard (CON3, docs/campus-ecosystem-plan.md section 9), pure. Each measure has a definition and a source note, and its value
/// passes through <see cref="ConnectSuppression"/> before it leaves, so a small group is never shown. A value that cannot be shown is null with a reason, never 0.
/// </summary>
public static class ConnectScorecard
{
    public const string RentableBeds = "RENTABLE_BEDS", LeasedBeds = "LEASED_BEDS", VacantBeds = "VACANT_BEDS", LeasedOccupancy = "LEASED_OCCUPANCY";

    /// <summary>The count is too small to show (or would give a small count away).</summary>
    public const string Suppressed = "SUPPRESSED";
    /// <summary>The property has no operating snapshot on or before the date.</summary>
    public const string NoData = "NO_DATA";

    public const string UnitBeds = "BEDS", UnitRatio = "RATIO";

    public sealed record Measure(string Code, string Name, string Unit, string Definition, string Source);

    /// <summary>A computed value: Number is null when HiddenReason says why it is not shown.</summary>
    public sealed record Value(string Code, decimal? Number, string? HiddenReason);

    private const string Snapshot = "The property's latest operating snapshot on or before the as-of date.";

    public static readonly IReadOnlyList<Measure> Measures =
    [
        new(RentableBeds, "Rentable beds", UnitBeds, "Beds the property can let.", Snapshot),
        new(LeasedBeds, "Leased beds", UnitBeds, "Rentable beds with an executed lease on the snapshot date.", Snapshot),
        new(VacantBeds, "Vacant beds", UnitBeds, "Rentable beds less leased beds.", Snapshot),
        new(LeasedOccupancy, "Leased occupancy", UnitRatio, "Leased beds divided by rentable beds, a ratio of sums.", Snapshot),
    ];

    public static Measure? Find(string code) => Measures.FirstOrDefault(m => m.Code == code);

    /// <summary>
    /// The four values from the property's bed counts. No snapshot (either count missing) gives NO_DATA for all four. Otherwise the suppression rule decides each one; the occupancy ratio
    /// is shown only when both leased and vacant beds are.
    /// </summary>
    public static IReadOnlyList<Value> Compute(int? rentable, int? leased)
    {
        if (rentable is not { } r || leased is not { } l) return Measures.Select(m => new Value(m.Code, null, NoData)).ToList();
        var g = ConnectSuppression.Apply(r, l);
        static Value V(string code, decimal? n) => new(code, n, n is null ? Suppressed : null);
        return [V(RentableBeds, g.Rentable), V(LeasedBeds, g.Leased), V(VacantBeds, g.Vacant), V(LeasedOccupancy, g.Occupancy)];
    }
}

/// <summary>
/// Rules for the reporting packages a partner receives (CON3), pure. A package goes through the same approval statuses as an outside report (<see cref="ReportApproval"/>): DRAFT,
/// PENDING_APPROVAL, APPROVED or REJECTED. A partner sees an APPROVED package only; an approval needs someone other than the author.
/// </summary>
public static class ConnectPackageRules
{
    public const int TitleMax = 120;
    public const int NoteMax = 200;

    public static string? TitleProblem(string? title)
    {
        var t = title?.Trim();
        if (string.IsNullOrEmpty(t)) return "Give the package a title.";
        if (t.Length > TitleMax) return $"The title can be at most {TitleMax} characters.";
        return t.Any(ch => char.IsControl(ch) || ch is '<' or '>') ? "The title can use plain letters, numbers and punctuation only." : null;
    }

    public static string? NoteProblem(string? note)
    {
        var t = note?.Trim();
        if (string.IsNullOrEmpty(t)) return null;
        if (t.Length > NoteMax) return $"The note can be at most {NoteMax} characters.";
        return t.Any(ch => char.IsControl(ch) || ch is '<' or '>') ? "The note can use plain letters, numbers and punctuation only." : null;
    }

    /// <summary>Only an approved package reaches a partner. A draft, a waiting one and a rejected one never do.</summary>
    public static bool PartnerMaySee(string status) => status == ReportApproval.Approved;

    /// <summary>Why a package cannot be made for an agreement now, or null: its access must be in force and it must permit viewing reporting packages.</summary>
    public static string? CreateProblem(string state, IEnumerable<(string Product, string Action)> entitlements)
    {
        if (!ConnectRules.InForce(state)) return ConnectRules.Reason(state) ?? "Access under this agreement is not in force.";
        return ConnectRules.Permits(state, entitlements, ConnectRules.ReportPackage, ConnectRules.View) ? null : "This agreement does not permit reporting packages.";
    }

    public static string StatusLabel(string status) => status switch
    {
        ReportApproval.Draft => "Draft",
        ReportApproval.Pending => "Waiting for approval",
        ReportApproval.Approved => "Approved and shared",
        ReportApproval.Rejected => "Sent back",
        _ => status,
    };
}
