using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Investor and legal (Phase 12 part 4). A vehicle is addressed by its public id; amounts and counts are measures, never keys. A figure without a value is null, never 0.

public sealed record InvestorVehicleData(Guid VehicleId, string VehicleCode, string VehicleName, string TypeCode, DateOnly? ReportedAsOf, string? CurrencyCode, decimal? Committed, decimal? Contributed,
    decimal IncomeDistributed, decimal CapitalDistributed, decimal Distributed, MetricResult ContributedShare, MetricResult DistributionsToPaidIn);

public sealed record InvestorTotalsData(MetricResult ContributedShare, MetricResult DistributionsToPaidIn, string? CurrencyCode, decimal? Committed, decimal? Contributed, decimal? Distributed, int VehicleCount,
    int VehiclesWithPosition);

public sealed record InvestorVehiclesData(DateOnly AsOfDate, InvestorTotalsData Totals, string Basis, IReadOnlyList<InvestorVehicleData> Vehicles);

public sealed record LegalObligationData(string Code, string Name, string CategoryCode, DateOnly DueDate, string StatusCode, string EvidenceStatusCode, string OwnerRoleCode, bool IsComplete, bool IsOverdue,
    bool IsDueSoon);

public sealed record LegalVehicleData(Guid VehicleId, string VehicleCode, string VehicleName, string TypeCode, int DueToDate, int CompletedToDate, int OpenObligations, int OverdueObligations,
    int DueSoonObligations, int EvidenceIncomplete, MetricResult Completion, IReadOnlyList<LegalObligationData> Obligations);

public sealed record LegalTotalsData(MetricResult Completion, int VehicleCount, int OpenObligations, int OverdueObligations, int DueSoonObligations, int EvidenceIncomplete);

public sealed record LegalRegisterData(DateOnly AsOfDate, LegalTotalsData Totals, string Basis, IReadOnlyList<LegalVehicleData> Vehicles);

public static class InvestorLegalMapper
{
    public const string InvestorBasis = "Contributed and committed capital come from the latest commitment snapshot on or before the as-of date; distributions are those dated on or before it. Totals cover only the vehicles with a snapshot and are never added across currencies. Distributions to paid-in capital is realised only. Figures are synthetic.";
    public const string LegalBasis = "The register holds obligation dates, owners and statuses only: no document content and no interpretation, and it is not legal advice. An obligation is complete only when its work and its evidence are both complete or accepted; the rate covers obligations due on or before the as-of date. Figures are synthetic.";

    public static InvestorVehicleData Map(VehicleResult r)
    {
        var v = r.Vehicle;
        return new InvestorVehicleData(v.VehicleId, v.VehicleCode, v.VehicleName, v.TypeCode, v.ReportedAsOf, v.CurrencyCode, v.Committed, v.Contributed, v.IncomeDistributed, v.CapitalDistributed, v.Distributed,
            MetricMapper.Map(r.ContributedShare), MetricMapper.Map(r.DistributionsToPaidIn));
    }

    public static InvestorTotalsData Map(InvestorTotals t) =>
        new(MetricMapper.Map(t.ContributedShare), MetricMapper.Map(t.DistributionsToPaidIn), t.CurrencyCode, t.Committed, t.Contributed, t.Distributed, t.VehicleCount, t.VehiclesWithPosition);

    public static LegalObligationData Map(LegalObligationResult o) => new(o.Code, o.Name, o.CategoryCode, o.DueDate, o.StatusCode, o.EvidenceStatusCode, o.OwnerRoleCode, o.IsComplete, o.IsOverdue, o.IsDueSoon);

    public static LegalVehicleData Map(LegalVehicleResult r)
    {
        var v = r.Vehicle;
        return new LegalVehicleData(v.VehicleId, v.VehicleCode, v.VehicleName, v.TypeCode, v.DueToDate, v.CompletedToDate, v.OpenCount, v.OverdueCount, v.DueSoonCount, v.EvidenceIncompleteCount,
            MetricMapper.Map(r.Completion), r.Obligations.Select(o => Map(o)).ToList());
    }

    public static LegalTotalsData Map(LegalTotals t) => new(MetricMapper.Map(t.Completion), t.VehicleCount, t.OpenCount, t.OverdueCount, t.DueSoonCount, t.EvidenceIncompleteCount);
}
