using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>Cash applied to receivables, summed by property, month and type (and currency), with how many entries made up each sum. Amounts and counts only: no reference code, no resident.</summary>
public sealed record CashApplicationRow(Guid PropertyId, DateOnly MonthStart, string TypeCode, string CurrencyCode, decimal Amount, int Entries);

public sealed record CashApplicationFacts(IReadOnlyList<FinanceProperty> Properties, IReadOnlyList<CashApplicationRow> Rows);

/// <summary>The application types of <c>dw.FactCashApplication</c>.</summary>
public static class CashTypes
{
    public const string RentReceipt = "RENT_RECEIPT";
    public const string Reversal = "REVERSAL";
    public const string Adjustment = "ADJUSTMENT";
    public const string Other = "OTHER";
}

/// <summary>
/// Cash applied in a scope and period. <c>NetReceived</c> is receipts less reversals. Adjustments and other applications are reported on their own and are not netted in: the ledger
/// gives them no sign, so adding or subtracting them would be a guess. This is a cash-application summary, not operating cash flow (FIN-015), which needs approved cash-basis mapping.
/// </summary>
public sealed record CashTotals(decimal Receipts, decimal Reversals, decimal Adjustments, decimal Other, int Entries)
{
    public decimal NetReceived => Receipts - Reversals;
    public static readonly CashTotals None = new(0m, 0m, 0m, 0m, 0);
}

public sealed record CashMonth(DateOnly MonthStart, CashTotals Totals);

public sealed record CashProperty(FinanceProperty Property, bool HasData, CashTotals Totals);

/// <summary>Pure arithmetic over the summed rows. A month or property with no rows has zero entries (<c>HasData</c> false), which is "nothing applied", not a ratio.</summary>
public static class CashApplicationCalculator
{
    public static CashTotals Totals(IEnumerable<CashApplicationRow> rows)
    {
        decimal receipts = 0, reversals = 0, adjustments = 0, other = 0;
        var entries = 0;
        foreach (var r in rows)
        {
            entries += r.Entries;
            switch (r.TypeCode)
            {
                case CashTypes.RentReceipt: receipts += r.Amount; break;
                case CashTypes.Reversal: reversals += r.Amount; break;
                case CashTypes.Adjustment: adjustments += r.Amount; break;
                default: other += r.Amount; break;
            }
        }
        return new CashTotals(receipts, reversals, adjustments, other, entries);
    }

    public static IReadOnlyList<CashMonth> Months(FinancePeriod period, IReadOnlyList<CashApplicationRow> rows)
    {
        var list = new List<CashMonth>();
        for (var m = period.FromMonth; m <= period.ToMonth; m = m.AddMonths(1))
            list.Add(new CashMonth(m, Totals(rows.Where(r => r.MonthStart == m))));
        return list;
    }

    public static IReadOnlyList<CashProperty> Properties(IReadOnlyList<FinanceProperty> properties, IReadOnlyList<CashApplicationRow> rows) =>
        properties.Select(p =>
        {
            var own = rows.Where(r => r.PropertyId == p.PropertyId).ToList();
            return new CashProperty(p, own.Count > 0, Totals(own));
        }).ToList();
}

public sealed record CashApplicationResult(DateOnly AsOf, FinancePeriod Period, string CurrencyCode, CashTotals Total, IReadOnlyList<CashMonth> Months, IReadOnlyList<CashProperty> Properties,
    int PropertiesInScope, int PropertiesWithData, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface ICashApplicationStore
{
    /// <summary>Cash applications dated in the months between the two month starts (inclusive) for the caller's allowed properties.</summary>
    Task<CashApplicationFacts> CashAsync(long userKey, DateTime now, DateOnly fromMonth, DateOnly toMonth, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperCashApplicationStore(IDbConnectionFactory db) : ICashApplicationStore
{
    public async Task<CashApplicationFacts> CashAsync(long userKey, DateTime now, DateOnly fromMonth, DateOnly toMonth, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, fromMonth, toMonth, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };
        var properties = (await c.QueryAsync<FinanceProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopeSql.ScopedProperties}
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var rows = (await c.QueryAsync<CashApplicationRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, d.MonthStartDate AS MonthStart, f.ApplicationTypeCode AS TypeCode, cur.CurrencyCode, SUM(f.AppliedAmount) AS Amount, COUNT(*) AS Entries
            {ScopeSql.ScopedProperties}
            JOIN dw.FactCashApplication f ON f.PropertyKey = p.PropertyKey
            JOIN dw.DimDate d ON d.DateKey = f.ApplicationDateKey
            JOIN ref.Currency cur ON cur.CurrencyId = f.CurrencyId
            WHERE {ScopeSql.Filters} AND d.MonthStartDate BETWEEN @fromMonth AND @toMonth
            GROUP BY p.PublicId, d.MonthStartDate, f.ApplicationTypeCode, cur.CurrencyCode
            ORDER BY d.MonthStartDate, p.PublicId, f.ApplicationTypeCode
            """, args, cancellationToken: ct))).ToList();
        return new CashApplicationFacts(properties, rows);
    }
}

public interface ICashApplicationService
{
    Task<CashApplicationResult> CashAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the scoped store and qualifies the result like the other finance reads. One currency per answer; another currency is left out and said so, never converted.</summary>
public sealed class CashApplicationService(ICashApplicationStore store, IReferenceStore reference, IClock clock) : ICashApplicationService
{
    private const string Dataset = "FINANCIAL_ACTUALS";

    public async Task<CashApplicationResult> CashAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.CashAsync(userKey, clock.UtcNow, period.FromMonth, period.ToMonth, filter, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);
        var currency = facts.Rows.GroupBy(r => r.CurrencyCode).OrderByDescending(g => g.Sum(r => r.Entries)).Select(g => g.Key).FirstOrDefault() ?? "USD";
        var rows = facts.Rows.Where(r => r.CurrencyCode == currency).ToList();
        var warnings = new List<string>();
        if (rows.Count < facts.Rows.Count) warnings.Add($"{facts.Rows.Count - rows.Count} cash application sums in a currency other than {currency} are not included; nothing is converted.");
        var inScope = facts.Properties.Count;
        var withData = rows.Select(r => r.PropertyId).Distinct().Count();
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no cash applications in this period and are not in the totals.");
        if (rows.Any(r => r.TypeCode is CashTypes.Adjustment or CashTypes.Other)) warnings.Add("Adjustments and other applications are shown separately and are not part of net received: the ledger gives them no sign.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, inScope, withData, 0));
        return new CashApplicationResult(asOf, period, currency, CashApplicationCalculator.Totals(rows), CashApplicationCalculator.Months(period, rows), CashApplicationCalculator.Properties(facts.Properties, rows),
            inScope, withData, status, freshness, warnings, MetricRegistry.Version);
    }
}
