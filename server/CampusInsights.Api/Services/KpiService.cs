using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public sealed record KpiRequest(DateOnly AsOf, string TermTypeCode, Guid? AcademicYearId, OccupancyFilter Filter);

public sealed record KpiResult(KpiDetailData Data, AnalyticsQuality Quality, bool HasValue, int? PropertiesInScope = null);

public interface IKpiService
{
    Task<KpiResult> DetailAsync(long userKey, IReadOnlySet<string> permissions, MetricDefinitionEntry definition, KpiRequest r, CancellationToken ct);
}

/// <summary>
/// One measure on one page: its figure and yardstick, its history, and each property's own figure. It composes the same services as the dashboards and calculates nothing of its own, so
/// scope is enforced where they enforce it. A caller without the measure's permission, and a measure with no breakdown here, get the definition and a sentence saying why.
/// </summary>
public sealed class KpiService(ILeasingService leasing, IOccupancyService occupancy, IFinanceService finance, IFacilitiesService facilities, ITargetStore targets, IClock clock) : IKpiService
{
    private const string NotHere = "This measure has no history or property breakdown here. Its figure is on your dashboard.";
    private const string NotYours = "Your role cannot see figures for this measure.";

    private static readonly HashSet<string> Occupancy = new(StringComparer.Ordinal)
    {
        MetricRegistry.TotalPhysicalInventory, MetricRegistry.RentableBeds, MetricRegistry.OfflineBeds, MetricRegistry.LeasedOccupancy, MetricRegistry.PhysicalOccupancy,
        MetricRegistry.PreleasingPercentage, MetricRegistry.AvailableBeds,
    };

    private static readonly HashSet<string> Leasing = new(StringComparer.Ordinal) { MetricRegistry.LeasingPace, MetricRegistry.TargetAttainment };
    private static readonly HashSet<string> Finance = new(StringComparer.Ordinal) { MetricRegistry.OperatingRevenue, MetricRegistry.OperatingExpenses, MetricRegistry.Noi, MetricRegistry.NoiMargin };
    private static readonly HashSet<string> Facilities = new(StringComparer.Ordinal) { MetricRegistry.OpenWorkOrders, MetricRegistry.WorkOrderBacklogAge, MetricRegistry.WorkOrderSlaCompliance, MetricRegistry.ReadyByDateRate };

    /// <summary>The measures with a history or a property breakdown here that these permissions open.</summary>
    public static IReadOnlyList<string> BrokenDown(IReadOnlySet<string> permissions)
    {
        var list = new List<string>();
        if (permissions.Contains(PermissionCodes.PortfolioRead) && permissions.Contains(PermissionCodes.LeasingRead)) list.AddRange(Occupancy.Concat(Leasing));
        if (permissions.Contains(PermissionCodes.FinanceRead)) list.AddRange(Finance);
        if (permissions.Contains(PermissionCodes.OperationsRead)) list.AddRange(Facilities);
        return list;
    }

    public async Task<KpiResult> DetailAsync(long userKey, IReadOnlySet<string> permissions, MetricDefinitionEntry definition, KpiRequest r, CancellationToken ct)
    {
        var code = definition.Code;
        var about = new KpiDefinitionData(code, definition.Name, definition.Definition, definition.Formula, definition.UnitCode, definition.OwnerRoleCode,
            MetricRegistry.IsCertified(definition.CertificationStatusCode) ? "CERTIFIED" : "UNCERTIFIED", definition.Version);
        bool Has(params string[] codes) => codes.All(permissions.Contains);

        if (Occupancy.Contains(code)) return Has(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead) ? await OccupancyAsync(userKey, about, r, ct) : Plain(about, NotYours);
        if (Leasing.Contains(code)) return Has(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead) ? await LeasingAsync(userKey, about, r, ct) : Plain(about, NotYours);
        if (Finance.Contains(code)) return Has(PermissionCodes.FinanceRead) ? await FinanceAsync(userKey, about, r, ct) : Plain(about, NotYours);
        if (Facilities.Contains(code)) return Has(PermissionCodes.OperationsRead) ? await FacilitiesAsync(userKey, about, r, ct) : Plain(about, NotYours);
        return Plain(about, NotHere);
    }

    private static KpiResult Plain(KpiDefinitionData about, string note) =>
        new(new KpiDetailData(about, null, [], [], Note: note), new AnalyticsQuality(MetricStatus.Current, new DataFreshness(DataStatuses.Illustrative), []), false);

    private static string Route(Guid propertyId) => DashboardBuilder.PropertyRoutePrefix + propertyId.ToString("D");

    /// <summary>Worst first, then by name.</summary>
    private static IReadOnlyList<KpiPropertyData> Ordered(IEnumerable<KpiPropertyData> rows) =>
        rows.OrderBy(p => YardstickStatuses.Rank(p.Yardstick.StatusCode)).ThenBy(p => p.PropertyName, StringComparer.Ordinal).ToList();

    private static KpiPropertyData Row(Guid id, string name, KpiMetric metric, string? route = null)
    {
        var filled = Yardsticks.Fill(metric);
        return new KpiPropertyData(id, name, filled.Value, filled.Yardstick!, route ?? Route(id));
    }

    private async Task<AcademicYearRef> YearAsync(KpiRequest r, CancellationToken ct) =>
        await leasing.ResolveYearAsync(r.AcademicYearId, r.TermTypeCode, r.AsOf, ct) ?? throw ApiException.NotFound();

    private async Task<KpiResult> OccupancyAsync(long userKey, KpiDefinitionData about, KpiRequest r, CancellationToken ct)
    {
        var code = about.Code;
        var year = await YearAsync(r, ct);
        var approved = (await targets.ApprovedAsync(userKey, clock.UtcNow, year.AcademicYearCode, ct)).Where(t => t.MetricCode == code).ToDictionary(t => t.PropertyId, t => t.TargetValue);
        decimal? Target(Guid id) => approved.TryGetValue(id, out var t) ? t : null;
        TargetPart Part(Guid id, MetricValue v) => new(v.Numerator, v.Denominator, Target(id));

        if (code == MetricRegistry.PreleasingPercentage)
        {
            var p = await occupancy.PreleasingAsync(userKey, r.AsOf, year.AcademicYearId, r.TermTypeCode, r.Filter, ct);
            var headline = Yardsticks.Fill(Yardsticks.WithTargets(DashboardBuilder.Metric(p.Preleasing, p.Status), p.Properties.Select(x => Part(x.Row.PropertyId, x.Value)).ToList()));
            var rows = p.Properties.Select(x => Row(x.Row.PropertyId, x.Row.PropertyName, Yardsticks.WithTargets(DashboardBuilder.Metric(x.Value, p.Status), [Part(x.Row.PropertyId, x.Value)])));
            return new KpiResult(new KpiDetailData(about, headline, [], Ordered(rows)), new AnalyticsQuality(p.Status, p.Freshness, p.Warnings), p.Preleasing.HasValue, p.PropertiesInScope);
        }

        MetricValue Pick(OccupancyMetricSet m) => code switch
        {
            MetricRegistry.TotalPhysicalInventory => m.TotalPhysicalInventory,
            MetricRegistry.RentableBeds => m.RentableBeds,
            MetricRegistry.OfflineBeds => m.OfflineBeds,
            MetricRegistry.LeasedOccupancy => m.LeasedOccupancy,
            MetricRegistry.PhysicalOccupancy => m.PhysicalOccupancy,
            _ => m.AvailableBeds,
        };
        var occ = await occupancy.OccupancyAsync(userKey, r.AsOf, r.Filter, ct);
        var trend = await occupancy.TrendAsync(userKey, r.AsOf, r.AsOf.AddMonths(-11), r.AsOf, r.Filter, ct);
        var metric = Yardsticks.Fill(Yardsticks.WithTargets(DashboardBuilder.Metric(Pick(occ.Metrics), occ.Status), occ.Properties.Select(p => Part(p.PropertyId, Pick(p.Metrics))).ToList()));
        var points = trend.Points.Select(p => new KpiTrendPointData(p.SnapshotDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Pick(p.Metrics).Value, metric.TargetValue)).ToList();
        var properties = occ.Properties.Select(p => Row(p.PropertyId, p.PropertyName, Yardsticks.WithTargets(DashboardBuilder.Metric(Pick(p.Metrics), occ.Status), [Part(p.PropertyId, Pick(p.Metrics))])));
        return new KpiResult(new KpiDetailData(about, metric, points, Ordered(properties), CompareLabel: metric.TargetValue is null ? null : "Approved target"),
            DashboardService.Merge([new AnalyticsQuality(occ.Status, occ.Freshness, occ.Warnings), new AnalyticsQuality(trend.Status, trend.Freshness, trend.Warnings)]),
            metric.Value is not null, occ.PropertiesInScope);
    }

    private async Task<KpiResult> LeasingAsync(long userKey, KpiDefinitionData about, KpiRequest r, CancellationToken ct)
    {
        var pace = about.Code == MetricRegistry.LeasingPace;
        var year = await YearAsync(r, ct);
        var summary = await leasing.SummaryAsync(userKey, r.AsOf, year, r.TermTypeCode, r.Filter, ct);
        KpiMetric Of(LeasingMetricSet m) => pace ? DashboardBuilder.Metric(m.LeasingPace, summary.Quality.Status, m.PriorYear) : DashboardBuilder.Metric(m.TargetAttainment, summary.Quality.Status);
        var metric = Yardsticks.Fill(Of(summary.Metrics));
        IReadOnlyList<KpiTrendPointData> points = [];
        if (pace)
        {
            var curve = await leasing.PaceAsync(userKey, r.AsOf, year, r.TermTypeCode, r.Filter, ct);
            points = curve.Points.OrderByDescending(p => p.DaysBeforeTermStart)
                .Select(p => new KpiTrendPointData($"{p.DaysBeforeTermStart} days before", p.CurrentPace.Value, p.PriorYear.PriorYearPace.Value)).ToList();
        }
        var rows = summary.Properties.Select(p => Row(p.Row.PropertyId, p.Row.PropertyName, Of(p.Metrics)));
        return new KpiResult(new KpiDetailData(about, metric, points, Ordered(rows), CompareLabel: pace ? "Last year" : null), summary.Quality, metric.Value is not null, summary.PropertiesInScope);
    }

    private async Task<KpiResult> FinanceAsync(long userKey, KpiDefinitionData about, KpiRequest r, CancellationToken ct)
    {
        var code = about.Code;
        var f = await finance.FinanceAsync(userKey, r.AsOf, finance.ResolvePeriod(r.AsOf, null, null), r.Filter, ct);
        var (value, comparison) = code switch
        {
            MetricRegistry.OperatingRevenue => (f.Metrics.OperatingRevenue, f.RevenueVsBudget),
            MetricRegistry.OperatingExpenses => (f.Metrics.OperatingExpenses, f.ExpensesVsBudget),
            MetricRegistry.Noi => (f.Metrics.Noi, f.NoiVsBudget),
            _ => (f.Metrics.NoiMargin, (Variance?)null),
        };
        var metric = Yardsticks.Fill(FinanceDashboardBuilder.Metric(value, f.Status, comparison, comparison is null ? null : "budget"));
        var points = f.Months.Select(m => new KpiTrendPointData(m.MonthStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            code switch
            {
                MetricRegistry.OperatingRevenue => m.Revenue,
                MetricRegistry.OperatingExpenses => m.Expenses,
                MetricRegistry.Noi => m.Noi,
                _ => m is { Noi: { } n, Revenue: { } v } && v != 0m ? n / v : null,
            },
            code == MetricRegistry.Noi ? m.BudgetNoi : null)).ToList();
        // Expenses have no figure by property in the finance result, so there is no breakdown for them.
        IEnumerable<KpiPropertyData> rows = code == MetricRegistry.OperatingExpenses ? [] : f.Properties.Select(p =>
        {
            var own = code switch { MetricRegistry.OperatingRevenue => p.Revenue, MetricRegistry.Noi => p.Noi, _ => p.NoiMargin };
            var against = code == MetricRegistry.Noi ? p.NoiVsBudget : null;
            return Row(p.Property.PropertyId, p.Property.PropertyName, FinanceDashboardBuilder.Metric(own, f.Status, against, against is null ? null : "budget"),
                "/finance/properties/" + p.Property.PropertyId.ToString("D"));
        });
        return new KpiResult(new KpiDetailData(about, metric, points, Ordered(rows), CompareLabel: code == MetricRegistry.Noi ? "Budget" : null, CurrencyCode: f.CurrencyCode),
            f.Quality, metric.Value is not null, f.PropertiesInScope);
    }

    private async Task<KpiResult> FacilitiesAsync(long userKey, KpiDefinitionData about, KpiRequest r, CancellationToken ct)
    {
        var code = about.Code;
        var (from, to) = facilities.ResolvePeriod(r.AsOf, null, null);
        var f = await facilities.FacilitiesAsync(userKey, r.AsOf, from, to, r.Filter, ct);
        var value = code switch
        {
            MetricRegistry.OpenWorkOrders => f.Metrics.OpenWorkOrders,
            MetricRegistry.WorkOrderBacklogAge => f.Metrics.BacklogAge,
            MetricRegistry.WorkOrderSlaCompliance => f.Metrics.SlaCompliance,
            _ => f.Metrics.ReadyByDateRate,
        };
        var metric = Yardsticks.Fill(DashboardBuilder.Metric(value, f.Status));
        var rows = f.Properties.Select(p => Row(p.Property.PropertyId, p.Property.PropertyName, DashboardBuilder.Metric(code switch
        {
            MetricRegistry.OpenWorkOrders => MetricValue.Count(code, p.Open),
            MetricRegistry.WorkOrderBacklogAge => p.BacklogAge,
            MetricRegistry.WorkOrderSlaCompliance => p.SlaCompliance,
            _ => p.ReadyByDateRate,
        }, f.Status)));
        return new KpiResult(new KpiDetailData(about, metric, [], Ordered(rows)), f.Quality, metric.Value is not null, f.PropertiesInScope);
    }
}
