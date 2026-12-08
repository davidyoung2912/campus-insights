using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the expense and vendor measures. All are UNTUNED and listed in docs/kpi-fixtures.md section 22.</summary>
public static class ExpenseParameters
{
    /// <summary>EXP-003: the share held by this many top vendors.</summary>
    public const int TopVendorCount = 3;

    public const int DefaultPeriodDays = 90;
    public const int MaxPeriodDays = 1100;

    /// <summary>The vendor table lists at most this many vendors.</summary>
    public const int VendorLimit = 10;

    public const string VendorBasis = "Vendor spend is the actual cost of work orders completed in the period, the only place a vendor is recorded against cost. Spend plus commitments (EXP-002) is read from invoices and purchase orders; the contracts and utility reviews cover contracts and meters, so EXP-001, 004, 005, 007 and 009 are not separate measures.";

    public const string ExpenseBasis = "Closed or restated months only. Controllable accounts and the utilities category come from the approved account mapping; amounts are in the property's currency.";
}

/// <summary>One property's spend with one vendor (code, name and category are business labels, never keys).</summary>
public sealed record VendorSpendRow(Guid PropertyId, string VendorCode, string VendorName, string VendorCategoryCode, string CurrencyCode, int CompletedCount, int OnTimeCount, decimal SpendAmount);

public sealed record ExpenseRow(Guid PropertyId, string CurrencyCode, decimal ControllableActual, decimal ControllableBudget, decimal UtilityActual, long RentableBedMonths, int ClosedMonths);

/// <summary>This year's invoices and the purchase orders with no invoice yet, for one property.</summary>
public sealed record CommitmentRow(Guid PropertyId, string CurrencyCode, decimal Invoiced, decimal OpenOrders);

public sealed record ExpenseFacts(IReadOnlyList<ScopedProperty> Properties, IReadOnlyList<VendorSpendRow> Vendors, IReadOnlyList<ExpenseRow> Expenses, IReadOnlyList<CommitmentRow>? Commitments = null);

public sealed record VendorResult(string VendorCode, string VendorName, string VendorCategoryCode, decimal Spend, MetricValue Share, int Completed, MetricValue SlaCompliance);

public sealed record ProcurementMetricSet(MetricValue Concentration, MetricValue VendorSla, MetricValue UtilityCost, MetricValue ControllableVariance, MetricValue? CommitmentExposure = null);

public sealed record ExpensePropertyResult(ScopedProperty Property, bool HasData, MetricValue UtilityCost, MetricValue ControllableVariance, decimal ControllableActual, decimal ControllableBudget);

/// <summary>Expense and vendor arithmetic, in one place and pure. Every ratio is a ratio of sums; a ratio of nothing is UNAVAILABLE, never 0.</summary>
public static class ExpenseCalculator
{
    public static IReadOnlyList<VendorResult> Vendors(IReadOnlyCollection<VendorSpendRow> rows)
    {
        var total = rows.Sum(r => r.SpendAmount);
        return rows.GroupBy(r => r.VendorCode, StringComparer.Ordinal).Select(g =>
        {
            var spend = g.Sum(r => r.SpendAmount);
            var first = g.First();
            return new VendorResult(g.Key, first.VendorName, first.VendorCategoryCode, spend, MetricValue.Ratio(MetricRegistry.VendorSpendConcentration, spend, total), g.Sum(r => r.CompletedCount),
                MetricValue.Ratio(MetricRegistry.VendorSlaCompliance, g.Sum(r => (decimal)r.OnTimeCount), g.Sum(r => (decimal)r.CompletedCount)));
        }).OrderByDescending(v => v.Spend).ThenBy(v => v.VendorCode, StringComparer.Ordinal).ToList();
    }

    public static MetricValue Concentration(IReadOnlyCollection<VendorSpendRow> rows)
    {
        var byVendor = Vendors(rows);
        return MetricValue.Ratio(MetricRegistry.VendorSpendConcentration, byVendor.Take(ExpenseParameters.TopVendorCount).Sum(v => v.Spend), byVendor.Sum(v => v.Spend));
    }

    public static MetricValue VendorSla(IReadOnlyCollection<VendorSpendRow> rows) =>
        MetricValue.Ratio(MetricRegistry.VendorSlaCompliance, rows.Sum(r => (decimal)r.OnTimeCount), rows.Sum(r => (decimal)r.CompletedCount));

    public static MetricValue UtilityCost(IReadOnlyCollection<ExpenseRow> rows) =>
        MetricValue.Ratio(MetricRegistry.UtilityCostPerBed, rows.Sum(r => r.UtilityActual), rows.Sum(r => (decimal)r.RentableBedMonths));

    public static MetricValue ControllableVariance(IReadOnlyCollection<ExpenseRow> rows) =>
        MetricValue.Ratio(MetricRegistry.ControllableExpenseVariance, rows.Sum(r => r.ControllableActual) - rows.Sum(r => r.ControllableBudget), rows.Sum(r => r.ControllableBudget));

    /// <summary>EXP-002: what has been invoiced plus what is ordered and not yet invoiced. Nothing to read is unavailable, never 0.</summary>
    public static MetricValue CommitmentExposure(IReadOnlyCollection<CommitmentRow> rows) =>
        rows.Count == 0
            ? MetricValue.Unavailable(MetricRegistry.CommitmentExposure, UnavailableReason.NoData)
            : new MetricValue(MetricRegistry.CommitmentExposure, rows.Sum(r => r.Invoiced + r.OpenOrders));

    public static ProcurementMetricSet Metrics(IReadOnlyCollection<VendorSpendRow> vendors, IReadOnlyCollection<ExpenseRow> expenses) =>
        new(Concentration(vendors), VendorSla(vendors), UtilityCost(expenses), ControllableVariance(expenses));

    public static bool HasData(ExpenseRow r) => r.ClosedMonths > 0 && (r.ControllableActual != 0m || r.ControllableBudget != 0m || r.UtilityActual != 0m);

    public static ExpensePropertyResult Property(ScopedProperty p, IEnumerable<ExpenseRow> rows)
    {
        var mine = rows.Where(r => r.PropertyId == p.PropertyId).ToList();
        return new ExpensePropertyResult(p, mine.Any(HasData), UtilityCost(mine), ControllableVariance(mine), mine.Sum(r => r.ControllableActual), mine.Sum(r => r.ControllableBudget));
    }
}

public interface IExpenseStore
{
    Task<ExpenseFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the caller's allowed properties (<see cref="ScopeSql"/>); sums and counts only, and the work orders behind them are never listed.</summary>
public sealed class DapperExpenseStore(IDbConnectionFactory db) : IExpenseStore
{
    public async Task<ExpenseFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // Months: the first of the period's first month to the first of its last month; only closed months are used by the function.
        var fromMonth = new DateOnly(from.Year, from.Month, 1);
        var toMonth = new DateOnly(to.Year, to.Month, 1);
        var args = new
        {
            userKey, now, asOf, from, to, fromMonth, toMonth, yearStart = new DateOnly(asOf.Year, 1, 1), regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId,
            critical = FacilitiesParameters.CriticalSlaDays, high = FacilitiesParameters.HighSlaDays, medium = FacilitiesParameters.MediumSlaDays, low = FacilitiesParameters.LowSlaDays,
        };
        var properties = (await c.QueryAsync<ScopedProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopeSql.ScopedProperties}
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var vendors = (await c.QueryAsync<VendorSpendRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, x.VendorCode, x.VendorName, x.VendorCategoryCode, CAST(x.CurrencyCode AS NVARCHAR(3)) AS CurrencyCode, CAST(x.CompletedCount AS INT) AS CompletedCount,
                   CAST(x.OnTimeCount AS INT) AS OnTimeCount, CAST(x.SpendAmount AS DECIMAL(19,4)) AS SpendAmount
            {ScopeSql.ScopedProperties}
            JOIN sem.fnVendorSpend(@from, @to, @asOf, @critical, @high, @medium, @low) x ON x.PropertyKey = p.PropertyKey
            WHERE {ScopeSql.Filters}
            ORDER BY x.VendorCode, p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var expenses = (await c.QueryAsync<ExpenseRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.CurrencyCode AS NVARCHAR(3)) AS CurrencyCode, CAST(x.ControllableActual AS DECIMAL(19,4)) AS ControllableActual,
                   CAST(x.ControllableBudget AS DECIMAL(19,4)) AS ControllableBudget, CAST(x.UtilityActual AS DECIMAL(19,4)) AS UtilityActual,
                   CAST(x.RentableBedMonths AS BIGINT) AS RentableBedMonths, CAST(x.ClosedMonths AS INT) AS ClosedMonths
            {ScopeSql.ScopedProperties}
            JOIN sem.fnExpenseControl(@fromMonth, @toMonth) x ON x.PropertyKey = p.PropertyKey
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var commitments = (await c.QueryAsync<CommitmentRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(cur.CurrencyCode AS NVARCHAR(3)) AS CurrencyCode, CAST(x.Invoiced AS DECIMAL(19,4)) AS Invoiced, CAST(x.OpenOrders AS DECIMAL(19,4)) AS OpenOrders
            {ScopeSql.ScopedProperties}
            JOIN ref.Currency cur ON cur.CurrencyId = p.CurrencyId
            CROSS APPLY(SELECT
                (SELECT COALESCE(SUM(i.Amount), 0) FROM dw.FactVendorInvoice i WHERE i.PropertyKey = p.PropertyKey AND i.ReceivedDate BETWEEN @yearStart AND @asOf) AS Invoiced,
                (SELECT COALESCE(SUM(o.Amount), 0) FROM dw.FactPurchaseOrder o WHERE o.PropertyKey = p.PropertyKey AND o.OrderDate BETWEEN @yearStart AND @asOf
                    AND NOT EXISTS(SELECT 1 FROM dw.FactVendorInvoice i WHERE i.PurchaseOrderKey = o.PurchaseOrderKey AND i.ReceivedDate <= @asOf)) AS OpenOrders) x
            WHERE {ScopeSql.Filters}
            """, args, cancellationToken: ct))).ToList();
        return new ExpenseFacts(properties, vendors, expenses, commitments);
    }
}

public sealed record ProcurementResult(DateOnly AsOf, DateOnly From, DateOnly To, string CurrencyCode, ProcurementMetricSet Metrics, IReadOnlyList<VendorResult> Vendors, decimal VendorSpend,
    decimal ControllableActual, decimal ControllableBudget, decimal UtilityActual, int ClosedMonths, IReadOnlyList<ExpensePropertyResult> Properties, int PropertiesInScope, int PropertiesWithData,
    MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IExpenseService
{
    (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to);

    Task<ProcurementResult> AnalyseAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class ExpenseService(IExpenseStore store, IReferenceStore reference, IClock clock) : IExpenseService
{
    public (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to)
    {
        var end = to ?? asOf;
        var start = from ?? end.AddDays(-ExpenseParameters.DefaultPeriodDays);
        if (end > asOf) throw ApiException.Invalid("toDate must not be after asOfDate.");
        if (start > end) throw ApiException.Invalid("fromDate must not be after toDate.");
        if (end.DayNumber - start.DayNumber > ExpenseParameters.MaxPeriodDays) throw ApiException.Invalid($"The date range must not be longer than {ExpenseParameters.MaxPeriodDays} days.");
        return (start, end);
    }

    public async Task<ProcurementResult> AnalyseAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.FactsAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var freshness = await reference.FreshnessAsync("FINANCIAL_ACTUALS", ct);
        // One currency per answer; amounts in another are left out and said so, never converted.
        var currency = facts.Expenses.Where(ExpenseCalculator.HasData).GroupBy(r => r.CurrencyCode).OrderByDescending(g => g.Count()).Select(g => g.Key)
            .Concat(facts.Vendors.GroupBy(r => r.CurrencyCode).OrderByDescending(g => g.Count()).Select(g => g.Key)).FirstOrDefault() ?? "USD";
        var vendors = facts.Vendors.Where(r => r.CurrencyCode == currency).ToList();
        var expenses = facts.Expenses.Where(r => r.CurrencyCode == currency).ToList();
        var warnings = new List<string> { ExpenseParameters.VendorBasis, ExpenseParameters.ExpenseBasis };
        if (vendors.Count < facts.Vendors.Count || expenses.Count < facts.Expenses.Count) warnings.Add($"Amounts in a currency other than {currency} are not included; nothing is converted.");
        var properties = facts.Properties.Select(p => ExpenseCalculator.Property(p, expenses)).ToList();
        var withData = properties.Count(p => p.HasData || vendors.Any(v => v.PropertyId == p.Property.PropertyId));
        var inScope = facts.Properties.Count;
        var closed = expenses.Count == 0 ? 0 : expenses.Max(r => r.ClosedMonths);
        if (closed == 0) warnings.Add("No accounting month in this period is closed yet, so the expense measures have no value.");
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no closed-month expenses or vendor work in this view and are not in the figures.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, inScope, withData, 0));
        var m = ExpenseCalculator.Metrics(vendors, expenses) with { CommitmentExposure = ExpenseCalculator.CommitmentExposure((facts.Commitments ?? []).Where(r => r.CurrencyCode == currency).ToList()) };
        return new ProcurementResult(asOf, from, to, currency, m, ExpenseCalculator.Vendors(vendors), vendors.Sum(v => v.SpendAmount), expenses.Sum(r => r.ControllableActual), expenses.Sum(r => r.ControllableBudget),
            expenses.Sum(r => r.UtilityActual), closed, properties, inScope, withData, status, freshness, warnings, MetricRegistry.Version);
    }
}
