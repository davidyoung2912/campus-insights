using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Partnerships (Phase 12). An agreement is addressed by its public id; counts are counts, never keys. A figure without a value is null, never 0.

public sealed record ObligationData(string Code, string Name, DateOnly DueDate, string StatusCode, string EvidenceStatusCode, string OwnerRoleCode, bool IsComplete, bool IsOverdue, bool IsDueSoon);

public sealed record AgreementData(Guid AgreementId, string AgreementCode, string UniversityName, PropertyRef Property, string TypeCode, string StatusCode, DateOnly EffectiveStartDate, DateOnly? EffectiveEndDate,
    int DueInPeriod, int CompletedInPeriod, int OpenObligations, int OverdueObligations, int DueSoonObligations, int EvidenceIncomplete, MetricResult Completion);

public sealed record AgreementDetailData(AgreementData Agreement, IReadOnlyList<ObligationData> Obligations, string Basis);

public sealed record PartnershipTotalsData(MetricResult Completion, int AgreementCount, int OpenObligations, int OverdueObligations, int DueSoonObligations, int EvidenceIncomplete);

public sealed record PartnershipsData(DateOnly FromDate, DateOnly ToDate, PartnershipTotalsData Totals, string Basis, IReadOnlyList<AgreementData> Agreements);

public static class PartnershipMapper
{
    public const string Basis = "An obligation is complete only when its work and its evidence are both complete or accepted. The completion rate covers the obligations due in the period and on or before the as-of date; an agreement with none due has no rate. Agreement terms are assumptions for this synthetic demonstration.";

    public static ObligationData Map(ObligationResult o) => new(o.Code, o.Name, o.DueDate, o.StatusCode, o.EvidenceStatusCode, o.OwnerRoleCode, o.IsComplete, o.IsOverdue, o.IsDueSoon);

    public static AgreementData Map(AgreementResult r)
    {
        var a = r.Agreement;
        return new AgreementData(a.AgreementId, a.AgreementCode, a.UniversityName, new PropertyRef(a.PropertyId, a.PropertyCode, a.PropertyName), a.TypeCode, a.StatusCode, a.EffectiveStart, a.EffectiveEnd,
            a.DueInPeriod, a.CompletedInPeriod, a.OpenCount, a.OverdueCount, a.DueSoonCount, a.EvidenceIncompleteCount, MetricMapper.Map(r.Completion));
    }

    public static PartnershipTotalsData Map(PartnershipTotals t) => new(MetricMapper.Map(t.Completion), t.AgreementCount, t.OpenCount, t.OverdueCount, t.DueSoonCount, t.EvidenceIncompleteCount);
}
