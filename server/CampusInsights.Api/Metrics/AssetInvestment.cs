using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>Untuned starting values for the asset investment measures (docs/kpi-fixtures.md section 13d).</summary>
public static class AssetInvestmentParameters
{
    /// <summary>A property whose DSCR is below this is flagged on the asset dashboard (a stand-in for a lender covenant, which the demo data does not hold).</summary>
    public const decimal DscrCovenant = 1.25m;

    /// <summary>Months of NOI behind the capitalization rate (trailing twelve months).</summary>
    public const int TrailingMonths = 12;
}

public sealed record UnderwritingRow(Guid PropertyId, DateOnly MonthStartDate, string VersionCode, string CurrencyCode, decimal NoiAmount);
public sealed record MilestoneCountRow(Guid PropertyId, int DueInPeriod, int CompletedInPeriod);
public sealed record ValuationRow(Guid PropertyId, DateOnly ValuationDate, string ValuationSourceCode, string CurrencyCode, decimal ValueAmount);
public sealed record DebtRow(Guid PropertyId, DateOnly MonthStartDate, string CurrencyCode, decimal DebtService, decimal ReplacementReserve);
public sealed record ProjectReturnRow(Guid ProjectId, string ProjectCode, string ProjectName, Guid? PropertyId, decimal BaselineAnnualNoi, decimal MeasuredAnnualNoi,
    DateOnly MeasuredThroughDate, string CurrencyCode, decimal InvestedCapital);

/// <summary>What the asset investment measures read, apart from the ledger: all in the caller's scope, amounts and counts only.</summary>
public sealed record AssetInvestmentFacts(IReadOnlyList<UnderwritingRow> Underwriting, IReadOnlyList<MilestoneCountRow> Milestones, IReadOnlyList<ValuationRow> Valuations,
    IReadOnlyList<DebtRow> Debt, IReadOnlyList<ProjectReturnRow> Projects, IReadOnlyList<ValuationRow>? ValuationHistory = null);

/// <summary>One property's asset investment figures. A measure without its inputs has no value (never 0).</summary>
public sealed record AssetPropertyInvestment(FinanceProperty Property, decimal? Noi, decimal? UnderwritingNoi, MetricValue UnderwritingVariance, decimal? UnderwritingVariancePercent,
    int MilestonesDue, int MilestonesCompleted, MetricValue MilestoneCompletion, decimal? Value, MetricValue CapRate, MetricValue Dscr, bool BelowDscrCovenant,
    decimal? DscrNoi = null);

public sealed record AssetProjectReturn(ProjectReturnRow Project, MetricValue Return);

public sealed record AssetInvestmentResult(MetricValue UnderwritingVariance, decimal? UnderwritingVariancePercent, MetricValue MilestoneCompletion, MetricValue ReturnOnCapital,
    MetricValue CapRate, MetricValue Dscr, IReadOnlyList<AssetPropertyInvestment> Properties, IReadOnlyList<AssetProjectReturn> Projects, int UnderwritingProperties, int MilestoneProperties,
    int CapRateProperties, int DscrProperties, int PropertiesBelowCovenant);

/// <summary>
/// AST-002 to AST-006, pure arithmetic over the property-month NOI the finance result already holds and the asset data. Every ratio is a ratio of sums over the properties that have
/// all of its inputs, never an average of property ratios. Only closed or restated months count; a property without an input is left out and counted, not treated as 0.
/// </summary>
public static class AssetInvestmentCalculator
{
    private static bool IsFinal(string? status) => status is PeriodStatuses.Closed or PeriodStatuses.Restated;

    /// <summary>NOI of each property-month that has ledger lines, in closed or restated months only.</summary>
    public static Dictionary<(Guid, DateOnly), decimal> FinalNoi(IEnumerable<FinanceLine> actuals, IEnumerable<FinancePeriodRow> periods)
    {
        var final = periods.Where(p => IsFinal(p.StatusCode)).Select(p => p.MonthStart).ToHashSet();
        var result = new Dictionary<(Guid, DateOnly), decimal>();
        foreach (var g in actuals.Where(l => final.Contains(l.MonthStart)).GroupBy(l => (l.PropertyId, l.MonthStart)))
        {
            var totals = FinanceCalculator.Totals(g);
            if (totals.HasRows) result[g.Key] = totals.Noi;
        }
        return result;
    }

    public static AssetInvestmentResult Compute(IReadOnlyList<FinanceProperty> properties, FinancePeriod period, IReadOnlyDictionary<(Guid, DateOnly), decimal> noi, AssetInvestmentFacts facts)
    {
        var rows = new List<AssetPropertyInvestment>();
        decimal uwActual = 0m, uwPlan = 0m, capNoi = 0m, capValue = 0m, dscrCash = 0m, dscrService = 0m;
        int uwCount = 0, capCount = 0, dscrCount = 0, due = 0, done = 0, milestoneCount = 0, belowCovenant = 0;
        var trailingStart = period.ToMonth.AddMonths(-(AssetInvestmentParameters.TrailingMonths - 1));

        foreach (var p in properties)
        {
            // AST-002: property-months with both an actual and an original underwriting NOI.
            decimal a = 0m, u = 0m;
            var compared = 0;
            for (var m = period.FromMonth; m <= period.ToMonth; m = m.AddMonths(1))
            {
                var plan = facts.Underwriting.FirstOrDefault(x => x.PropertyId == p.PropertyId && x.MonthStartDate == m);
                if (plan is null || !noi.TryGetValue((p.PropertyId, m), out var actual)) continue;
                a += actual; u += plan.NoiAmount; compared++;
            }
            var variance = compared == 0 ? MetricValue.Unavailable(MetricRegistry.UnderwritingNoiVariance, UnavailableReason.NoData) : MetricValue.Count(MetricRegistry.UnderwritingNoiVariance, a - u);
            decimal? variancePercent = compared > 0 && u != 0m ? (a - u) / Math.Abs(u) : null;
            if (compared > 0) { uwActual += a; uwPlan += u; uwCount++; }

            // AST-003: asset plan milestones due in the period and completed by the as-of date.
            var ms = facts.Milestones.FirstOrDefault(x => x.PropertyId == p.PropertyId);
            var msDue = ms?.DueInPeriod ?? 0;
            var msDone = ms?.CompletedInPeriod ?? 0;
            var completion = ms is null ? MetricValue.Unavailable(MetricRegistry.MilestoneCompletion, UnavailableReason.NoData) : MetricValue.Ratio(MetricRegistry.MilestoneCompletion, msDone, msDue);
            if (ms is not null) { due += msDue; done += msDone; milestoneCount++; }

            // AST-005: trailing twelve months NOI (every month closed) over the latest value estimate.
            decimal? ttm = null;
            var months = Enumerable.Range(0, AssetInvestmentParameters.TrailingMonths).Select(i => trailingStart.AddMonths(i)).ToList();
            if (months.All(m => noi.ContainsKey((p.PropertyId, m)))) ttm = months.Sum(m => noi[(p.PropertyId, m)]);
            var valuation = facts.Valuations.Where(v => v.PropertyId == p.PropertyId).OrderByDescending(v => v.ValuationDate).FirstOrDefault();
            var cap = ttm is { } t && valuation is { } val
                ? MetricValue.Ratio(MetricRegistry.ImpliedCapRate, t, val.ValueAmount)
                : MetricValue.Unavailable(MetricRegistry.ImpliedCapRate, UnavailableReason.NoData);
            if (cap.HasValue) { capNoi += ttm!.Value; capValue += valuation!.ValueAmount; capCount++; }

            // AST-006: net operating cash flow (NOI less the replacement reserve) over debt service, months with a debt row and a closed NOI.
            decimal cash = 0m, service = 0m, coveredNoi = 0m;
            var debtMonths = 0;
            foreach (var d in facts.Debt.Where(x => x.PropertyId == p.PropertyId && x.MonthStartDate >= period.FromMonth && x.MonthStartDate <= period.ToMonth))
            {
                if (!noi.TryGetValue((p.PropertyId, d.MonthStartDate), out var monthNoi)) continue;
                cash += monthNoi - d.ReplacementReserve; service += d.DebtService; coveredNoi += monthNoi; debtMonths++;
            }
            var dscr = debtMonths == 0 ? MetricValue.Unavailable(MetricRegistry.DebtServiceCoverage, UnavailableReason.NoData) : MetricValue.Ratio(MetricRegistry.DebtServiceCoverage, cash, service);
            if (dscr.HasValue) { dscrCash += cash; dscrService += service; dscrCount++; }
            var below = dscr.HasValue && dscr.Value < AssetInvestmentParameters.DscrCovenant;
            if (below) belowCovenant++;

            rows.Add(new AssetPropertyInvestment(p, compared == 0 ? null : a, compared == 0 ? null : u, variance, variancePercent, msDue, msDone, completion, valuation?.ValueAmount, cap, dscr, below, debtMonths == 0 ? null : coveredNoi));
        }

        // AST-004: completed projects with a measured benefit and invested capital.
        var projects = facts.Projects.Select(r => new AssetProjectReturn(r, MetricValue.Ratio(MetricRegistry.ReturnOnCapitalImprovement, r.MeasuredAnnualNoi - r.BaselineAnnualNoi, r.InvestedCapital))).ToList();
        var benefit = facts.Projects.Sum(r => r.MeasuredAnnualNoi - r.BaselineAnnualNoi);
        var invested = facts.Projects.Sum(r => r.InvestedCapital);
        var returnMetric = projects.Count == 0 ? MetricValue.Unavailable(MetricRegistry.ReturnOnCapitalImprovement, UnavailableReason.NoData)
            : MetricValue.Ratio(MetricRegistry.ReturnOnCapitalImprovement, benefit, invested);

        return new AssetInvestmentResult(
            uwCount == 0 ? MetricValue.Unavailable(MetricRegistry.UnderwritingNoiVariance, UnavailableReason.NoData) : MetricValue.Count(MetricRegistry.UnderwritingNoiVariance, uwActual - uwPlan),
            uwCount > 0 && uwPlan != 0m ? (uwActual - uwPlan) / Math.Abs(uwPlan) : null,
            milestoneCount == 0 ? MetricValue.Unavailable(MetricRegistry.MilestoneCompletion, UnavailableReason.NoData) : MetricValue.Ratio(MetricRegistry.MilestoneCompletion, done, due),
            returnMetric,
            capCount == 0 ? MetricValue.Unavailable(MetricRegistry.ImpliedCapRate, UnavailableReason.NoData) : MetricValue.Ratio(MetricRegistry.ImpliedCapRate, capNoi, capValue),
            dscrCount == 0 ? MetricValue.Unavailable(MetricRegistry.DebtServiceCoverage, UnavailableReason.NoData) : MetricValue.Ratio(MetricRegistry.DebtServiceCoverage, dscrCash, dscrService),
            rows, projects, uwCount, milestoneCount, capCount, dscrCount, belowCovenant);
    }
}

public interface IAssetInvestmentStore
{
    Task<AssetInvestmentFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly fromMonth, DateOnly toMonth, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Property-grain reads start from the caller's allowed properties. Projects are reached only through <c>app.fnAllowedProject</c>, never through property or region access.</summary>
public sealed class DapperAssetInvestmentStore(IDbConnectionFactory db) : IAssetInvestmentStore
{
    public async Task<AssetInvestmentFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly fromMonth, DateOnly toMonth, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, asOf, fromMonth, toMonth, toEnd = new DateOnly(toMonth.Year, toMonth.Month, DateTime.DaysInMonth(toMonth.Year, toMonth.Month)),
            regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };

        var underwriting = (await c.QueryAsync<UnderwritingRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, u.MonthStartDate, u.VersionCode, u.CurrencyCode, u.NoiAmount
            {ScopeSql.ScopedProperties}
            JOIN sem.fnUnderwritingNoi(@fromMonth, @toMonth) u ON u.PropertyKey = p.PropertyKey
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode, u.MonthStartDate
            """, args, cancellationToken: ct))).ToList();

        var milestones = (await c.QueryAsync<MilestoneCountRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, ISNULL(ms.DueInPeriod, 0) AS DueInPeriod, ISNULL(ms.CompletedInPeriod, 0) AS CompletedInPeriod
            {ScopeSql.ScopedProperties}
            JOIN sem.fnAssetPlanMilestones(@fromMonth, @toEnd, @asOf) ms ON ms.PropertyKey = p.PropertyKey
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();

        var valuations = (await c.QueryAsync<ValuationRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, v.ValuationDate, v.ValuationSourceCode, v.CurrencyCode, v.ValueAmount
            {ScopeSql.ScopedProperties}
            JOIN sem.fnPropertyValuationAsOf(@asOf) v ON v.PropertyKey = p.PropertyKey
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();

        var history = (await c.QueryAsync<ValuationRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, v.ValuationDate, v.ValuationSourceCode, cur.CurrencyCode, v.ValueAmount
            {ScopeSql.ScopedProperties}
            JOIN dw.FactPropertyValuation v ON v.PropertyKey = p.PropertyKey AND v.ValuationDate <= @asOf
            JOIN ref.Currency cur ON cur.CurrencyId = v.CurrencyId
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode, v.ValuationDate
            """, args, cancellationToken: ct))).ToList();

        var debt = (await c.QueryAsync<DebtRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, d.MonthStartDate, d.CurrencyCode, d.DebtService, d.ReplacementReserve
            {ScopeSql.ScopedProperties}
            JOIN sem.fnDebtService(@fromMonth, @toMonth) d ON d.PropertyKey = p.PropertyKey
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode, d.MonthStartDate
            """, args, cancellationToken: ct))).ToList();

        var projects = (await c.QueryAsync<ProjectReturnRow>(new CommandDefinition("""
            SELECT pr.PublicId AS ProjectId, pr.ProjectCode, pr.ProjectName, p.PublicId AS PropertyId, x.BaselineAnnualNoi, x.MeasuredAnnualNoi, x.MeasuredThroughDate, x.CurrencyCode, x.InvestedCapital
            FROM app.fnAllowedProject(@userKey, @now) ap
            JOIN dw.DimProject pr ON pr.ProjectKey = ap.ProjectKey
            JOIN sem.fnProjectReturns(@asOf) x ON x.ProjectKey = pr.ProjectKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = pr.PropertyKey
            LEFT JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
            LEFT JOIN dw.DimMarket m ON m.MarketKey = p.MarketKey
            LEFT JOIN dw.DimCampus cp ON cp.CampusKey = p.PrimaryCampusKey
            WHERE (@regionId IS NULL OR r.PublicId = @regionId) AND (@marketId IS NULL OR m.PublicId = @marketId)
              AND (@campusId IS NULL OR cp.PublicId = @campusId) AND (@propertyId IS NULL OR p.PublicId = @propertyId)
            ORDER BY pr.ProjectCode
            """, args, cancellationToken: ct))).ToList();

        return new AssetInvestmentFacts(underwriting, milestones, valuations, debt, projects, history);
    }
}

/// <summary>The asset investment answer for one scope and period: the result, the finance basis it rests on, and the warnings.</summary>
public sealed record AssetInvestmentAnswer(DateOnly AsOf, FinancePeriod Period, string CurrencyCode, AssetInvestmentResult Result, FinanceResult Finance, IReadOnlyList<string> Warnings,
    IReadOnlyList<ValuationRow>? ValuationHistory = null)
{
    public AnalyticsQuality Quality => new(Finance.Status, Finance.Freshness, Warnings);
    public bool HasData => Result.UnderwritingProperties + Result.MilestoneProperties + Result.CapRateProperties + Result.DscrProperties + Result.Projects.Count > 0;
}

public interface IAssetInvestmentService
{
    Task<AssetInvestmentAnswer> InvestmentAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, CancellationToken ct);
}

public sealed class AssetInvestmentService(IAssetInvestmentStore store, IFinanceStore financeStore, IFinanceService finance, IClock clock) : IAssetInvestmentService
{
    public async Task<AssetInvestmentAnswer> InvestmentAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, CancellationToken ct)
    {
        var result = await finance.FinanceAsync(userKey, asOf, period, filter, ct);

        // Closed NOI for the period and for the twelve months ending with it. The ledger is read through the same scoped finance store.
        var trailingStart = period.ToMonth.AddMonths(-(AssetInvestmentParameters.TrailingMonths - 1));
        var from = trailingStart < period.FromMonth ? trailingStart : period.FromMonth;
        var facts = await financeStore.FactsAsync(userKey, clock.UtcNow, from, period.ToMonth, filter, ct);
        var currency = result.CurrencyCode;
        var noi = AssetInvestmentCalculator.FinalNoi(facts.Actuals.Where(l => l.CurrencyCode == currency), facts.Periods);

        var asset = await store.FactsAsync(userKey, clock.UtcNow, asOf, period.FromMonth, period.ToMonth, filter, ct);
        var warnings = new List<string>(result.Warnings);
        var other = asset.Underwriting.Count(x => x.CurrencyCode != currency) + asset.Valuations.Count(x => x.CurrencyCode != currency) + asset.Debt.Count(x => x.CurrencyCode != currency)
            + asset.Projects.Count(x => x.CurrencyCode != currency);
        if (other > 0)
        {
            warnings.Add($"{other} underwriting, value, debt or project rows in a currency other than {currency} are not included; nothing is converted.");
            asset = new AssetInvestmentFacts(asset.Underwriting.Where(x => x.CurrencyCode == currency).ToList(), asset.Milestones, asset.Valuations.Where(x => x.CurrencyCode == currency).ToList(),
                asset.Debt.Where(x => x.CurrencyCode == currency).ToList(), asset.Projects.Where(x => x.CurrencyCode == currency).ToList(),
                asset.ValuationHistory?.Where(x => x.CurrencyCode == currency).ToList());
        }
        var computed = AssetInvestmentCalculator.Compute(facts.Properties, period, noi, asset);
        warnings.Add("Underwriting, asset plans, value estimates, debt and project benefits are synthetic demonstration data; none of it is a real appraisal, loan or plan.");
        if (computed.CapRateProperties < facts.Properties.Count && computed.CapRateProperties > 0)
            warnings.Add($"The implied cap rate covers {computed.CapRateProperties} of {facts.Properties.Count} properties: it needs twelve closed months of NOI and a value estimate.");
        if (computed.DscrProperties < facts.Properties.Count)
            warnings.Add($"DSCR covers {computed.DscrProperties} of {facts.Properties.Count} properties: a property with no debt has no coverage ratio.");
        if (computed.Projects.Count == 0) warnings.Add("No completed capital project with a measured benefit is in your project grants, so there is no return on capital improvement.");
        return new AssetInvestmentAnswer(asOf, period, currency, computed, result, warnings, asset.ValuationHistory);
    }
}
