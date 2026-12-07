using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>The receivable balances of the in-scope properties and the properties themselves (so a property with no snapshot can be counted as missing).</summary>
public sealed record ReceivablesFacts(IReadOnlyList<FinanceProperty> Properties, IReadOnlyList<ReceivableRow> Rows);

/// <summary>
/// Finance reads. Every query starts from the caller's allowed properties (<c>app.fnAllowedProperty</c>), so an out-of-scope property is never read, and returns amounts
/// only; the ratios, variances and the bridge are computed by <see cref="FinanceCalculator"/>. The account mapping, budget version and forecast version rules live in
/// the <c>sem.fnFinance*</c> functions. The property's internal key is joined on and never returned.
/// </summary>
public interface IFinanceStore
{
    /// <summary>Actuals, approved budget, latest forecast, month-end rentable beds and period statuses for the months between the two month starts (inclusive).</summary>
    Task<FinanceFacts> FactsAsync(long userKey, DateTime now, DateOnly fromMonth, DateOnly toMonth, OccupancyFilter filter, CancellationToken ct);

    /// <summary>Each in-scope property's latest receivable snapshot on or before the as-of date, one row per aging bucket.</summary>
    Task<ReceivablesFacts> ReceivablesAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperFinanceStore(IDbConnectionFactory db) : IFinanceStore
{
    private const string ScopedProperties = ScopeSql.ScopedProperties;
    private const string Filters = ScopeSql.Filters;

    private const string LineColumns = """
        p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, f.MonthStartDate AS MonthStart, f.AccountCode, f.AccountName, f.NoiClassCode, f.CategoryCode,
        f.IsControllable, f.CurrencyCode, f.Amount
        """;

    public async Task<FinanceFacts> FactsAsync(long userKey, DateTime now, DateOnly fromMonth, DateOnly toMonth, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, fromMonth, toMonth, toEnd = new DateOnly(toMonth.Year, toMonth.Month, DateTime.DaysInMonth(toMonth.Year, toMonth.Month)),
            regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };

        var properties = (await c.QueryAsync<FinanceProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopedProperties}
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();

        var actuals = (await c.QueryAsync<FinanceLine>(new CommandDefinition($"""
            SELECT {LineColumns}, CAST(NULL AS NVARCHAR(40)) AS VersionCode
            {ScopedProperties}
            JOIN sem.fnFinanceActuals(@fromMonth, @toMonth) f ON f.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY f.MonthStartDate, p.PropertyCode, f.AccountCode
            """, args, cancellationToken: ct))).ToList();

        var budget = (await c.QueryAsync<FinanceLine>(new CommandDefinition($"""
            SELECT {LineColumns}, f.VersionCode
            {ScopedProperties}
            JOIN sem.fnFinanceBudget(@fromMonth, @toMonth) f ON f.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY f.MonthStartDate, p.PropertyCode, f.AccountCode
            """, args, cancellationToken: ct))).ToList();

        var forecast = (await c.QueryAsync<FinanceLine>(new CommandDefinition($"""
            SELECT {LineColumns}, f.VersionCode
            {ScopedProperties}
            JOIN sem.fnFinanceForecast(@fromMonth, @toMonth) f ON f.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY f.MonthStartDate, p.PropertyCode, f.AccountCode
            """, args, cancellationToken: ct))).ToList();

        // The latest operating snapshot in each month is that month's bed basis.
        var beds = (await c.QueryAsync<FinanceBedRow>(new CommandDefinition($"""
            WITH T AS (
                SELECT tr.PropertyKey, DATEFROMPARTS(YEAR(tr.SnapshotDate), MONTH(tr.SnapshotDate), 1) AS MonthStart, tr.RentableBeds,
                       ROW_NUMBER() OVER (PARTITION BY tr.PropertyKey, YEAR(tr.SnapshotDate), MONTH(tr.SnapshotDate) ORDER BY tr.SnapshotDate DESC) AS rn
                FROM sem.fnOccupancyTrend(@fromMonth, @toEnd) tr)
            SELECT p.PublicId AS PropertyId, t.MonthStart, t.RentableBeds
            {ScopedProperties}
            JOIN T t ON t.PropertyKey = p.PropertyKey AND t.rn = 1
            WHERE {Filters}
            ORDER BY t.MonthStart, p.PropertyCode
            """, args, cancellationToken: ct))).ToList();

        var periods = (await c.QueryAsync<FinancePeriodRow>(new CommandDefinition("""
            SELECT PeriodMonthStartDate AS MonthStart, PeriodStatusCode AS StatusCode
            FROM dw.FinancialPeriodStatus
            WHERE PeriodMonthStartDate BETWEEN @fromMonth AND @toMonth
            ORDER BY PeriodMonthStartDate
            """, new { fromMonth, toMonth }, cancellationToken: ct))).ToList();

        return new FinanceFacts(properties, actuals, budget, forecast, beds, periods);
    }

    public async Task<ReceivablesFacts> ReceivablesAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, asOf, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };
        var properties = (await c.QueryAsync<FinanceProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopedProperties}
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var rows = (await c.QueryAsync<ReceivableRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, ar.SnapshotDate, ar.AgingBucketCode AS BucketCode, ar.CurrencyCode, ar.OpenBalance, ar.PastDueBalance
            {ScopedProperties}
            JOIN sem.fnReceivablesAsOf(@asOf) ar ON ar.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode, ar.AgingBucketCode
            """, args, cancellationToken: ct))).ToList();
        return new ReceivablesFacts(properties, rows);
    }
}
