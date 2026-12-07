namespace CampusInsights.Api.Metrics;

/// <summary>Untuned starting values for the legal obligation register (listed in <c>docs/kpi-fixtures.md</c> section 18).</summary>
public static class LegalParameters
{
    /// <summary>An open obligation is "due soon" when it falls due within this many days after the as-of date.</summary>
    public const int DueSoonDays = 30;
}

public sealed record LegalVehicleFact(Guid VehicleId, string VehicleCode, string VehicleName, string TypeCode, int DueToDate, int CompletedToDate, int OpenCount, int OverdueCount, int DueSoonCount,
    int EvidenceIncompleteCount);

/// <summary>One register entry: dates, owner and statuses only. There is no document content and no interpretation of any term.</summary>
public sealed record LegalObligationFact(Guid VehicleId, string Code, string Name, string CategoryCode, DateOnly DueDate, string StatusCode, string EvidenceStatusCode, string OwnerRoleCode);

public sealed record LegalFacts(IReadOnlyList<LegalVehicleFact> Vehicles, IReadOnlyList<LegalObligationFact> Obligations);

public sealed record LegalObligationResult(string Code, string Name, string CategoryCode, DateOnly DueDate, string StatusCode, string EvidenceStatusCode, string OwnerRoleCode, bool IsComplete, bool IsOverdue,
    bool IsDueSoon);

public sealed record LegalVehicleResult(LegalVehicleFact Vehicle, MetricValue Completion, IReadOnlyList<LegalObligationResult> Obligations);

public sealed record LegalTotals(MetricValue Completion, int VehicleCount, int OpenCount, int OverdueCount, int DueSoonCount, int EvidenceIncompleteCount);

/// <summary>
/// Legal obligation register calculations. Pure. An obligation is complete only when its status AND its evidence are complete or accepted (the same rule as partnership obligations, which it reuses).
/// LEG-001 is a ratio of sums over the obligations due on or before the as-of date; none due means no value, never 0 or 100.
/// </summary>
public static class LegalCalculator
{
    public static LegalObligationResult Obligation(LegalObligationFact o, DateOnly asOf)
    {
        var complete = PartnershipCalculator.IsComplete(o.StatusCode, o.EvidenceStatusCode);
        return new LegalObligationResult(o.Code, o.Name, o.CategoryCode, o.DueDate, o.StatusCode, o.EvidenceStatusCode, o.OwnerRoleCode, complete, !complete && o.DueDate < asOf,
            !complete && o.DueDate >= asOf && o.DueDate <= asOf.AddDays(LegalParameters.DueSoonDays));
    }

    public static MetricValue Completion(int completed, int due) => MetricValue.Ratio(MetricRegistry.LegalObligationCompletion, completed, due);

    /// <summary>The vehicles, those with the most overdue obligations first, then by code.</summary>
    public static IReadOnlyList<LegalVehicleResult> Vehicles(LegalFacts facts, DateOnly asOf) =>
        facts.Vehicles
            .Select(v => new LegalVehicleResult(v, Completion(v.CompletedToDate, v.DueToDate),
                facts.Obligations.Where(o => o.VehicleId == v.VehicleId).Select(o => Obligation(o, asOf)).OrderBy(o => o.DueDate).ThenBy(o => o.Code, StringComparer.Ordinal).ToList()))
            .OrderByDescending(r => r.Vehicle.OverdueCount).ThenBy(r => r.Vehicle.VehicleCode, StringComparer.Ordinal).ToList();

    public static LegalTotals Totals(IReadOnlyList<LegalVehicleResult> vehicles) =>
        new(Completion(vehicles.Sum(v => v.Vehicle.CompletedToDate), vehicles.Sum(v => v.Vehicle.DueToDate)), vehicles.Count, vehicles.Sum(v => v.Vehicle.OpenCount), vehicles.Sum(v => v.Vehicle.OverdueCount),
            vehicles.Sum(v => v.Vehicle.DueSoonCount), vehicles.Sum(v => v.Vehicle.EvidenceIncompleteCount));
}
