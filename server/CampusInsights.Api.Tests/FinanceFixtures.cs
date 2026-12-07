using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>
/// The hand-calculated finance fixture of docs/kpi-fixtures.md section 13: two fictional properties (FX-A with 100 rentable beds, FX-B with 50), two months (October and
/// November 2026), four mapped accounts, actual, budget and forecast lines, and receivable snapshots. Every expected value in the finance tests is in that document.
/// </summary>
public static class FinanceFixtures
{
    public static readonly Guid A = Guid.Parse("f1000000-0000-0000-0000-00000000000a");
    public static readonly Guid B = Guid.Parse("f1000000-0000-0000-0000-00000000000b");
    public static readonly DateOnly Oct = new(2026, 10, 1);
    public static readonly DateOnly Nov = new(2026, 11, 1);
    public static readonly DateOnly AsOf = new(2026, 12, 6);

    public static readonly IReadOnlyList<FinanceProperty> Properties = [new(A, "FX-A", "Fixture A"), new(B, "FX-B", "Fixture B")];

    private static FinanceLine Line(Guid p, DateOnly month, string account, decimal amount, string? version = null, string? noiClass = null)
    {
        var (name, cls, category, controllable) = account switch
        {
            "4000" => ("Rental Revenue", NoiClasses.Revenue, "RENT", false),
            "4090" => ("Concessions and Rent Credits", NoiClasses.ContraRevenue, "CONCESSION", true),
            "5000" => ("Payroll and Benefits", NoiClasses.OperatingExpense, "PAYROLL", true),
            "5400" => ("Insurance", NoiClasses.OperatingExpense, "INSURANCE", false),
            "6100" => ("Legal Fees", NoiClasses.Unmapped, "LEGAL", true),
            _ => throw new ArgumentException(account),
        };
        return new FinanceLine(p, p == A ? "FX-A" : "FX-B", p == A ? "Fixture A" : "Fixture B", month, account, name, noiClass ?? cls, category, controllable, "USD", amount, version);
    }

    private static IReadOnlyList<FinanceLine> Lines(string? version, params (Guid P, DateOnly M, string Account, decimal Amount)[] rows) =>
        rows.Select(r => Line(r.P, r.M, r.Account, r.Amount, version)).ToList();

    public static readonly IReadOnlyList<FinanceLine> Actuals = Lines(null,
        (A, Oct, "4000", 100_000m), (A, Oct, "4090", 5_000m), (A, Oct, "5000", 40_000m), (A, Oct, "5400", 10_000m),
        (A, Nov, "4000", 110_000m), (A, Nov, "4090", 10_000m), (A, Nov, "5000", 42_000m), (A, Nov, "5400", 10_000m),
        (B, Oct, "4000", 40_000m), (B, Oct, "5000", 15_000m), (B, Oct, "5400", 5_000m),
        (B, Nov, "4000", 44_000m), (B, Nov, "4090", 2_000m), (B, Nov, "5000", 15_000m), (B, Nov, "5400", 5_000m));

    public static readonly IReadOnlyList<FinanceLine> Budget = Lines("FX-BUDGET-V1",
        (A, Oct, "4000", 100_000m), (A, Oct, "4090", 4_000m), (A, Oct, "5000", 44_000m), (A, Oct, "5400", 10_000m),
        (A, Nov, "4000", 100_000m), (A, Nov, "4090", 4_000m), (A, Nov, "5000", 44_000m), (A, Nov, "5400", 10_000m),
        (B, Oct, "4000", 40_000m), (B, Oct, "4090", 1_000m), (B, Oct, "5000", 14_000m), (B, Oct, "5400", 5_000m),
        (B, Nov, "4000", 40_000m), (B, Nov, "4090", 1_000m), (B, Nov, "5000", 14_000m), (B, Nov, "5400", 5_000m));

    public static readonly IReadOnlyList<FinanceLine> Forecast = Lines("FX-FORECAST-V2",
        (A, Oct, "4000", 102_000m), (A, Oct, "4090", 5_000m), (A, Oct, "5000", 43_000m), (A, Oct, "5400", 10_000m),
        (A, Nov, "4000", 102_000m), (A, Nov, "4090", 5_000m), (A, Nov, "5000", 43_000m), (A, Nov, "5400", 10_000m),
        (B, Oct, "4000", 41_000m), (B, Oct, "4090", 1_500m), (B, Oct, "5000", 14_500m), (B, Oct, "5400", 5_000m),
        (B, Nov, "4000", 41_000m), (B, Nov, "4090", 1_500m), (B, Nov, "5000", 14_500m), (B, Nov, "5400", 5_000m));

    public static readonly IReadOnlyList<FinanceBedRow> Beds = [new(A, Oct, 100), new(A, Nov, 100), new(B, Oct, 50), new(B, Nov, 50)];

    public static readonly IReadOnlyList<FinancePeriodRow> ClosedPeriods = [new(Oct, PeriodStatuses.Closed), new(Nov, PeriodStatuses.Closed)];

    public static readonly IReadOnlyList<FinancePeriodRow> OpenPeriods = [new(Oct, PeriodStatuses.Closed), new(Nov, PeriodStatuses.Provisional)];

    public static FinanceFacts Facts(IReadOnlyList<FinancePeriodRow>? periods = null) => new(Properties, Actuals, Budget, Forecast, Beds, periods ?? ClosedPeriods);

    /// <summary>One more ledger line on an account that has no approved mapping.</summary>
    public static FinanceLine UnmappedLine() => Line(A, Oct, "6100", 999m);

    public static ReceivableRow R(Guid p, string bucket, decimal open) => new(p, new DateOnly(2026, 11, 30), bucket, "USD", open, bucket == "CURRENT" ? 0m : open);

    public static readonly IReadOnlyList<ReceivableRow> Receivables =
    [
        R(A, "CURRENT", 50_000m), R(A, "1_30", 10_000m), R(A, "31_60", 5_000m), R(A, "61_90", 3_000m), R(A, "90_PLUS", 2_000m),
        R(B, "CURRENT", 20_000m), R(B, "1_30", 4_000m), R(B, "31_60", 1_000m), R(B, "61_90", 0m), R(B, "90_PLUS", 0m),
    ];
}

/// <summary>
/// The finance store over the fixture. The finance user (key 102) sees both properties; nobody else sees anything. It applies the same property filter the real store
/// applies after the scope join, so the 404 for an out-of-scope property is tested without SQL Server.
/// </summary>
public sealed class FixtureFinanceStore(FinanceFacts? facts = null, IReadOnlyList<ReceivableRow>? receivables = null) : IFinanceStore
{
    private readonly FinanceFacts _facts = facts ?? FinanceFixtures.Facts();
    private readonly IReadOnlyList<ReceivableRow> _receivables = receivables ?? FinanceFixtures.Receivables;

    public long? LastUserKey { get; private set; }
    public DateOnly? LastFromMonth { get; private set; }
    public DateOnly? LastToMonth { get; private set; }

    private static bool Visible(long userKey, Guid property, OccupancyFilter f) => userKey == 102 && (f.PropertyId is null || f.PropertyId == property);

    public Task<FinanceFacts> FactsAsync(long userKey, DateTime now, DateOnly fromMonth, DateOnly toMonth, OccupancyFilter f, CancellationToken ct)
    {
        (LastUserKey, LastFromMonth, LastToMonth) = (userKey, fromMonth, toMonth);
        bool InPeriod(DateOnly m) => m >= fromMonth && m <= toMonth;
        return Task.FromResult(new FinanceFacts(
            _facts.Properties.Where(p => Visible(userKey, p.PropertyId, f)).ToList(),
            _facts.Actuals.Where(l => Visible(userKey, l.PropertyId, f) && InPeriod(l.MonthStart)).ToList(),
            _facts.Budget.Where(l => Visible(userKey, l.PropertyId, f) && InPeriod(l.MonthStart)).ToList(),
            _facts.Forecast.Where(l => Visible(userKey, l.PropertyId, f) && InPeriod(l.MonthStart)).ToList(),
            _facts.Beds.Where(b => Visible(userKey, b.PropertyId, f) && InPeriod(b.MonthStart)).ToList(),
            _facts.Periods.Where(p => InPeriod(p.MonthStart)).ToList()));
    }

    public Task<ReceivablesFacts> ReceivablesAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter f, CancellationToken ct) =>
        Task.FromResult(new ReceivablesFacts(
            FinanceFixtures.Properties.Where(p => Visible(userKey, p.PropertyId, f)).ToList(),
            _receivables.Where(r => Visible(userKey, r.PropertyId, f) && r.SnapshotDate <= asOf).ToList()));
}
