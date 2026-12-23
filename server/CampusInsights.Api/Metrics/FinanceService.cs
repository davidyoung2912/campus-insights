using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The months of a finance request, as first-of-month dates (inclusive).</summary>
public sealed record FinancePeriod(DateOnly FromMonth, DateOnly ToMonth)
{
    public int Months => FinanceCalculator.MonthsBetween(FromMonth, ToMonth);
    public DateOnly Start => FromMonth;
    public DateOnly End => FinanceCalculator.LastOfMonth(ToMonth);
}

/// <summary>How many months of the period have each status (a month with no status row is MISSING).</summary>
public sealed record PeriodStatusCount(string StatusCode, int Months);

/// <summary>One property's ledger accounts for the period, and how many of its months have actual lines.</summary>
public sealed record FinancePropertyAccounts(FinanceProperty Property, IReadOnlyList<AccountRow> Accounts, int Months);

/// <summary>Every finance view of one scope and period, computed once. The endpoints and the dashboard pick what they show; none of them calculates.</summary>
public sealed record FinanceResult(DateOnly AsOf, FinancePeriod Period, string CurrencyCode, BasisTotals Actual, BasisTotals Budget, BasisTotals Forecast, FinanceMetricSet Metrics,
    Variance RevenueVsBudget, Variance ExpensesVsBudget, Variance NoiVsBudget, Variance NoiVsForecast, IReadOnlyList<string> BudgetVersions, IReadOnlyList<string> ForecastVersions,
    IReadOnlyList<PnlRow> Pnl, NoiBridge Bridge, IReadOnlyList<AccountRow> Accounts, IReadOnlyList<FinanceMonth> Months, IReadOnlyList<FinancePropertyResult> Properties,
    IReadOnlyList<PeriodStatusCount> PeriodStatuses, IReadOnlyList<string> UnmappedAccounts, int PropertiesInScope, int PropertiesWithData,
    MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion, FinanceForecastMetrics Forecasting,
    IReadOnlyList<FinancePropertyAccounts>? PropertyAccounts = null, NoiTreeNode? Tree = null)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public sealed record ReceivablesResult(DateOnly AsOf, DateOnly? SnapshotDate, string CurrencyCode, MetricValue Balance, MetricValue Delinquent, IReadOnlyList<(string Bucket, MetricValue Value)> Buckets,
    IReadOnlyList<(FinanceProperty Property, MetricValue Balance, MetricValue Delinquent)> Properties, int PropertiesInScope, int PropertiesWithData,
    MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IFinanceService
{
    /// <summary>The period for a request: the dates given (months they fall in), else the year to date of the last complete month. A period cannot reach past the last complete month.</summary>
    FinancePeriod ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to);

    Task<FinanceResult> FinanceAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, CancellationToken ct);

    Task<ReceivablesResult> ReceivablesAsync(long userKey, DateOnly asOf, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the scoped store, computes with <see cref="FinanceCalculator"/>, and qualifies the result with <see cref="MetricStatusResolver"/>.</summary>
public sealed class FinanceService(IFinanceStore store, IReferenceStore reference, IClock clock) : IFinanceService
{
    private const string ActualsDataset = "FINANCIAL_ACTUALS";
    private const string PlanDataset = "BUDGET_FORECAST";
    private const string ReceivablesDataset = "FINANCIAL_ACTUALS";

    /// <summary>The certification word that stops a result from being SYNTHETIC: it is not a certified one, so the resolver reports PROVISIONAL.</summary>
    private const string Blocked = "BLOCKED";

    public FinancePeriod ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to)
    {
        var last = FinanceCalculator.LastCompleteMonth(asOf);
        var toMonth = to is { } t ? FinanceCalculator.FirstOfMonth(t) : last;
        if (toMonth > last) toMonth = last;
        var fromMonth = from is { } f ? FinanceCalculator.FirstOfMonth(f) : new DateOnly(toMonth.Year, 1, 1);
        if (fromMonth > toMonth) throw ApiException.Invalid("fromDate must not be after toDate, and the period cannot reach past the last complete month before the as-of date.");
        if (FinanceCalculator.MonthsBetween(fromMonth, toMonth) > FinanceParameters.MaxPeriodMonths)
            throw ApiException.Invalid($"The period must not be longer than {FinanceParameters.MaxPeriodMonths} months.");
        return new FinancePeriod(fromMonth, toMonth);
    }

    public async Task<FinanceResult> FinanceAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.FactsAsync(userKey, clock.UtcNow, period.FromMonth, period.ToMonth, filter, ct);
        var actualsFreshness = await reference.FreshnessAsync(ActualsDataset, ct);
        var planFreshness = await reference.FreshnessAsync(PlanDataset, ct);
        var freshness = Rank(actualsFreshness.Status) >= Rank(planFreshness.Status) ? actualsFreshness : planFreshness;
        var warnings = new List<string>();

        // One currency per answer. Amounts in another currency are left out and said so; they are never converted or added.
        var currency = facts.Actuals.Select(l => l.CurrencyCode).Concat(facts.Budget.Select(l => l.CurrencyCode)).GroupBy(c => c).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "USD";
        var actuals = facts.Actuals.Where(l => l.CurrencyCode == currency).ToList();
        var budget = facts.Budget.Where(l => l.CurrencyCode == currency).ToList();
        var forecast = facts.Forecast.Where(l => l.CurrencyCode == currency).ToList();
        var leftOut = facts.Actuals.Count + facts.Budget.Count + facts.Forecast.Count - actuals.Count - budget.Count - forecast.Count;
        if (leftOut > 0) warnings.Add($"{leftOut} ledger, budget or forecast lines in a currency other than {currency} are not included; nothing is converted.");

        // Unmapped accounts: no approved mapping was in effect, so the amount cannot be placed in revenue or cost. It is left out, and certification is blocked.
        var unmapped = actuals.Concat(budget).Concat(forecast).Where(l => l.NoiClassCode == NoiClasses.Unmapped).Select(l => l.AccountCode).Distinct().Order(StringComparer.Ordinal).ToList();
        var blocked = false;
        if (unmapped.Count > 0)
        {
            blocked = true;
            warnings.Add($"{unmapped.Count} {(unmapped.Count == 1 ? "account has" : "accounts have")} no approved mapping ({string.Join(", ", unmapped)}). Their amounts are not in the totals and the figures are not certified.");
        }

        // Period status: a month that is open or provisional (or has no status) is not final.
        var statusByMonth = facts.Periods.ToDictionary(p => p.MonthStart, p => p.StatusCode);
        var counts = new Dictionary<string, int>();
        for (var m = period.FromMonth; m <= period.ToMonth; m = m.AddMonths(1))
        {
            var monthStatus = statusByMonth.TryGetValue(m, out var code) ? code : "MISSING";
            counts[monthStatus] = counts.GetValueOrDefault(monthStatus) + 1;
        }
        var statuses = counts.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => new PeriodStatusCount(kv.Key, kv.Value)).ToList();
        var notFinal = counts.GetValueOrDefault(PeriodStatuses.Open) + counts.GetValueOrDefault(PeriodStatuses.Provisional) + counts.GetValueOrDefault("MISSING");
        if (notFinal > 0)
        {
            blocked = true;
            warnings.Add($"{notFinal} of {period.Months} {(period.Months == 1 ? "month is" : "months are")} not closed (open, provisional or without a status), so the figures can still change.");
        }
        var restated = counts.GetValueOrDefault(PeriodStatuses.Restated);
        if (restated > 0) warnings.Add($"{restated} {(restated == 1 ? "month was" : "months were")} restated after close; the figures use the restated amounts.");

        // Coverage: a property with no ledger line in the period is not in the totals; one whose latest month is long past is stale.
        var withActuals = actuals.Where(l => l.NoiClassCode is NoiClasses.Revenue or NoiClasses.ContraRevenue or NoiClasses.OperatingExpense).Select(l => l.PropertyId).Distinct().ToList();
        var stale = actuals.GroupBy(l => l.PropertyId).Count(g => asOf.DayNumber - FinanceCalculator.LastOfMonth(g.Max(l => l.MonthStart)).DayNumber > MetricStatusResolver.MaxSnapshotAgeDays);
        var inScope = facts.Properties.Count;
        if (withActuals.Count < inScope) warnings.Add($"{inScope - withActuals.Count} of {inScope} properties have no ledger lines in this period and are not in the totals.");
        if (stale > 0) warnings.Add($"{stale} properties have no ledger month newer than {MetricStatusResolver.MaxSnapshotAgeDays} days before the as-of date.");

        var actualTotals = FinanceCalculator.Totals(actuals);
        var budgetTotals = FinanceCalculator.Totals(budget);
        var forecastTotals = FinanceCalculator.Totals(forecast);
        if (actualTotals.HasRows && !budgetTotals.HasRows) warnings.Add("There is no approved budget for these months, so there are no budget variances.");
        if (actualTotals.HasRows && !forecastTotals.HasRows) warnings.Add("There is no forecast for these months, so there is no forecast variance.");
        if (budgetTotals.HasRows)
        {
            var unbudgeted = actuals.Where(l => l.NoiClassCode != NoiClasses.Unmapped).Select(l => l.AccountCode).Distinct().Except(budget.Select(l => l.AccountCode)).Order(StringComparer.Ordinal).ToList();
            if (unbudgeted.Count > 0) warnings.Add($"Accounts with actuals but no budget line (budget counted as 0): {string.Join(", ", unbudgeted)}.");
        }
        var bedBasis = FinanceCalculator.AverageRentableBeds(actuals, facts.Beds);
        if (actualTotals.HasRows && bedBasis is null) warnings.Add("No month-end bed counts match these ledger months, so the per-bed rates have no value.");

        var status = MetricStatusResolver.Resolve(new MetricStatusInput(blocked ? Blocked : MetricRegistry.SyntheticCertified, freshness.Status, inScope, withActuals.Count, stale));
        var metrics = FinanceCalculator.Metrics(actualTotals, bedBasis);
        var properties = facts.Properties.Select(p => FinanceCalculator.PropertyResult(p, actuals, budget)).ToList();

        var months = FinanceCalculator.Months(period.FromMonth, period.ToMonth, actuals, budget, forecast, facts.Periods);
        return new FinanceResult(asOf, period, currency, actualTotals, budgetTotals, forecastTotals, metrics,
            FinanceCalculator.Compare(Direction.HigherIsFavorable, Net(actualTotals, t => t.NetRevenue), Net(budgetTotals, t => t.NetRevenue)),
            FinanceCalculator.Compare(Direction.LowerIsFavorable, Net(actualTotals, t => t.Expenses), Net(budgetTotals, t => t.Expenses)),
            FinanceCalculator.Compare(Direction.HigherIsFavorable, Net(actualTotals, t => t.Noi), Net(budgetTotals, t => t.Noi)),
            FinanceCalculator.Compare(Direction.HigherIsFavorable, Net(actualTotals, t => t.Noi), Net(forecastTotals, t => t.Noi)),
            Versions(budget), Versions(forecast),
            FinanceCalculator.Pnl(actuals, budget, forecast), FinanceCalculator.Bridge(actuals, budget), FinanceCalculator.Accounts(actuals, budget, forecast),
            months, properties, statuses, unmapped,
            inScope, withActuals.Count, status, freshness, warnings, MetricRegistry.Version, FinanceForecastCalculator.Compute(period.ToMonth, actuals, forecast, months),
            facts.Properties.Select(p =>
            {
                var own = actuals.Where(l => l.PropertyId == p.PropertyId).ToList();
                return new FinancePropertyAccounts(p, FinanceCalculator.Accounts(own, [], []), own.Select(l => l.MonthStart).Distinct().Count());
            }).ToList(),
            NoiTree.Build(actuals, budget));
    }

    public async Task<ReceivablesResult> ReceivablesAsync(long userKey, DateOnly asOf, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.ReceivablesAsync(userKey, clock.UtcNow, asOf, filter, ct);
        var freshness = await reference.FreshnessAsync(ReceivablesDataset, ct);
        var currency = facts.Rows.Select(r => r.CurrencyCode).GroupBy(c => c).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "USD";
        var rows = facts.Rows.Where(r => r.CurrencyCode == currency).ToList();
        var warnings = new List<string>();
        if (rows.Count < facts.Rows.Count) warnings.Add($"{facts.Rows.Count - rows.Count} receivable rows in a currency other than {currency} are not included; nothing is converted.");
        var withData = rows.Select(r => r.PropertyId).Distinct().ToList();
        var stale = rows.GroupBy(r => r.PropertyId).Count(g => asOf.DayNumber - g.Max(r => r.SnapshotDate).DayNumber > MetricStatusResolver.MaxSnapshotAgeDays);
        var inScope = facts.Properties.Count;
        if (withData.Count < inScope) warnings.Add($"{inScope - withData.Count} of {inScope} properties have no receivable snapshot on or before the as-of date and are not in the totals.");
        if (stale > 0) warnings.Add($"{stale} properties have a receivable snapshot older than {MetricStatusResolver.MaxSnapshotAgeDays} days before the as-of date.");
        var dates = rows.Select(r => r.SnapshotDate).Distinct().ToList();
        if (dates.Count > 1) warnings.Add("Properties are on different snapshot dates; each property's own latest snapshot is used.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, inScope, withData.Count, stale));
        var buckets = ReceivablesParameters.Buckets.Select(b => (b, FinanceCalculator.Aged(rows, b))).ToList();
        var properties = facts.Properties.Select(p =>
        {
            var own = rows.Where(r => r.PropertyId == p.PropertyId).ToList();
            return (p, FinanceCalculator.Balance(own), FinanceCalculator.Delinquent(own));
        }).ToList();
        return new ReceivablesResult(asOf, dates.Count == 0 ? null : dates.Max(), currency, FinanceCalculator.Balance(rows), FinanceCalculator.Delinquent(rows), buckets, properties,
            inScope, withData.Count, status, freshness, warnings, MetricRegistry.Version);
    }

    private static decimal? Net(BasisTotals totals, Func<BasisTotals, decimal> pick) => totals.HasRows ? pick(totals) : null;

    private static IReadOnlyList<string> Versions(IEnumerable<FinanceLine> lines) =>
        lines.Select(l => l.VersionCode).Where(v => v is not null).Select(v => v!).Distinct().Order(StringComparer.Ordinal).ToList();

    private static int Rank(string status) => status switch
    {
        DataStatuses.Unavailable => 4,
        DataStatuses.Stale => 3,
        DataStatuses.Partial => 2,
        DataStatuses.Uncertified => 1,
        _ => 0,
    };
}
