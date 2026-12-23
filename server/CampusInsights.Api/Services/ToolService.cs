using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The page's scope a tool starts from.</summary>
public sealed record ToolScope(DateOnly AsOf, string TermType, Guid? AcademicYearId, OccupancyFilter Filter);

public sealed record ToolRun(ToolResultData Data, AnalyticsQuality Quality, bool HasValue);

public interface IToolService
{
    Task<ToolRun> RunAsync(UserRecord user, IReadOnlySet<string> permissions, ToolSpec tool, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<Guid> propertyIds,
        IReadOnlyDictionary<string, string> choices, CancellationToken ct);
}

/// <summary>
/// Runs a calculating tool: reads through the same scoped services as the dashboards, as the signed-in person, and hands the figures to <see cref="ToolCalculators"/>. A tool writes nothing:
/// every dependency here only reads (a test keeps it so). A property outside the person's scope is a 404 that reveals nothing.
/// </summary>
public sealed class ToolService(IForecastStore paceHistory, IForecastService forecasts, ILeasingService leasing, IOccupancyService occupancy, IRenewalService renewals, IScenarioService scenarios,
    IFinanceService finance, IAssetInvestmentService assets, IFacilitiesService facilities, IExpenseService expenses, IDevelopmentService development, IProjectGateReader gates,
    IMarketingService marketing, IWorkReader queues, IPartnershipService partnerships, ILegalService legal, IInvestorService investors, IDatasetReader datasets,
    IReviewFactsReader reviews, IPricingReader pricing, ICollectionsReader collections, ITurnReader turnBoard, IClock clock) : IToolService
{
    public Task<ToolRun> RunAsync(UserRecord user, IReadOnlySet<string> permissions, ToolSpec tool, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<Guid> propertyIds,
        IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var userKey = user.Id;
        return tool.Code switch
        {
            "pace-target" => PaceTargetAsync(userKey, scope, inputs, ct),
            "net-rent" => NetRentAsync(userKey, scope, inputs, ct),
            "funnel-back" => FunnelBackAsync(userKey, scope, inputs, ct),
            "whatif" => WhatIfAsync(userKey, scope, inputs, ct),
            "compare" => CompareAsync(userKey, scope, propertyIds, ct),
            "noi-sense" => FinanceAsync(userKey, scope, r => ToolCalculators.NoiSensitivity(r.Period, r.CurrencyCode, r.Actual, r.Budget, inputs), ct),
            "variance-note" => FinanceAsync(userKey, scope, r => ToolCalculators.VarianceNote(r.Period, r.CurrencyCode, r.NoiVsBudget, r.Accounts, inputs), ct),
            "close-check" => CloseCheckAsync(userKey, permissions, scope, ct),
            "collect" => CollectAsync(userKey, scope, inputs, ct),
            "dscr" => CovenantAsync(userKey, scope, inputs, ct),
            "value" => AssetAsync(userKey, scope, a => ToolCalculators.ValueAtCapRate(a.CurrencyCode, a.Result.CapRate, inputs), ct),
            "backlog" => FacilitiesAsync(userKey, scope, (r, days) => ToolCalculators.Backlog((int)(r.Metrics.OpenWorkOrders.Value ?? 0m), r.OverdueOpen, r.Priorities.Sum(p => p.Completed), days, inputs), ct),
            "turns" => FacilitiesAsync(userKey, scope, (r, _) => ToolCalculators.TurnCapacity(r.Exposure, r.Metrics.TurnCycleTime, inputs), ct),
            "vendor-sheet" => VendorSheetAsync(userKey, scope, choices, ct),
            "rate-check" => RateCheckAsync(user, scope, inputs, choices, ct),
            "payment-plan" => PaymentPlanAsync(user, scope, inputs, choices, ct),
            "move-in" => MoveInAsync(user, scope, inputs, choices, ct),
            "repair-replace" => RepairReplaceAsync(user, scope, inputs, choices, ct),
            "renewal-price" => RenewalPriceAsync(userKey, scope, inputs, choices, ct),
            "utility-saving" => UtilitySavingAsync(userKey, scope, inputs, choices, ct),
            "demand-check" => DemandCheckAsync(userKey, scope, inputs, choices, ct),
            "refinance" => RefinanceAsync(userKey, scope, inputs, choices, ct),
            "overtime-hire" => OvertimeHireAsync(userKey, scope, inputs, choices, ct),
            "headroom" => HeadroomAsync(userKey, scope, inputs, choices, ct),
            "gate-check" => GateCheckAsync(user, scope, choices, ct),
            "visit" => VisitAsync(user, scope, choices, ct),
            "channel-shift" => ChannelShiftAsync(userKey, scope, inputs, choices, ct),
            "deadlines" => DeadlinesAsync(userKey, permissions, scope, choices, ct),
            "capital" => CapitalAsync(userKey, scope, inputs, choices, ct),
            "blast" => DatasetReachAsync(choices, ct),
            "lead-plan" => DeskAsync(userKey, scope, async r => ToolCalculators.LeadFollowUp((await reviews.LeadsAsync(r, ct)).Waiting, r.AsOf, inputs), ct),
            "renewal-offer" => DeskAsync(userKey, scope, async r => ToolCalculators.RenewalOffer((await reviews.RenewalsAsync(r, ct)).Leases, inputs), ct),
            "billing-fix" => DeskAsync(userKey, scope, async r => ToolCalculators.BillingPutRight((await reviews.AssuranceAsync(r, ct)).Leases, inputs), ct),
            "screening-queue" => DeskAsync(userKey, scope, async r => ToolCalculators.ScreeningQueue((await reviews.ScreeningAsync(r, ct)).Checks, r.AsOf, inputs), ct),
            "relet-value" => DeskAsync(userKey, scope, async r => ToolCalculators.ReletValue((await reviews.ChangesAsync(r, ct)).Leases, inputs), ct),
            "bed-fill" => DeskAsync(userKey, scope, async r => ToolCalculators.BedFill(await reviews.AssignmentsAsync(r, ct), inputs), ct),
            "deposit-clock" => DeskAsync(userKey, scope, async r => ToolCalculators.DepositClock((await reviews.DepositsAsync(r, ct)).Deposits, r.AsOf, inputs), ct),
            "cash-outlook" => DeskAsync(userKey, scope, async r => ToolCalculators.CashOutlook(await reviews.PaymentsAsync(r, ct), r.AsOf, inputs), ct),
            "addon-price" => AddOnPriceAsync(userKey, scope, inputs, choices, ct),
            "summer-block" => DeskAsync(userKey, scope, async r => ToolCalculators.SummerBlock((await reviews.ShortStaysAsync(r, ct)).Stays, r.AsOf, inputs), ct),
            "move-staffing" => DeskAsync(userKey, scope, async r => ToolCalculators.MoveWeekend((await reviews.MoveDaysAsync(r, ct)).Slots, r.AsOf, inputs), ct),
            "appeal-value" => DeskAsync(userKey, scope, async r => ToolCalculators.AppealValueCheck((await reviews.TaxAsync(r, ct)).Assessments, r.AsOf, inputs), ct),
            "cash-stress" => DeskAsync(userKey, scope, async r => ToolCalculators.CashStress((await reviews.CashAsync(r, ct)).Weeks, inputs), ct),
            "deal-price" => DeskAsync(userKey, scope, async r => ToolCalculators.DealPrice((await reviews.DealsAsync(r, ct)).Deals, inputs), ct),
            "fee-at-risk" => DeskAsync(userKey, scope, async r => ToolCalculators.FeeAtRisk((await reviews.AgreementsAsync(r, ct)).Fees, r.AsOf, inputs), ct),
            "storm-loss" => DeskAsync(userKey, scope, async r => ToolCalculators.StormLoss((await reviews.EmergenciesAsync(r, ct)).Plans, inputs), ct),
            "energy-penalty" => DeskAsync(userKey, scope, async r => ToolCalculators.EnergyPenalty((await reviews.EnergyAsync(r, ct)).Years, inputs), ct),
            "licence-runway" => DeskAsync(userKey, scope, async r => ToolCalculators.LicenceRunway(await reviews.LicencesAsync(r, ct), r.AsOf, inputs), ct),
            "replace-budget" => DeskAsync(userKey, scope, async r => ToolCalculators.ReplaceBudget((await reviews.ConditionAsync(r, ct)).Units, r.AsOf, inputs), ct),
            "opening-slip" => DeskAsync(userKey, scope, async r => ToolCalculators.OpeningSlip(await reviews.OpeningsAsync(r, ct), inputs), ct),
            "hold-sell" => AssetAsync(userKey, scope, a => ToolCalculators.HoldSell(a.CurrencyCode, a.Result.CapRate, inputs), ct),
            "reorder-point" => DeskAsync(userKey, scope, _ => Task.FromResult(ToolCalculators.ReorderPoint(inputs)), ct),
            "monthly-cost" => DeskAsync(userKey, scope, _ => Task.FromResult(ToolCalculators.MonthlyCost(inputs)), ct),
            "penalty-exposure" => DeskAsync(userKey, scope, async r => ToolCalculators.PenaltyExposure(
                ToolCatalog.DepositSource.All(permissions.Contains) ? await reviews.DepositsAsync(r, ct) : null,
                ToolCatalog.EnergySource.All(permissions.Contains) ? await reviews.EnergyAsync(r, ct) : null,
                ToolCatalog.LicenceSource.All(permissions.Contains) ? await reviews.LicencesAsync(r, ct) : null, r.AsOf), ct),
            _ => throw ApiException.NotFound(),
        };
    }

    /// <summary>A tool over a review's own records, with the same property check as the review.</summary>
    private async Task<ToolRun> DeskAsync(long userKey, ToolScope s, Func<ReviewScope, Task<ToolResultData>> work, CancellationToken ct)
    {
        var scope = Records(userKey, s);
        RequireProperty(s, (await reviews.PropertiesAsync(scope, ct)).Count);
        return Recorded(await work(scope), true);
    }

    private async Task<ToolRun> AddOnPriceAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var scope = Records(userKey, s);
        RequireProperty(s, (await reviews.PropertiesAsync(scope, ct)).Count);
        var stock = (await reviews.AddOnsAsync(scope, ct)).Stock;
        var kinds = stock.Select(x => x.KindCode).Distinct().Order(StringComparer.Ordinal).Select(k => new Option(k, ReviewCatalog.Words(k))).ToList();
        var kind = Pick(kinds, choices, "kind", k => k.Value);
        var data = ToolCalculators.AddOnPrice(stock.Where(x => x.KindCode == kind?.Value).ToList(), inputs, [Chooser("kind", "What", kinds, kind, k => k.Value, k => k.Label)]);
        return Recorded(data, kind is not null);
    }

    private static void RequireProperty(ToolScope scope, int inScope)
    {
        if (scope.Filter.PropertyId is not null && inScope == 0) throw ApiException.NotFound();
    }

    /// <summary>The option the person chose, else the first. A value that is not an option is a 404, whether or not it exists elsewhere.</summary>
    private static T? Pick<T>(IReadOnlyList<T> items, IReadOnlyDictionary<string, string> choices, string key, Func<T, string> value) where T : class =>
        choices.TryGetValue(key, out var chosen) ? items.FirstOrDefault(x => value(x) == chosen) ?? throw ApiException.NotFound() : items.FirstOrDefault();

    private static ToolChooserData Chooser<T>(string key, string label, IReadOnlyList<T> items, T? selected, Func<T, string> value, Func<T, string> name) where T : class =>
        new(key, label, selected is null ? null : value(selected), items.Select(x => new ToolOptionData(value(x), name(x))).ToList());

    private async Task<ToolRun> FacilitiesAsync(long userKey, ToolScope s, Func<FacilitiesResult, int, ToolResultData> work, CancellationToken ct)
    {
        var (from, to) = facilities.ResolvePeriod(s.AsOf, null, null);
        var r = await facilities.FacilitiesAsync(userKey, s.AsOf, from, to, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        return new ToolRun(work(r, to.DayNumber - from.DayNumber), r.Quality, r.PropertiesWithData > 0);
    }

    private async Task<ToolRun> VendorSheetAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (from, to) = expenses.ResolvePeriod(s.AsOf, null, null);
        var r = await expenses.AnalyseAsync(userKey, s.AsOf, from, to, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        var vendors = r.Vendors.OrderByDescending(v => v.Spend).ThenBy(v => v.VendorCode, StringComparer.Ordinal).ToList();
        var vendor = Pick(vendors, choices, "vendor", v => v.VendorCode);
        var contracts = await reviews.ContractsAsync(Records(userKey, s), ct);
        var data = ToolCalculators.VendorSheet(from, to, r.CurrencyCode, vendor, r.Metrics.VendorSla, Chooser("vendor", "Vendor", vendors, vendor, v => v.VendorCode, v => v.VendorName), contracts.Contracts, s.AsOf);
        return new ToolRun(data, r.Quality, vendor is not null);
    }

    /// <summary>Projects come only through the person's project grants, as on the development pages.</summary>
    private async Task<(DevelopmentResult Result, ProjectResult? Project, ToolChooserData Chooser)> ProjectAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var r = await development.DevelopmentAsync(userKey, s.AsOf, s.Filter, ct);
        var project = Pick(r.Projects, choices, "project", p => p.Project.ProjectId.ToString());
        return (r, project, Chooser("project", "Project", r.Projects, project, p => p.Project.ProjectId.ToString(), p => p.Project.ProjectName));
    }

    private async Task<ToolRun> HeadroomAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (r, project, chooser) = await ProjectAsync(userKey, s, choices, ct);
        decimal? contingency = null;
        var approved = 0m;
        if (project is not null)
        {
            var scope = Records(userKey, s);
            contingency = (await reviews.CapitalAsync(scope, ct)).Projects.FirstOrDefault(p => p.ProjectId == project.Project.ProjectId)?.ContingencyBudget;
            approved = (await reviews.RecordsAsync(scope, "capital", ct)).Where(x => x.KindCode == "CHANGE_ORDER" && x.StatusCode == ReviewStatus.Approved && x.ProjectId == project.Project.ProjectId).Sum(x => x.Amount ?? 0m);
        }
        return new ToolRun(ToolCalculators.BudgetHeadroom(project, chooser, inputs, contingency, approved), r.Quality, project is not null);
    }

    private async Task<ToolRun> GateCheckAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (r, project, chooser) = await ProjectAsync(user.Id, s, choices, ct);
        IReadOnlyList<StageGateData> list = project is null ? [] : (await gates.GatesAsync(user, project.Project.ProjectId, ct)).Gates;
        return new ToolRun(ToolCalculators.GateReadiness(project?.Project.ProjectName, list, chooser), r.Quality, project is not null);
    }

    private async Task<ToolRun> VisitAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var scoped = await occupancy.OccupancyAsync(user.Id, s.AsOf, s.Filter, ct);
        RequireProperty(s, scoped.Properties.Count);
        var properties = scoped.Properties.OrderBy(p => p.PropertyName, StringComparer.Ordinal).ToList();
        var property = Pick(properties, choices, "property", p => p.PropertyId.ToString());
        var chooser = Chooser("property", "Property", properties, property, p => p.PropertyId.ToString(), p => p.PropertyName);
        if (property is null) return new ToolRun(ToolCalculators.VisitSheet(s.AsOf, null, [], [], chooser), new AnalyticsQuality(scoped.Status, scoped.Freshness, scoped.Warnings), false);

        var filter = new OccupancyFilter(null, null, null, property.PropertyId);
        var o = await occupancy.OccupancyAsync(user.Id, s.AsOf, filter, ct);
        var year = await leasing.ResolveYearAsync(s.AcademicYearId, s.TermType, s.AsOf, ct);
        var l = year is null ? null : await leasing.SummaryAsync(user.Id, s.AsOf, year, s.TermType, filter, ct);
        var (from, to) = facilities.ResolvePeriod(s.AsOf, null, null);
        var f = await facilities.FacilitiesAsync(user.Id, s.AsOf, from, to, filter, ct);
        var exceptions = await queues.ListExceptionsAsync(user, new ExceptionFilter(null, property.PropertyId, null, null), null, ActionService.MaxPageSize, ct);
        var actions = await queues.ListActionsAsync(user, new ActionFilter(property.PropertyId, null, null, false), null, ActionService.MaxPageSize, ct);

        var figures = new ToolCalculators.VisitFigures(property.PropertyName, property.Metrics, l?.Metrics, year?.AcademicYearCode,
            (int)(f.Metrics.OpenWorkOrders.Value ?? 0m), f.OverdueOpen, f.Exposure);
        var open = exceptions.Items.Where(e => e.StatusCode is Lifecycle.Open or Lifecycle.InProgress).Select(e => $"{e.Title} ({e.SeverityCode.ToLowerInvariant()})").ToList();
        var todo = actions.Items.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled))
            .Select(a => a.DueDate is { } due ? $"{a.Title} (due {due:yyyy-MM-dd})" : a.Title).ToList();

        var parts = new List<AnalyticsQuality> { new(o.Status, o.Freshness, o.Warnings), f.Quality };
        if (l is not null) parts.Add(l.Quality);
        return new ToolRun(ToolCalculators.VisitSheet(s.AsOf, figures, open, todo, chooser), DashboardService.Merge(parts), true);
    }

    private async Task<ToolRun> ChannelShiftAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (start, end) = marketing.ResolvePeriod(s.AsOf, null, null);
        var r = await marketing.ChannelsAsync(userKey, s.AsOf, start, end, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        // Dearest first, so the starting move is out of the dearest channel and into the cheapest.
        var priced = r.Channels.Where(ToolCalculators.Priced).OrderByDescending(c => c.Metrics.CostPerExecutedLease.Value).ThenBy(c => c.LeadSourceCode, StringComparer.Ordinal).ToList();
        var source = Pick(priced, choices, "from", c => c.LeadSourceCode);
        var target = choices.ContainsKey("to") ? Pick(priced, choices, "to", c => c.LeadSourceCode) : priced.LastOrDefault(c => c.LeadSourceCode != source?.LeadSourceCode);
        var choosers = new[]
        {
            Chooser("from", "Move from", priced, source, c => c.LeadSourceCode, c => c.LeadSourceName),
            Chooser("to", "Move to", priced, target, c => c.LeadSourceCode, c => c.LeadSourceName),
        };
        return new ToolRun(ToolCalculators.ChannelShift(r.CurrencyCode, source, target, choosers, inputs), r.Quality, target is not null);
    }

    private sealed record Option(string Value, string Label);

    /// <summary>Each register is read only when the person holds what its own page asks for, and gives only what their grants reach.</summary>
    private async Task<ToolRun> DeadlinesAsync(long userKey, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var windows = ToolParameters.DeadlineWindows.Select(d => new Option(d.ToString(CultureInfo.InvariantCulture), $"{d} days")).ToList();
        var chosen = choices.ContainsKey("window") ? Pick(windows, choices, "window", w => w.Value)! : windows.First(w => w.Value == ToolParameters.DefaultDeadlineDays.ToString(CultureInfo.InvariantCulture));

        var sources = new List<string>();
        var items = new List<Deadline>();
        var parts = new List<AnalyticsQuality>();
        var records = 0;
        var everywhere = new OccupancyFilter(null, null, null, null);
        if (ToolCatalog.PartnershipSource.All(permissions.Contains))
        {
            var (from, to) = partnerships.ResolvePeriod(s.AsOf, null, null);
            var r = await partnerships.PartnershipsAsync(userKey, s.AsOf, from, to, everywhere, ct);
            sources.Add("partnership obligations");
            parts.Add(r.Quality);
            records += r.Agreements.Count;
            items.AddRange(r.Agreements.SelectMany(a => a.Obligations.Where(o => !o.IsComplete)
                .Select(o => new Deadline(o.DueDate, "Partnership", a.Agreement.AgreementCode, o.Name, o.IsOverdue, o.EvidenceStatusCode))));
        }
        if (ToolCatalog.LegalSource.All(permissions.Contains))
        {
            var r = await legal.LegalAsync(userKey, s.AsOf, ct);
            sources.Add("legal obligations");
            parts.Add(r.Quality);
            records += r.Vehicles.Count;
            items.AddRange(r.Vehicles.SelectMany(v => v.Obligations.Where(o => !o.IsComplete)
                .Select(o => new Deadline(o.DueDate, "Legal", v.Vehicle.VehicleCode, o.Name, o.IsOverdue, o.EvidenceStatusCode))));
        }
        if (ToolCatalog.ProjectSource.All(permissions.Contains))
        {
            var r = await development.DevelopmentAsync(userKey, s.AsOf, everywhere, ct);
            sources.Add("project milestones");
            parts.Add(r.Quality);
            records += r.Projects.Count;
            items.AddRange(r.Projects.SelectMany(p => p.Milestones.Where(m => m.IsOpen)
                .Select(m => new Deadline(m.Forecast, "Project", p.Project.ProjectCode, m.Name, m.IsOverdue, null))));
        }

        // The review records are narrowed by property access only, as their own pages are.
        var everyRecord = new ReviewScope(userKey, clock.UtcNow, s.AsOf, null);
        if (ToolCatalog.ContractSource.All(permissions.Contains))
        {
            var r = await reviews.ContractsAsync(everyRecord, ct);
            sources.Add("vendor contracts and certificates");
            records += r.Contracts.Count;
            var live = r.Contracts.Where(c => c.EndDate >= s.AsOf).ToList();
            items.AddRange(live.Select(c => new Deadline(c.EndDate, "Contract", c.PropertyCode, $"{c.VendorName} contract ends", false, null)));
            items.AddRange(live.Select(c => new Deadline(c.InsuranceExpiryDate, "Certificate", c.PropertyCode, $"{c.VendorName} insurance certificate", c.InsuranceExpiryDate < s.AsOf, null)));
        }
        if (ToolCatalog.RiskSource.All(permissions.Contains))
        {
            var r = await reviews.RiskAsync(everyRecord, ct);
            sources.Add("insurance policies and inspections");
            records += r.Policies.Count + r.Inspections.Count;
            items.AddRange(r.Policies.Select(x => new Deadline(x.ExpiryDate, "Insurance", x.PropertyCode, $"{x.CoverCode.ToLowerInvariant().Replace('_', ' ')} policy expires", x.ExpiryDate < s.AsOf, null)));
            items.AddRange(r.Inspections.Where(x => x.CompletedDate is null)
                .Select(x => new Deadline(x.DueDate, "Inspection", x.PropertyCode, $"{x.InspectionTypeCode.ToLowerInvariant().Replace('_', ' ')} inspection", x.DueDate < s.AsOf, null)));
        }

        var chooser = Chooser("window", "Look ahead", windows, chosen, w => w.Value, w => w.Label);
        var data = ToolCalculators.Deadlines(s.AsOf, int.Parse(chosen.Value, CultureInfo.InvariantCulture), sources, items, chooser);
        var quality = parts.Count > 0 ? DashboardService.Merge(parts) : RecordQuality();
        return new ToolRun(data, quality, records > 0);
    }

    /// <summary>Vehicles come only through the person's ownership-vehicle grants; the page's property does not apply.</summary>
    private async Task<ToolRun> CapitalAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var r = await investors.InvestorAsync(userKey, s.AsOf, ct);
        var vehicles = r.Vehicles.OrderByDescending(v => v.Vehicle.HasPosition).ThenBy(v => v.Vehicle.VehicleCode, StringComparer.Ordinal).ToList();
        var vehicle = Pick(vehicles, choices, "vehicle", v => v.Vehicle.VehicleId.ToString());
        var chooser = Chooser("vehicle", "Vehicle", vehicles, vehicle, v => v.Vehicle.VehicleId.ToString(), v => v.Vehicle.VehicleName);
        return new ToolRun(ToolCalculators.CapitalPosition(vehicle?.Vehicle, chooser, inputs), r.Quality, vehicle is { Vehicle.HasPosition: true });
    }

    private async Task<ToolRun> DatasetReachAsync(IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        // Anything not current first, which is what the person is likely asking about.
        var list = (await datasets.DatasetsAsync(null, ct)).OrderBy(d => d.StatusCode == DataOps.Current).ThenBy(d => d.DatasetCode, StringComparer.Ordinal).ToList();
        var dataset = Pick(list, choices, "dataset", d => d.DatasetCode);
        var chooser = Chooser("dataset", "Dataset", list, dataset, d => d.DatasetCode, d => $"{d.DatasetCode} ({d.StatusCode.ToLowerInvariant()})");
        var quality = new AnalyticsQuality(MetricStatus.Current,
            new DataFreshness(dataset?.StatusCode ?? DataOps.Current, dataset?.LastRefreshAtUtc ?? clock.UtcNow), []);
        return new ToolRun(ToolCalculators.DatasetReach(dataset, chooser), quality, dataset is not null);
    }

    /// <summary>Year to the last complete month, the period the finance dashboard opens on.</summary>
    private async Task<ToolRun> FinanceAsync(long userKey, ToolScope s, Func<FinanceResult, ToolResultData> work, CancellationToken ct)
    {
        var r = await finance.FinanceAsync(userKey, s.AsOf, finance.ResolvePeriod(s.AsOf, null, null), s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        return new ToolRun(work(r), r.Quality, r.Actual.HasRows);
    }

    private async Task<ToolRun> CollectAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var r = await finance.ReceivablesAsync(userKey, s.AsOf, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        return new ToolRun(ToolCalculators.Collections(r.CurrencyCode, r.Balance, r.Delinquent, r.Buckets, inputs), r.Quality, r.Balance.HasValue);
    }

    /// <summary>The twelve months to the last complete month, for the measures that look back a year.</summary>
    private async Task<ToolRun> AssetAsync(long userKey, ToolScope s, Func<AssetInvestmentAnswer, ToolResultData> work, CancellationToken ct)
    {
        var from = FinanceCalculator.LastCompleteMonth(s.AsOf).AddMonths(-(AssetInvestmentParameters.TrailingMonths - 1));
        var a = await assets.InvestmentAsync(userKey, s.AsOf, finance.ResolvePeriod(s.AsOf, from, null), s.Filter, ct);
        RequireProperty(s, a.Finance.PropertiesInScope);
        var warnings = a.Finance.Warnings.ToList();
        warnings.Add("Debt service and value estimates are synthetic demonstration data, not a real loan or appraisal.");
        return new ToolRun(work(a), new AnalyticsQuality(a.Finance.Status, a.Finance.Freshness, warnings), a.HasData);
    }

    private async Task<ToolRun> PaceTargetAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var baseline = await forecasts.PaceAsync(userKey, s.AsOf, s.TermType, s.Filter, ct);
        RequireProperty(s, baseline.Properties.Count);
        var history = await paceHistory.PaceHistoryAsync(userKey, clock.UtcNow, s.AsOf, s.TermType, s.Filter, ct);
        var series = history.Rows.GroupBy(r => (r.YearCode, r.TermStart))
            .Select(g => new PaceSeries(g.Key.YearCode, g.Key.TermStart, g.Select(r => new ForecastPacePoint(r.DaysBefore, r.Net, r.Target)).ToList()))
            .OrderBy(x => x.TermStart).ToList();
        var forecast = baseline.Forecast;
        var current = forecast is null ? null : series.FirstOrDefault(x => x.TermStart == forecast.TermStart);
        var prior = forecast is null ? null : series.LastOrDefault(x => x.TermStart < forecast.TermStart);

        var warnings = baseline.Warnings.ToList();
        if (s.AcademicYearId is { } id)
        {
            var selected = await leasing.ResolveYearAsync(id, s.TermType, s.AsOf, ct) ?? throw ApiException.NotFound();
            if (forecast is not null && selected.AcademicYearCode != forecast.YearCode)
                warnings.Add($"This tool counts down to the next term to start ({forecast.YearCode}), not the {selected.AcademicYearCode} year selected on the page.");
        }
        return new ToolRun(ToolCalculators.PaceTarget(s.AsOf, forecast, current, prior, inputs), baseline.Quality with { Warnings = warnings }, forecast is not null);
    }

    private async Task<ToolRun> NetRentAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var (from, to) = renewals.ResolvePeriod(s.AsOf, null, null);
        var r = await renewals.RentAsync(userKey, s.AsOf, from, to, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        var data = ToolCalculators.NetRent(r.Metrics.AverageRent, r.Metrics.EffectiveRent, r.Metrics.ConcessionRate, r.CurrencyCode, inputs);
        return new ToolRun(data, new AnalyticsQuality(r.Status, r.Freshness, r.Warnings), r.Metrics.AverageRent.HasValue);
    }

    private async Task<ToolRun> FunnelBackAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var from = s.AsOf.AddDays(-LeasingParameters.DefaultCohortDays);
        var r = await leasing.FunnelAsync(userKey, s.AsOf, from, s.AsOf, s.Filter, ct);
        RequireProperty(s, r.Properties.Count);
        var data = ToolCalculators.FunnelBack(r.Metrics.LeadToApplication, r.Metrics.ApplicationToLease, from, s.AsOf, inputs);
        return new ToolRun(data, r.Quality, r.Metrics.UniqueProspects.HasValue);
    }

    private async Task<ToolRun> WhatIfAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var input = new ScenarioInput(inputs.GetValueOrDefault("paceShiftPoints"), inputs.GetValueOrDefault("rentChangePercent"), (int)inputs.GetValueOrDefault("offlineBeds"));
        var r = await scenarios.EvaluateAsync(userKey, s.AsOf, s.TermType, s.Filter, input, ct);
        return new ToolRun(ToolCalculators.WhatIf(r, inputs), r.Quality, true);
    }

    /// <summary>One read per property and service, so each column's status and warnings are its own.</summary>
    private async Task<ToolRun> CompareAsync(long userKey, ToolScope s, IReadOnlyList<Guid> propertyIds, CancellationToken ct)
    {
        var year = await leasing.ResolveYearAsync(s.AcademicYearId, s.TermType, s.AsOf, ct);
        if (s.AcademicYearId is not null && year is null) throw ApiException.NotFound();
        var (from, to) = renewals.ResolvePeriod(s.AsOf, null, null);

        var columns = new List<ToolCalculators.CompareColumn>();
        var parts = new List<AnalyticsQuality>();
        string? currency = null;
        foreach (var id in propertyIds)
        {
            var filter = new OccupancyFilter(null, null, null, id);
            var o = await occupancy.OccupancyAsync(userKey, s.AsOf, filter, ct);
            var property = o.Properties.FirstOrDefault(p => p.PropertyId == id) ?? throw ApiException.NotFound();
            var l = year is null ? null : await leasing.SummaryAsync(userKey, s.AsOf, year, s.TermType, filter, ct);
            var rent = await renewals.RentAsync(userKey, s.AsOf, from, to, filter, ct);

            // Amounts in different currencies are never set side by side as if they were the same money.
            var row = rent.Properties.FirstOrDefault(p => p.Property.PropertyId == id && p.HasData);
            if (row is not null) currency ??= rent.CurrencyCode;
            var sameCurrency = row is not null && rent.CurrencyCode == currency;
            columns.Add(new ToolCalculators.CompareColumn(property.PropertyName, property.Metrics, l?.Metrics, sameCurrency ? row : null));

            var warnings = new List<string>(o.Warnings);
            warnings.AddRange(l?.Quality.Warnings ?? []);
            warnings.AddRange(rent.Warnings);
            if (row is not null && !sameCurrency) warnings.Add($"Rent is in {rent.CurrencyCode}, so it is not shown beside {currency}.");
            parts.Add(new AnalyticsQuality(o.Status, o.Freshness, warnings.Select(w => $"{property.PropertyName}: {w}").ToList()));
            if (l is not null) parts.Add(l.Quality with { Warnings = [] });
            parts.Add(new AnalyticsQuality(rent.Status, rent.Freshness, []));
        }
        return new ToolRun(ToolCalculators.Compare(s.AsOf, year?.AcademicYearCode, currency ?? "USD", columns), DashboardService.Merge(parts), true);
    }

    private ReviewScope Records(long userKey, ToolScope s) => new(userKey, clock.UtcNow, s.AsOf, s.Filter.PropertyId);

    /// <summary>Records the app manages carry no dataset status of their own.</summary>
    private AnalyticsQuality RecordQuality() => new(MetricStatus.Current, new DataFreshness(DataOps.Current, clock.UtcNow), []);

    private ToolRun Recorded(ToolResultData data, bool hasValue) => new(data, RecordQuality(), hasValue);

    private async Task<ToolRun> CloseCheckAsync(long userKey, IReadOnlySet<string> permissions, ToolScope s, CancellationToken ct)
    {
        var r = await finance.FinanceAsync(userKey, s.AsOf, finance.ResolvePeriod(s.AsOf, null, null), s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        // The checklist belongs to the close review, so it is read only with that page's permission.
        var tasks = permissions.Contains(PermissionCodes.PlanWork) ? (await reviews.CloseAsync(Records(userKey, s), ct)).Tasks : null;
        return new ToolRun(ToolCalculators.CloseCheck(r.Period, r.CurrencyCode, r.Months, r.Accounts, tasks, s.AsOf), r.Quality, r.Actual.HasRows);
    }

    private async Task<ToolRun> CovenantAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var loans = (await reviews.CapitalAsync(Records(userKey, s), ct)).Loans;
        var strictest = loans.Count == 0 ? (decimal?)null : loans.Max(l => l.MinimumDscr);
        return await AssetAsync(userKey, s, a => ToolCalculators.CovenantHeadroom(a.CurrencyCode, a.Result.Properties, inputs, strictest), ct);
    }

    /// <summary>The property the person chose, else the page's, else their first. One outside their access is a 404.</summary>
    private async Task<(ReviewPropertyRow? Property, ToolChooserData Chooser)> PropertyAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var list = await reviews.PropertiesAsync(new ReviewScope(userKey, clock.UtcNow, s.AsOf, null), ct);
        ReviewPropertyRow? property;
        if (choices.ContainsKey("property")) property = Pick(list, choices, "property", p => p.PropertyId.ToString());
        else if (s.Filter.PropertyId is { } id) property = list.FirstOrDefault(p => p.PropertyId == id) ?? throw ApiException.NotFound();
        else property = list.FirstOrDefault();
        return (property, Chooser("property", "Property", list, property, p => p.PropertyId.ToString(), p => p.PropertyName));
    }

    private async Task<ToolRun> RateCheckAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var sheet = property is null ? null : await pricing.SheetAsync(user, property.PropertyId, ct);
        IReadOnlyList<FloorPlanPricing> plans = sheet?.FloorPlans ?? [];
        var plan = Pick(plans, choices, "plan", p => p.FloorPlanCode);
        var data = ToolCalculators.RateCheck(plan, sheet?.CurrencyCode ?? ExpansionToolParameters.Currency, inputs,
            [chooser, Chooser("plan", "Floor plan", plans, plan, p => p.FloorPlanCode, p => p.FloorPlanName)]);
        return Recorded(data, plan is not null);
    }

    private async Task<ToolRun> PaymentPlanAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var sheet = property is null ? null : await collections.GetAsync(user, property.PropertyId, ct);
        IReadOnlyList<CollectionAccountData> accounts = sheet?.Worklist ?? [];
        var account = Pick(accounts, choices, "account", a => a.AccountId.ToString());
        var data = ToolCalculators.PaymentPlan(account, sheet?.AsOfDate ?? s.AsOf, sheet?.CurrencyCode ?? ExpansionToolParameters.Currency, inputs,
            [chooser, Chooser("account", "Account", accounts, account, a => a.AccountId.ToString(), a => $"{a.AccountCode}, unit {a.UnitCode}")]);
        return Recorded(data, account is not null);
    }

    private async Task<ToolRun> MoveInAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var board = property is null ? null : await turnBoard.BoardAsync(user, property.PropertyId, ct);
        return Recorded(ToolCalculators.MoveInPlan(board, inputs, [chooser]), board is { Total: > 0 });
    }

    private async Task<ToolRun> RepairReplaceAsync(UserRecord user, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var sheet = property is null ? null : await turnBoard.MaintenanceAsync(user, property.PropertyId, ct);
        // Dearest to keep first.
        var list = (sheet?.Equipment ?? []).OrderByDescending(e => e.RepairCost).ThenBy(e => e.EquipmentCode, StringComparer.Ordinal).ToList();
        var item = Pick(list, choices, "equipment", e => e.EquipmentId.ToString());
        var data = ToolCalculators.RepairOrReplace(item, sheet?.CurrencyCode ?? ExpansionToolParameters.Currency, inputs,
            [chooser, Chooser("equipment", "Equipment", list, item, e => e.EquipmentId.ToString(), e => $"{e.EquipmentCode}, {e.SystemCode.ToLowerInvariant()}")]);
        return Recorded(data, item is not null);
    }

    private async Task<ToolRun> RenewalPriceAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var scope = Records(userKey, s);
        var names = (await reviews.PropertiesAsync(scope, ct)).ToDictionary(p => p.PropertyCode, p => p.PropertyName);
        RequireProperty(s, names.Count);
        var list = (await reviews.ContractsAsync(scope, ct)).Contracts.Where(c => c.EndDate >= s.AsOf).OrderBy(c => c.EndDate).ThenBy(c => c.ContractCode, StringComparer.Ordinal).ToList();
        var contract = Pick(list, choices, "contract", c => c.ContractCode);
        var data = ToolCalculators.RenewalPrice(contract, contract is null ? null : names.GetValueOrDefault(contract.PropertyCode), s.AsOf, inputs,
            [Chooser("contract", "Contract", list, contract, c => c.ContractCode, c => $"{c.VendorName}, {c.PropertyCode}")]);
        return Recorded(data, contract is not null);
    }

    private async Task<ToolRun> UtilitySavingAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var scope = Records(userKey, s);
        RequireProperty(s, (await reviews.PropertiesAsync(scope, ct)).Count);
        var readings = (await reviews.UtilitiesAsync(scope, ct)).Readings;
        string Meter(UtilityRow r) => $"{r.BuildingCode}|{r.UtilityCode}";
        // Dearest meter first.
        var meters = readings.GroupBy(Meter).OrderByDescending(g => g.Where(r => r.MonthStartDate > s.AsOf.AddMonths(-12)).Sum(r => r.Cost))
            .Select(g => new Option(g.Key, $"{g.First().BuildingCode}, {g.First().UtilityCode.ToLowerInvariant()}")).ToList();
        var meter = Pick(meters, choices, "meter", m => m.Value);
        var data = ToolCalculators.UtilitySaving(meter is null ? [] : readings.Where(r => Meter(r) == meter.Value).ToList(), s.AsOf, inputs,
            [Chooser("meter", "Meter", meters, meter, m => m.Value, m => m.Label)]);
        return Recorded(data, meter is not null);
    }

    private async Task<ToolRun> DemandCheckAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var scope = Records(userKey, s);
        RequireProperty(s, (await reviews.PropertiesAsync(scope, ct)).Count);
        var facts = await reviews.MarketAsync(scope, ct);
        var campuses = facts.Enrolment.Select(e => e.CampusName).Distinct().Order(StringComparer.Ordinal).Select(c => new Option(c, c)).ToList();
        var campus = Pick(campuses, choices, "campus", c => c.Value);
        var latest = facts.Enrolment.Where(e => e.CampusName == campus?.Value && e.FallYear <= s.AsOf.Year).OrderByDescending(e => e.FallYear).FirstOrDefault();
        var pipeline = facts.Supply.Where(x => x.CampusName == campus?.Value && latest is not null && x.DeliveryYear > latest.FallYear).Sum(x => x.Beds);
        var data = ToolCalculators.DemandCheck(latest, pipeline, inputs, [Chooser("campus", "Campus", campuses, campus, c => c.Value, c => c.Label)]);
        return Recorded(data, latest is not null);
    }

    private async Task<ToolRun> RefinanceAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var scope = Records(userKey, s);
        var names = (await reviews.PropertiesAsync(scope, ct)).ToDictionary(p => p.PropertyCode, p => p.PropertyName);
        RequireProperty(s, names.Count);
        var facts = await reviews.CapitalAsync(scope, ct);
        // Soonest to mature first: those are the ones being refinanced.
        var loans = facts.Loans.OrderBy(l => l.MaturityDate).ThenBy(l => l.LoanCode, StringComparer.Ordinal).ToList();
        var loan = Pick(loans, choices, "loan", l => l.LoanCode);
        var test = facts.Tests.Where(t => t.LoanCode == loan?.LoanCode && t.TestDate <= s.AsOf).OrderByDescending(t => t.TestDate).FirstOrDefault();
        var data = ToolCalculators.Refinance(loan, test, loan is null ? null : names.GetValueOrDefault(loan.PropertyCode), inputs,
            [Chooser("loan", "Loan", loans, loan, l => l.LoanCode, l => $"{names.GetValueOrDefault(l.PropertyCode, l.PropertyCode)}, {l.LenderName}")]);
        return Recorded(data, test is not null);
    }

    private async Task<ToolRun> OvertimeHireAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var scope = Records(userKey, s);
        var names = (await reviews.PropertiesAsync(scope, ct)).ToDictionary(p => p.PropertyCode, p => p.PropertyName);
        RequireProperty(s, names.Count);
        var facts = await reviews.PeopleAsync(scope, ct);
        string Post(string property, string role) => $"{property}|{role}";
        // Most recent overtime first.
        var posts = facts.Weeks.Where(w => w.WeekStartDate <= s.AsOf).GroupBy(w => Post(w.PropertyCode, w.RoleCode))
            .OrderByDescending(g => g.OrderByDescending(w => w.WeekStartDate).Take(WorkforceRiskParameters.OvertimeWeeks).Sum(w => w.OvertimeHours))
            .Select(g => new Option(g.Key, $"{names.GetValueOrDefault(g.First().PropertyCode, g.First().PropertyCode)}, {g.First().RoleCode.ToLowerInvariant().Replace('_', ' ')}")).ToList();
        var post = Pick(posts, choices, "position", p => p.Value);
        var data = ToolCalculators.OvertimeOrHire(facts.Weeks.Where(w => w.WeekStartDate <= s.AsOf && Post(w.PropertyCode, w.RoleCode) == post?.Value).ToList(),
            facts.Positions.FirstOrDefault(p => Post(p.PropertyCode, p.RoleCode) == post?.Value), inputs,
            [Chooser("position", "Role", posts, post, p => p.Value, p => p.Label)]);
        return Recorded(data, post is not null);
    }
}
