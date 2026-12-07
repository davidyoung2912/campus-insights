using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Expense and vendor analytics (Phase 12.5 part D). Every id is a public GUID; vendors are identified by their business code, work orders are counted and never listed. A figure that cannot be worked
// out has a null value and a reason, never 0. PERCENT is a ratio as a decimal (EXP-008 is signed: positive is over budget).

public sealed record VendorData(string VendorCode, string VendorName, string VendorCategoryCode, decimal Spend, MetricResult Share, int CompletedWorkOrders, MetricResult SlaCompliance);

public sealed record ExpensePropertyData(PropertyRef Property, bool HasData, MetricResult UtilityCostPerBed, MetricResult ControllableVariance, decimal ControllableActual, decimal ControllableBudget);

public sealed record ExpenseSummaryData(DateOnly AsOfDate, DateOnly PeriodStart, DateOnly PeriodEnd, string CurrencyCode, string ExpenseBasis, IReadOnlyList<MetricResult> Metrics, decimal ControllableActual,
    decimal ControllableBudget, decimal UtilityActual, int ClosedMonths, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<ExpensePropertyData> Properties);

public sealed record VendorPerformanceData(DateOnly AsOfDate, DateOnly PeriodStart, DateOnly PeriodEnd, string CurrencyCode, string VendorBasis, IReadOnlyList<MetricResult> Metrics, decimal TotalSpend,
    int TopVendorCount, int VendorCount, IReadOnlyList<VendorData> Vendors);

/// <summary>Maps expense and vendor results to contract shapes. It copies calculator results and adds no number of its own.</summary>
public static class ExpenseMapper
{
    public static VendorData Map(VendorResult v) =>
        new(v.VendorCode, v.VendorName, v.VendorCategoryCode, v.Spend, MetricMapper.Map(v.Share), v.Completed, MetricMapper.Map(v.SlaCompliance));

    public static ExpensePropertyData Map(ExpensePropertyResult p) =>
        new(PipelineMapper.Ref(p.Property), p.HasData, MetricMapper.Map(p.UtilityCost), MetricMapper.Map(p.ControllableVariance), p.ControllableActual, p.ControllableBudget);
}
