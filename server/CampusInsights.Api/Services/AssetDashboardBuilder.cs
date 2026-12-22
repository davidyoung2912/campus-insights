using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>
/// Turns one finance result into the asset manager's dashboard: NOI and how it compares with budget, the properties on the watchlist and why, the drivers of the budget variance, and
/// each property. Pure and framework-free. It reuses the finance builder's cards, charts and tables and applies the watchlist rule to the properties the finance result already holds,
/// so no number is calculated here.
/// </summary>
public static class AssetDashboardBuilder
{
    public static string Reason(string code) => code switch
    {
        AssetWatchlist.NoiBelowBudget => $"NOI more than {(AssetParameters.NoiShortfall * 100m).ToString("0", CultureInfo.InvariantCulture)}% below budget",
        AssetWatchlist.NegativeNoi => "Negative NOI",
        _ => code,
    };

    public static string GrowthSubtitle(NoiGrowthResult g) => g.Growth.HasValue
        ? $"Same-store NOI over the same months a year earlier: {g.SameStoreProperties} {(g.SameStoreProperties == 1 ? "property" : "properties")}"
            + (g.LeftOutProperties > 0 ? $", {g.LeftOutProperties} left out for no NOI in both periods" : "")
            + (g.Growth is { Numerator: { } change } ? $"; change {FinanceDashboardBuilder.Money(change)}" : "")
        : "No same-store comparison: no property has NOI in both periods";

    public static IReadOnlyList<KpiCard> Cards(FinanceResult r, NoiGrowthResult growth)
    {
        var m = r.Metrics;
        return
        [
            FinanceDashboardBuilder.Card("noi", m.Noi, r.Status, "Revenue less operating expenses", r.NoiVsBudget, "budget", FinanceDashboardBuilder.NoiSeverity(r.NoiVsBudget)),
            FinanceDashboardBuilder.Card("noi-growth", growth.Growth, r.Status, GrowthSubtitle(growth)),
            FinanceDashboardBuilder.Card("noi-margin", m.NoiMargin, r.Status, m.NoiMargin.Numerator is { } n && m.NoiMargin.Denominator is { } d ? $"{FinanceDashboardBuilder.Money(n)} NOI on {FinanceDashboardBuilder.Money(d)} revenue" : null),
            FinanceDashboardBuilder.Card("noi-per-bed", m.NoiPerBed, r.Status, m.AverageRentableBeds is { } beds ? $"Over {beds.ToString("N0", CultureInfo.InvariantCulture)} average rentable beds" : null),
            FinanceDashboardBuilder.Card("expenses", m.OperatingExpenses, r.Status, "Operating expenses, capital excluded", r.ExpensesVsBudget, "budget"),
        ];
    }

    public static IReadOnlyList<KpiCard> InvestmentCards(AssetInvestmentAnswer a)
    {
        var r = a.Result;
        var status = a.Finance.Status;
        string Count(int n) => $"{n} {(n == 1 ? "property" : "properties")}";
        return
        [
            FinanceDashboardBuilder.Card("underwriting-variance", r.UnderwritingVariance, status,
                r.UnderwritingVariancePercent is { } pct ? $"{(pct * 100m).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture)}% against original underwriting, {Count(r.UnderwritingProperties)}" : null,
                severity: r.UnderwritingVariance.Value < 0m ? "WARNING" : null),
            FinanceDashboardBuilder.Card("dscr", r.Dscr, status, $"{Count(r.DscrProperties)} with debt; {r.PropertiesBelowCovenant} below {AssetInvestmentParameters.DscrCovenant.ToString("0.00", CultureInfo.InvariantCulture)}x",
                severity: r.PropertiesBelowCovenant > 0 ? "WARNING" : null),
            FinanceDashboardBuilder.Card("cap-rate", r.CapRate, status, $"Trailing twelve months NOI over value estimates, {Count(r.CapRateProperties)}"),
            FinanceDashboardBuilder.Card("plan-milestones", r.MilestoneCompletion, status,
                r.MilestoneCompletion is { Numerator: { } done, Denominator: { } due } ? $"{done:0} of {due:0} due milestones done" : null),
            FinanceDashboardBuilder.Card("capital-return", r.ReturnOnCapital, status,
                r.Projects.Count > 0 ? $"{r.Projects.Count} completed {(r.Projects.Count == 1 ? "project" : "projects")}, measured NOI benefit over invested capital" : null),
        ];
    }

    public static Widget InvestmentTable(AssetInvestmentAnswer a)
    {
        var rows = a.Result.Properties.Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["property"] = p.Property.PropertyName, ["underwritingVariance"] = p.UnderwritingVariance.Value, ["underwritingVariancePercent"] = p.UnderwritingVariancePercent,
            ["milestones"] = p.MilestoneCompletion.HasValue ? $"{p.MilestonesCompleted} of {p.MilestonesDue}" : null, ["valueEstimate"] = p.Value, ["capRate"] = p.CapRate.Value,
            ["dscr"] = p.Dscr.Value, ["covenant"] = p.Dscr.HasValue ? (p.BelowDscrCovenant ? "Below" : "Met") : null,
        }).ToList();
        var table = new DataTableWidget("Asset investment by property",
        [
            FinanceDashboardBuilder.Col("property", "Property", "TEXT", false), FinanceDashboardBuilder.Col("underwritingVariance", "NOI vs underwriting", "CURRENCY"),
            FinanceDashboardBuilder.Col("underwritingVariancePercent", "vs underwriting %", "PERCENT"), FinanceDashboardBuilder.Col("milestones", "Plan milestones", "TEXT", false),
            FinanceDashboardBuilder.Col("valueEstimate", "Value estimate", "CURRENCY"), FinanceDashboardBuilder.Col("capRate", "Cap rate", "PERCENT"),
            FinanceDashboardBuilder.Col("dscr", "DSCR", "RATIO"), FinanceDashboardBuilder.Col("covenant", "Coverage test", "TEXT", false),
        ], rows, TotalRows: rows.Count);
        return new Widget("asset-investment", "TABLE", "Asset investment", 38, true,
            $"Underwriting, plan, value and debt for each property (synthetic demonstration data). Coverage is flagged below {AssetInvestmentParameters.DscrCovenant.ToString("0.00", CultureInfo.InvariantCulture)}x, an untuned starting value. A blank means that property lacks an input, not zero.", Table: table);
    }

    public static Widget? ProjectReturns(AssetInvestmentAnswer a)
    {
        if (a.Result.Projects.Count == 0) return null;
        var rows = a.Result.Projects.Select(x => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["project"] = x.Project.ProjectName, ["baseline"] = x.Project.BaselineAnnualNoi, ["measured"] = x.Project.MeasuredAnnualNoi, ["invested"] = x.Project.InvestedCapital, ["return"] = x.Return.Value,
        }).ToList();
        var table = new DataTableWidget("Capital improvement returns",
        [
            FinanceDashboardBuilder.Col("project", "Project", "TEXT", false), FinanceDashboardBuilder.Col("baseline", "Baseline annual NOI", "CURRENCY"), FinanceDashboardBuilder.Col("measured", "Measured annual NOI", "CURRENCY"),
            FinanceDashboardBuilder.Col("invested", "Invested capital", "CURRENCY"), FinanceDashboardBuilder.Col("return", "Return", "PERCENT"),
        ], rows, TotalRows: rows.Count);
        return new Widget("asset-capital-returns", "TABLE", "Capital improvement returns", 39, true,
            "Completed projects in your project grants: measured annual NOI benefit over the capital invested. A measured association, not a proven cause.", Table: table);
    }

    public static string Briefing(FinanceResult r, IReadOnlyList<WatchlistEntry> watchlist)
    {
        var text = FinanceDashboardBuilder.Briefing(r);
        if (!r.Actual.HasRows) return text;
        text += watchlist.Count == 0
            ? " No property is on the watchlist."
            : $" {watchlist.Count} of {r.PropertiesWithData} {(r.PropertiesWithData == 1 ? "property is" : "properties are")} on the watchlist, led by {watchlist[0].Property.PropertyName}.";
        return text;
    }

    public static Widget Watchlist(IReadOnlyList<WatchlistEntry> watchlist, int withData, string propertyRoutePrefix)
    {
        var rows = watchlist.Select(e => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["property"] = e.Property.PropertyName, ["noi"] = e.Noi.Value, ["noiVsBudget"] = e.NoiVsBudgetAmount, ["noiVsBudgetPercent"] = e.NoiVsBudgetPercent.Value,
            ["reasons"] = string.Join("; ", e.Reasons.Select(Reason)),
        }).ToList();
        var table = new DataTableWidget("Asset watchlist",
        [
            FinanceDashboardBuilder.Col("property", "Property", "TEXT", false), FinanceDashboardBuilder.Col("noi", "NOI", "CURRENCY"), FinanceDashboardBuilder.Col("noiVsBudget", "NOI vs budget", "CURRENCY"),
            FinanceDashboardBuilder.Col("noiVsBudgetPercent", "NOI vs budget %", "PERCENT"), FinanceDashboardBuilder.Col("reasons", "Why", "TEXT", false),
        ], rows, TotalRows: rows.Count);
        var description = withData == 0
            ? "No property has ledger lines in this period, so none can be judged."
            : $"Properties where NOI is more than {(AssetParameters.NoiShortfall * 100m).ToString("0", CultureInfo.InvariantCulture)}% below budget or negative. A property with no data or no budget is not judged. The threshold is an untuned starting value.";
        return new Widget("asset-watchlist", "TABLE", "Asset watchlist", 35, true, description, Table: table);
    }

    /// <summary><c>trailing</c> is the investment answer and the comparison for the last closed month, where the period ends in an unclosed one.</summary>
    public static DashboardData Build(FinanceResult r, FinanceResult prior, AssetInvestmentAnswer investment, ScopeContext scope,
        (AssetInvestmentAnswer Investment, FinanceResult Current, FinanceResult Prior)? trailing = null)
    {
        var growth = AssetGrowth.NoiGrowth(r.Properties, prior.Properties);
        var singleProperty = scope.PropertyIds is { Length: > 0 };
        var watchlist = AssetWatchlist.Evaluate(r.Properties);
        var cards = Cards(r, growth);
        var widgets = new List<Widget>
        {
            new("asset-kpis", "KPI_STRIP", "Asset scorecard", 10, true, "NOI, its growth on the same months a year earlier, margin and expenses; NOI and expenses are shown against the approved budget.", Kpis: cards),
            new("asset-basis", "NARRATIVE", "Basis and briefing", 20, true, Text: Briefing(r, watchlist) + " " + FinanceDashboardBuilder.BasisText(r)),
        };
        if (FinanceDashboardBuilder.NoiTrend(r) is { } trend) widgets.Add(new Widget("asset-trend", "LINE", "Net operating income by month", 30, true, trend.Description, Chart: trend));
        widgets.Add(new Widget("asset-investment-kpis", "KPI_STRIP", "Asset investment", 12, true,
            "Underwriting, debt coverage, value, plan and capital returns. Synthetic demonstration data; a blank card has no value for this scope and period.", Kpis: InvestmentCards(investment)));
        widgets.Add(Watchlist(watchlist, r.PropertiesWithData, FinanceDashboardBuilder.PropertyRoutePrefix));
        widgets.Add(InvestmentTable(investment));
        if (ProjectReturns(investment) is { } returns) widgets.Add(returns);
        if (FinanceDashboardBuilder.BridgeTable(r) is { } bridge) widgets.Add(bridge);
        if (FinanceDashboardBuilder.PropertyRanking(r, singleProperty) is { } ranking) widgets.Add(ranking);
        widgets.Add(FinanceDashboardBuilder.PropertyTable(r));
        var yield = trailing ?? (investment, r, prior);
        Widget?[] charts = [AssetCharts.ValueChange(investment), AssetCharts.YieldGrowthSize(yield.Investment, AssetGrowth.ByProperty(yield.Current, yield.Prior)), AssetCharts.PlanProgress(investment)];
        widgets.AddRange(charts.OfType<Widget>());
        var title = scope.PropertyName ?? "Asset management";
        var subtitle = $"{r.PropertiesWithData} of {r.PropertiesInScope} {(r.PropertiesInScope == 1 ? "property" : "properties")} with ledger lines, {FinanceDashboardBuilder.MonthName(r.Period.FromMonth)} to {FinanceDashboardBuilder.MonthName(r.Period.ToMonth)}";
        return new DashboardData("ASSET", "P04", title, scope, cards, widgets.OrderBy(w => w.Priority ?? int.MaxValue).ToList(), subtitle,
            ["regionId", "marketId", "campusId", "propertyId", "asOfDate", "fromDate", "toDate"], LastUpdatedText: $"Data as of {r.AsOf.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}");
    }
}

public interface IAssetDashboardService
{
    Task<DashboardResult> AssetAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, ScopeContext scope, CancellationToken ct);
}

/// <summary>Reads the finance result for the caller's scope and arranges it. Scope is enforced where the finance store enforces it.</summary>
public sealed class AssetDashboardService(IFinanceService finance, IAssetInvestmentService investments) : IAssetDashboardService
{
    public async Task<DashboardResult> AssetAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, ScopeContext scope, CancellationToken ct)
    {
        var result = await finance.FinanceAsync(userKey, asOf, period, filter, ct);
        // The same months a year earlier, for AST-001. Its own warnings and status are not merged: the growth card names its cohort.
        var prior = await finance.FinanceAsync(userKey, asOf.AddYears(-1), new FinancePeriod(period.FromMonth.AddYears(-1), period.ToMonth.AddYears(-1)), filter, ct);
        var investment = await investments.InvestmentAsync(userKey, asOf, period, filter, ct);
        var named = filter.PropertyId is not null && result.Properties.Count == 1 ? scope with { PropertyName = result.Properties[0].Property.PropertyName } : scope;
        // A cap rate needs twelve closed months, so where the period ends in an unclosed month the yield chart is read to the last closed one.
        (AssetInvestmentAnswer, FinanceResult, FinanceResult)? trailing = null;
        var closed = result.Months.LastOrDefault(m => m.StatusCode is PeriodStatuses.Closed or PeriodStatuses.Restated)?.MonthStart;
        if (closed is { } to && to < period.ToMonth)
        {
            var upTo = new FinancePeriod(period.FromMonth, to);
            var current = await finance.FinanceAsync(userKey, asOf, upTo, filter, ct);
            var before = await finance.FinanceAsync(userKey, asOf.AddYears(-1), new FinancePeriod(upTo.FromMonth.AddYears(-1), to.AddYears(-1)), filter, ct);
            trailing = (await investments.InvestmentAsync(userKey, asOf, upTo, filter, ct), current, before);
        }
        return new DashboardResult(AssetDashboardBuilder.Build(result, prior, investment, named, trailing), result.Quality, result.Actual.HasRows, result.PropertiesInScope);
    }
}
