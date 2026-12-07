using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Exception and action analytics (Phase 12.5 part C). Every id is a public GUID; no exception, action or person is identified.

public sealed record EnterprisePropertyData(PropertyRef Property, bool HasData, int OpenExceptions, int OpenWithoutEstimate, MetricResult Exposure, int OverdueActions, MetricResult ActionOverdueRate,
    MetricResult TimeToAcknowledge, MetricResult TimeToResolve);

public sealed record ExceptionsAndActionsData(DateOnly AsOfDate, DateOnly PeriodStart, DateOnly PeriodEnd, string CurrencyCode, string Basis, IReadOnlyList<MetricResult> Metrics, int OpenExceptions,
    int OpenWithoutEstimate, int OpenActionsWithDue, int OverdueActions, int AcknowledgedInPeriod, int ResolvedInPeriod, int PropertiesInScope, int PropertiesWithData,
    IReadOnlyList<EnterprisePropertyData> Properties);
