using System.Globalization;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The home, measure and performance tools (TE4). Each reads through the same service as its page, as the person.</summary>
public sealed partial class ToolService
{
    private Task<ToolRun>? InsightTool(string code, UserRecord user, IReadOnlySet<string> permissions, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs,
        IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "work-rollup" => WorkRollupAsync(user, scope, ct),
        "kpi-gap" => KpiToolAsync(user.Id, permissions, scope, choices, ToolCalculators.KpiGap, ct),
        "kpi-move" => KpiToolAsync(user.Id, permissions, scope, choices, ToolCalculators.KpiMove, ct),
        "kpi-trend" => KpiToolAsync(user.Id, permissions, scope, choices, ToolCalculators.KpiTrend, ct),
        "beds-needed" => BedsNeededAsync(user.Id, scope, ct),
        "renewal-target" => RenewalTargetAsync(user.Id, scope, inputs, ct),
        "funnel-leak" => FunnelLeakAsync(user.Id, scope, choices, ct),
        "offline-cost" => OfflineCostAsync(user.Id, scope, inputs, ct),
        "plan-runway" => PlanRunwayAsync(user, scope, choices, ct),
        "capacity-check" => CapacityCheckAsync(user, permissions, scope, choices, ct),
        "target-sanity" => TargetSanityAsync(user, permissions, scope, choices, ct),
        "record-expiry" => RecordExpiryAsync(user, permissions, scope, inputs, choices, ct),
        "noi-run-rate" => FinanceAsync(user.Id, scope, r => ToolCalculators.NoiRunRate(r.Months, r.Period, r.CurrencyCode, inputs), ct),
        "month-brief" => FinanceAsync(user.Id, scope, r => ToolCalculators.MonthBrief(r.Months, r.CurrencyCode), ct),
        "account-whatif" => AccountWhatIfAsync(user.Id, scope, inputs, choices, ct),
        "per-bed" => PerBedAsync(user.Id, scope, choices, ct),
        "noi-branch" => NoiBranchAsync(user.Id, scope, choices, ct),
        "noi-recover" => FinanceAsync(user.Id, scope, r => ToolCalculators.NoiRecover(r.Tree, r.CurrencyCode, inputs), ct),
        "watch-distance" => AssetAsync(user.Id, scope, a => ToolCalculators.WatchDistance(a.Finance.Properties), ct),
        "improvement-payback" => AssetAsync(user.Id, scope, a => ToolCalculators.ImprovementPayback(a.Result.CapRate, a.Result.ReturnOnCapital, a.CurrencyCode, inputs), ct),
        "uw-change" => AssetAsync(user.Id, scope, a => ToolCalculators.UnderwritingChange(a.Result.Properties, a.CurrencyCode, inputs), ct),
        "schedule-slip" => ScheduleSlipAsync(user, scope, choices, ct),
        "baseline-band" => BaselineBandAsync(user.Id, scope, ct),
        "scenarios-side" => ScenariosSideAsync(user.Id, scope, ct),
        "asof-change" => AsOfChangeAsync(user.Id, scope, choices, ct),
        _ => null,
    };

    private async Task<ToolRun> WorkRollupAsync(UserRecord user, ToolScope s, CancellationToken ct)
    {
        var exceptions = await queues.ListExceptionsAsync(user, new ExceptionFilter(s.Filter.RegionId, s.Filter.PropertyId, null, null), null, ActionService.MaxPageSize, ct);
        var actions = await queues.ListActionsAsync(user, new ActionFilter(s.Filter.PropertyId, null, null, true), null, ActionService.MaxPageSize, ct);
        const string noProperty = "No property";
        var items = actions.Items.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled))
            .Select(a => new RollupItem(a.PropertyName ?? noProperty, DateOnly.FromDateTime(a.CreatedAtUtc), true, a.IsOverdue))
            .Concat(exceptions.Items.Where(e => e.StatusCode is not (Lifecycle.Resolved or Lifecycle.Dismissed))
                .Select(e => new RollupItem(e.PropertyName ?? noProperty, e.DetectedAtUtc is { } at ? DateOnly.FromDateTime(at) : clock.Today, false, false)))
            .ToList();
        return Recorded(ToolCalculators.WorkRollup(items, clock.Today, actions.Page.HasMore || exceptions.Page.HasMore), true);
    }

    /// <summary>A tool over one measure's page. The measure is the page's, else the first the person may see; the KPI service checks its permission again.</summary>
    private async Task<ToolRun> KpiToolAsync(long userKey, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices,
        Func<KpiDetailData, ToolChooserData, ToolResultData> work, CancellationToken ct)
    {
        var measures = KpiService.BrokenDown(permissions).Select(MetricRegistry.Get).OrderBy(m => m.Name, StringComparer.Ordinal).ToList();
        MetricDefinitionEntry? definition = measures.FirstOrDefault();
        if (choices.TryGetValue("metric", out var code) && !MetricRegistry.TryGet(code, out definition)) throw ApiException.NotFound();
        if (definition is null) throw ApiException.NotFound();
        var result = await kpis.DetailAsync(userKey, permissions, definition, new KpiRequest(s.AsOf, s.TermType, s.AcademicYearId, s.Filter), ct);
        if (result.PropertiesInScope is { } inScope) RequireProperty(s, inScope);
        var chooser = Chooser("metric", "Measure", measures, definition, m => m.Code, m => m.Name);
        return new ToolRun(work(result.Data, chooser), result.Quality, result.HasValue);
    }

    private async Task<ToolRun> BedsNeededAsync(long userKey, ToolScope s, CancellationToken ct)
    {
        var r = await occupancy.OccupancyAsync(userKey, s.AsOf, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        return new ToolRun(ToolCalculators.BedsNeeded(r.Metrics.LeasedOccupancy, r.Properties), new AnalyticsQuality(r.Status, r.Freshness, r.Warnings), r.Metrics.LeasedOccupancy.HasValue);
    }

    private async Task<ToolRun> FunnelLeakAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(userKey, s, choices, ct);
        var from = s.AsOf.AddDays(-LeasingParameters.DefaultCohortDays);
        var r = await leasing.FunnelAsync(userKey, s.AsOf, from, s.AsOf, s.Filter with { PropertyId = null }, ct);
        return new ToolRun(ToolCalculators.FunnelLeak(r.Properties, property?.PropertyId, chooser), r.Quality, property is not null);
    }

    private async Task<ToolRun> OfflineCostAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var o = await occupancy.OccupancyAsync(userKey, s.AsOf, s.Filter, ct);
        RequireProperty(s, o.PropertiesInScope);
        var (from, to) = renewals.ResolvePeriod(s.AsOf, null, null);
        var rent = await renewals.RentAsync(userKey, s.AsOf, from, to, s.Filter, ct);
        return new ToolRun(ToolCalculators.OfflineCost(o.Properties, rent.Metrics.AverageRent, rent.CurrencyCode, inputs),
            DashboardService.Merge([new AnalyticsQuality(o.Status, o.Freshness, o.Warnings), new AnalyticsQuality(rent.Status, rent.Freshness, rent.Warnings)]), o.PropertiesWithData > 0);
    }

    private async Task<ToolRun> PlanRunwayAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var sheet = property is null ? null : await pricing.SheetAsync(user, property.PropertyId, ct);
        return Recorded(ToolCalculators.PlanRunway(sheet, s.AsOf, chooser), sheet is not null);
    }

    private async Task<(PropertyStructureData? Structure, ToolChooserData Chooser)> StructureAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s,
        IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        return (property is null ? null : await structures.StructureAsync(user, permissions, property.PropertyId, s.AsOf, ct), chooser);
    }

    private async Task<ToolRun> CapacityCheckAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (structure, chooser) = await StructureAsync(user, permissions, s, choices, ct);
        var counted = structure is null ? null
            : (await occupancy.OccupancyAsync(user.Id, s.AsOf, new OccupancyFilter(PropertyId: structure.PropertyId), ct)).Metrics.TotalPhysicalInventory;
        return Recorded(ToolCalculators.CapacityCheck(structure, counted, chooser), structure is not null);
    }

    private async Task<ToolRun> TargetSanityAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (structure, chooser) = await StructureAsync(user, permissions, s, choices, ct);
        var now = new Dictionary<string, decimal?>(StringComparer.Ordinal);
        string? currency = null;
        if (structure is not null)
        {
            var filter = new OccupancyFilter(PropertyId: structure.PropertyId);
            now["OCC-005"] = (await occupancy.OccupancyAsync(user.Id, s.AsOf, filter, ct)).Metrics.PhysicalOccupancy.Value;
            if (await leasing.ResolveYearAsync(s.AcademicYearId, s.TermType, s.AsOf, ct) is { } year)
                now["OCC-006"] = (await occupancy.PreleasingAsync(user.Id, s.AsOf, year.AcademicYearId, s.TermType, filter, ct)).Preleasing.Value;
            // NOI only for those who may read it; the column is otherwise empty.
            if (permissions.Contains(PermissionCodes.FinanceRead))
            {
                var from = FinanceCalculator.LastCompleteMonth(s.AsOf).AddMonths(-11);
                var f = await finance.FinanceAsync(user.Id, s.AsOf, finance.ResolvePeriod(s.AsOf, from, null), filter, ct);
                now["FIN-003"] = f.Metrics.Noi.Value;
                currency = f.CurrencyCode;
            }
        }
        return Recorded(ToolCalculators.TargetSanity(structure?.Targets ?? [], now, chooser, currency), structure is not null);
    }

    private async Task<ToolRun> RecordExpiryAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, decimal> inputs,
        IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (structure, chooser) = await StructureAsync(user, permissions, s, choices, ct);
        return Recorded(ToolCalculators.RecordExpiry(structure?.Documents ?? [], s.AsOf, chooser, inputs), structure is not null);
    }

    private async Task<ToolRun> AccountWhatIfAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var r = await finance.FinanceAsync(userKey, s.AsOf, finance.ResolvePeriod(s.AsOf, null, null), s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        var accounts = r.Accounts.Where(a => a.NoiClassCode is NoiClasses.Revenue or NoiClasses.ContraRevenue or NoiClasses.OperatingExpense)
            .OrderByDescending(a => Math.Abs(a.Actual)).ThenBy(a => a.AccountCode, StringComparer.Ordinal).ToList();
        var account = Pick(accounts, choices, "account", a => a.AccountCode);
        var chooser = Chooser("account", "Account", accounts, account, a => a.AccountCode, a => $"{a.AccountCode} {a.AccountName}");
        return new ToolRun(ToolCalculators.AccountWhatIf(account, r.Metrics.Noi.Value, r.CurrencyCode, chooser, inputs), r.Quality, account is not null);
    }

    private async Task<ToolRun> PerBedAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(userKey, s, choices, ct);
        var all = s.Filter with { PropertyId = null };
        var f = await finance.FinanceAsync(userKey, s.AsOf, finance.ResolvePeriod(s.AsOf, null, null), all, ct);
        var o = await occupancy.OccupancyAsync(userKey, s.AsOf, all, ct);
        return new ToolRun(ToolCalculators.PerBed(property?.PropertyId, f.Properties, o.Properties, f.CurrencyCode, chooser),
            DashboardService.Merge([f.Quality, new AnalyticsQuality(o.Status, o.Freshness, o.Warnings)]), property is not null);
    }

    private async Task<ToolRun> NoiBranchAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var r = await finance.FinanceAsync(userKey, s.AsOf, finance.ResolvePeriod(s.AsOf, null, null), s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        var branches = ToolCalculators.NoiBranches(r.Tree);
        var branch = Pick(branches, choices, "branch", b => b.Label);
        var chooser = Chooser("branch", "Category", branches, branch, b => b.Label, b => b.Label);
        return new ToolRun(ToolCalculators.NoiBranch(branch, r.CurrencyCode, chooser), r.Quality, branch is not null);
    }

    private async Task<ToolRun> ScheduleSlipAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (r, project, chooser) = await ProjectAsync(user.Id, s, choices, ct);
        IReadOnlyList<StageGateData> list = project is null ? [] : (await gates.GatesAsync(user, project.Project.ProjectId, ct)).Gates;
        return new ToolRun(ToolCalculators.ScheduleSlip(project, list, chooser), r.Quality, project is not null);
    }

    private async Task<ToolRun> BaselineBandAsync(long userKey, ToolScope s, CancellationToken ct)
    {
        var baseline = await forecasts.PaceAsync(userKey, s.AsOf, s.TermType, s.Filter, ct);
        RequireProperty(s, baseline.Properties.Count);
        return new ToolRun(ToolCalculators.BaselineBand(baseline.Forecast), baseline.Quality, baseline.Forecast is not null);
    }

    private async Task<ToolRun> ScenariosSideAsync(long userKey, ToolScope s, CancellationToken ct)
    {
        var rows = (await savedScenarios.ListAsync(userKey, ct)).OrderByDescending(r => r.CreatedAtUtc).Take(InsightToolParameters.Scenarios).ToList();
        var worked = new List<(string Name, ScenarioResult Result)>();
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        foreach (var row in rows)
        {
            if (JsonSerializer.Deserialize<StoredScenario>(row.ParametersJson, json) is not { } x) continue;
            var termType = (x.TermType ?? s.TermType).Trim().ToUpperInvariant();
            worked.Add((row.ScenarioName, await scenarios.EvaluateAsync(userKey, x.AsOfDate ?? s.AsOf, termType, new OccupancyFilter(x.RegionId, x.MarketId, x.CampusId, x.PropertyId),
                new ScenarioInput(x.PaceShiftPoints, x.RentChangePercent, x.OfflineBeds), ct)));
        }
        var quality = worked.Count == 0 ? RecordQuality() : DashboardService.Merge(worked.Select(w => w.Result.Quality).ToList());
        return new ToolRun(ToolCalculators.ScenariosSide(worked), quality, worked.Count > 0);
    }

    private async Task<ToolRun> AsOfChangeAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var since = choices.TryGetValue("since", out var written) ? DateOnly.ParseExact(written, "yyyy-MM-dd", CultureInfo.InvariantCulture) : s.AsOf.AddDays(-InsightToolParameters.SinceDays);
        var now = await occupancy.OccupancyAsync(userKey, s.AsOf, s.Filter, ct);
        RequireProperty(s, now.PropertiesInScope);
        var quality = new AnalyticsQuality(now.Status, now.Freshness, now.Warnings);
        if (since >= s.AsOf) return new ToolRun(ToolCalculators.AsOfChange(since, s.AsOf, null, null, null, null), quality, false);

        var then = await occupancy.OccupancyAsync(userKey, since, s.Filter, ct);
        var year = await leasing.ResolveYearAsync(s.AcademicYearId, s.TermType, s.AsOf, ct);
        var leasedNow = year is null ? null : (await leasing.SummaryAsync(userKey, s.AsOf, year, s.TermType, s.Filter, ct)).Metrics.NetLeasedBeds;
        var leasedThen = year is null ? null : (await leasing.SummaryAsync(userKey, since, year, s.TermType, s.Filter, ct)).Metrics.NetLeasedBeds;
        return new ToolRun(ToolCalculators.AsOfChange(since, s.AsOf, then.Metrics, now.Metrics, leasedThen, leasedNow), quality, now.PropertiesWithData > 0);
    }

    private async Task<ToolRun> RenewalTargetAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var r = await renewals.RenewalsAsync(userKey, s.AsOf, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        return new ToolRun(ToolCalculators.RenewalTarget(r.Properties, r.Metrics.ConversionRate, inputs), r.Quality, r.PropertiesWithData > 0);
    }
}
