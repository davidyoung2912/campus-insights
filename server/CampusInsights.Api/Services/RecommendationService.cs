using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services.Ai;

namespace CampusInsights.Api.Services;

public interface IRecommendationService
{
    /// <summary>The recommendation for a measure, or null when no playbook family answers it. Needs the measure's own permission (checked here, as well as on the route).</summary>
    Task<RecommendationData?> ForMetricAsync(long userKey, IReadOnlySet<string> permissions, string metricCode, Guid? propertyId, DateOnly asOf, CancellationToken ct);
}

/// <summary>
/// Phase 27 C5. Builds the evidence for a condition from the same scoped services the dashboards use, lets <see cref="RecommendationRules"/> pick the playbooks, then lets Winston reorder and reword the chosen steps (<see cref="RecommendationWording"/>). Reads only; nothing is stored,
/// and the person who drafts an action from a step saves it through the normal action endpoint.
/// </summary>
public sealed class RecommendationService(ILeasingService leasing, IPlaybookStore playbooks, IRecommendationWording wording, ITurnStore turns, IFacilitiesStore facilities, IFinanceService finance, IMarketingService marketing, IExpenseService expenses, ICrewPerformanceStore crew, IClock clock) : IRecommendationService
{
    public async Task<RecommendationData?> ForMetricAsync(long userKey, IReadOnlySet<string> permissions, string metricCode, Guid? propertyId, DateOnly asOf, CancellationToken ct)
    {
        var kind = ConditionKinds.ForMetric(metricCode);
        if (kind is null) return null;
        if (!permissions.Contains(ConditionKinds.PermissionFor(kind))) throw ApiException.Forbidden();
        var facts = kind switch
        {
            ConditionKinds.PaceGap => await PaceGapFactsAsync(userKey, asOf, propertyId, ct),
            ConditionKinds.TurnReadiness => await TurnFactsAsync(userKey, kind, asOf, propertyId, ct),
            ConditionKinds.BacklogAge => await BacklogFactsAsync(userKey, kind, asOf, propertyId, ct),
            ConditionKinds.CrewRework => await CrewReworkFactsAsync(userKey, kind, asOf, propertyId, ct),
            ConditionKinds.NoiBehind => await NoiFactsAsync(userKey, kind, asOf, propertyId, ct),
            ConditionKinds.MarketingChannel => await MarketingFactsAsync(userKey, kind, asOf, propertyId, ct),
            ConditionKinds.VendorValue => await VendorFactsAsync(userKey, kind, asOf, propertyId, ct),
            _ => await StageFactsAsync(userKey, kind, metricCode, asOf, propertyId, ct),
        };
        var rec = RecommendationRules.Build(facts, await playbooks.ActiveAsync(kind, ct));
        // Winston may reorder and reword the steps code chose. A proposal that adds, drops or merges a step, adds a figure, claims a cause or promises an outcome is refused whole.
        if (rec.Steps.Count > 0 && await wording.ProposeAsync(userKey, rec, ct) is { } proposal && RecommendationWording.Problems(rec.Steps, proposal).Count == 0)
            rec = RecommendationWording.Apply(rec, proposal);
        return RecommendationMapper.Map(metricCode, rec);
    }

    /// <summary>
    /// Phase 27 C8a: where a funnel stage converts below the scope's own rate. The scope is everything the person can see; with a property the lines are about that property alone, still
    /// against the scope's rate. Ratio of sums, matured cohorts only, a small sample left out and said so. Nothing here says why a property converts less.
    /// </summary>
    private async Task<ConditionFacts> StageFactsAsync(long userKey, string kind, string metricCode, DateOnly asOf, Guid? propertyId, CancellationToken ct)
    {
        var stage = ConversionStages.ForMetric(metricCode)!;
        var words = ConversionStages.Words(stage);
        var since = asOf.AddDays(-LeasingParameters.DefaultCohortDays);
        var f = await leasing.FunnelAsync(userKey, asOf, since, asOf, new OccupancyFilter(), ct);
        if (propertyId is not null && f.Properties.All(p => p.Row.PropertyId != propertyId)) throw ApiException.NotFound();
        var r = StageConversionCalculator.Calculate(f.Properties.Select(p => p.Row), stage);
        var none = new HashSet<string>(StringComparer.Ordinal);
        if (r.ScopeRate is not { } scope)
            return new ConditionFacts(kind, $"Conversion from {words} cannot be compared across properties: no property has enough cases past the stage's window.", "COMPARISON_GAP", null, "POINTS", f.AsOf, [], none,
                ["Nothing is recommended because there is no comparison to act on. That is unknown, not zero."]);

        var window = stage == ConversionStages.LeadToApplication ? LeasingParameters.LeadToApplicationWindowDays : LeasingParameters.ApplicationToLeaseWindowDays;
        var evidence = new List<EvidenceLine>
        {
            new(EvidenceLabels.Known, $"Conversion from {words} is {AiFormat.Percent(scope)} across {r.Counted} properties ({r.Converted} of {r.Eligible} cases past the {window}-day window, last {LeasingParameters.DefaultCohortDays} days).",
                ConversionStages.MetricCode(stage), "/performance"),
        };
        var top = r.Contributors.Where(c => propertyId is null || c.PropertyId == propertyId).Take(StageConversionDefaults.MaxContributors).ToList();
        foreach (var c in top)
            evidence.Add(new(EvidenceLabels.Known, $"{c.PropertyName} converts {AiFormat.Percent(c.Rate)} ({c.Converted} of {c.Eligible}), {AiFormat.Points(c.Rate - scope)} against the scope, about {Math.Round(c.ShortfallCases, 0)} fewer than the scope's rate would give.",
                ConversionStages.MetricCode(stage), DashboardBuilder.PropertyRoutePrefix + c.PropertyId.ToString("D")));
        var triggers = new HashSet<string>(StringComparer.Ordinal);
        if (r.Excluded.Count > 0)
        {
            triggers.Add(PlaybookTriggers.HasExcluded);
            evidence.Add(new(EvidenceLabels.Known, $"{r.Excluded.Count} properties have fewer than {StageConversionDefaults.MinimumEligible} cases past the window and are left out. That is unknown, not zero.", null, null));
        }
        var worst = top.Count > 0 ? top[0] : null;
        var observation = worst is null
            ? $"No counted property converts below the scope's {AiFormat.Percent(scope)} from {words}."
            : $"{worst.PropertyName} converts {AiFormat.Points(worst.Rate - scope)} against the scope from {words}.";
        return new ConditionFacts(kind, observation, "COMPARISON_GAP", worst is null ? null : (worst.Rate - scope) * 100m, "POINTS", f.AsOf, evidence, triggers,
            ["The comparison is with the other properties in the same scope, not with an approved range, and cases still inside the stage's window are left out."]);
    }

    /// <summary>
    /// Phase 27 C8b: where a property has more late or at-risk turns than the scope's own share. The scope is every active property the person can see; with a property the lines are about that
    /// property alone, still against the scope's share. Ratio of sums, a property with few turns left out and said so. Counts and stages only: no unit and no person is named, and nothing says why a turn is late.
    /// </summary>
    private async Task<ConditionFacts> TurnFactsAsync(long userKey, string kind, DateOnly asOf, Guid? propertyId, CancellationToken ct)
    {
        var rows = await turns.TurnCasesAsync(userKey, clock.UtcNow, ct);
        var r = TurnReadinessCalculator.Calculate(rows.Select(x => new TurnCase(x.PropertyId, x.PropertyCode, x.PropertyName, x.StageCode, TurnRisk.Risk(x.StageCode, x.MoveInDate, asOf), x.FailedInspections, x.HasVendor)));
        var none = new HashSet<string>(StringComparer.Ordinal);
        if (r.ScopeShare is not { } scope)
            return new ConditionFacts(kind, "Turn readiness cannot be compared across properties: no property has enough turns on its board.", "COMPARISON_GAP", null, "POINTS", asOf, [], none,
                ["Nothing is recommended because there is no comparison to act on. That is unknown, not zero."]);

        var evidence = new List<EvidenceLine>
        {
            new(EvidenceLabels.Known, $"{AiFormat.Percent(scope)} of turns are late or at risk across {r.Counted} properties ({r.NotOnTrack} of {r.Turns}).", MetricRegistry.TurnReadinessRate, "/turns"),
        };
        var top = r.Contributors.Where(c => propertyId is null || c.PropertyId == propertyId).Take(TurnReadinessDefaults.MaxContributors).ToList();
        foreach (var c in top)
        {
            evidence.Add(new(EvidenceLabels.Known, $"{c.PropertyName} has {c.NotOnTrack} of {c.Turns} turns late or at risk ({c.Late} late), {AiFormat.Points(c.Share - scope)} against the scope, about {Math.Round(c.ExcessTurns, 0)} more than the scope's share would give.",
                MetricRegistry.TurnReadinessRate, "/turns"));
            if (c.WorstStage is { } stage)
                evidence.Add(new(EvidenceLabels.Known, $"{c.WorstStageCount} of them are waiting in the {ReviewCatalog.Words(stage).ToLowerInvariant()} stage, the most of any stage. {c.FailedInspectionTurns} have a failed inspection on record and {c.NoVendorTurns} have no vendor assigned.", null, null));
        }
        var triggers = new HashSet<string>(StringComparer.Ordinal);
        if (r.Excluded.Count > 0)
        {
            triggers.Add(PlaybookTriggers.HasExcluded);
            evidence.Add(new(EvidenceLabels.Known, $"{r.Excluded.Count} properties have fewer than {TurnReadinessDefaults.MinimumTurns} turns and are left out of the comparison. That is unknown, not zero.", null, null));
        }
        var worst = top.Count > 0 ? top[0] : null;
        var observation = worst is null
            ? $"No counted property has a larger share of late or at-risk turns than the scope's {AiFormat.Percent(scope)}."
            : $"{worst.PropertyName}'s share of late or at-risk turns is {AiFormat.Points(worst.Share - scope)} against the scope.";
        return new ConditionFacts(kind, observation, "COMPARISON_GAP", worst is null ? null : (worst.Share - scope) * 100m, "POINTS", asOf, evidence, triggers,
            [TurnReadinessDefaults.Basis, "The comparison is with the other properties in the same scope, not with an approved range."]);
    }

    /// <summary>
    /// Phase 27 C8c: where a property has a larger share of open work orders aged over 30 days than the scope's own. The scope is every active property the person can see; with a property the lines
    /// are about that property alone, still against the scope's share. Ratio of sums, a property with few open work orders left out and said so. Counts and priorities only: no work order and no person
    /// is named, and nothing says why a work order is old.
    /// </summary>
    private async Task<ConditionFacts> BacklogFactsAsync(long userKey, string kind, DateOnly asOf, Guid? propertyId, CancellationToken ct)
    {
        var facts = await facilities.FactsAsync(userKey, clock.UtcNow, asOf, asOf, asOf, new OccupancyFilter(), ct);
        var names = facts.Properties.ToDictionary(p => p.PropertyId);
        var r = BacklogAgeCalculator.Calculate(facts.Backlog.Where(b => names.ContainsKey(b.PropertyId))
            .Select(b => new BacklogCase(b.PropertyId, names[b.PropertyId].PropertyCode, names[b.PropertyId].PropertyName, b.PriorityCode, b.OpenCount, b.Age31Plus, b.OnHoldCount)));
        var none = new HashSet<string>(StringComparer.Ordinal);
        if (r.ScopeShare is not { } scope)
            return new ConditionFacts(kind, "The maintenance backlog cannot be compared across properties: no property has enough open work orders.", "COMPARISON_GAP", null, "POINTS", asOf, [], none,
                ["Nothing is recommended because there is no comparison to act on. That is unknown, not zero."]);

        var evidence = new List<EvidenceLine>
        {
            new(EvidenceLabels.Known, $"{AiFormat.Percent(scope)} of open work orders are over 30 days old across {r.Counted} properties ({r.Aged} of {r.Open}).", MetricRegistry.WorkOrderBacklogAge, "/facilities"),
        };
        var top = r.Contributors.Where(c => propertyId is null || c.PropertyId == propertyId).Take(BacklogAgeDefaults.MaxContributors).ToList();
        foreach (var c in top)
        {
            evidence.Add(new(EvidenceLabels.Known, $"{c.PropertyName} has {c.Aged} of {c.Open} open work orders over 30 days old, {AiFormat.Points(c.Share - scope)} against the scope, about {Math.Round(c.ExcessAged, 0)} more than the scope's share would give.",
                MetricRegistry.WorkOrderBacklogAge, "/facilities"));
            if (c.WorstPriority is { } priority)
                evidence.Add(new(EvidenceLabels.Known, $"{c.WorstPriorityCount} of them are {FacilitiesParameters.Label(priority).ToLowerInvariant()} priority, the most of any priority. {c.OnHold} of the property's {c.Open} open work orders are on hold.", null, null));
        }
        var triggers = new HashSet<string>(StringComparer.Ordinal);
        if (r.Excluded.Count > 0)
        {
            triggers.Add(PlaybookTriggers.HasExcluded);
            evidence.Add(new(EvidenceLabels.Known, $"{r.Excluded.Count} properties have fewer than {BacklogAgeDefaults.MinimumOpen} open work orders and are left out of the comparison. That is unknown, not zero.", null, null));
        }
        var worst = top.Count > 0 ? top[0] : null;
        var observation = worst is null
            ? $"No counted property has a larger share of open work orders over 30 days old than the scope's {AiFormat.Percent(scope)}."
            : $"{worst.PropertyName}'s share of open work orders over 30 days old is {AiFormat.Points(worst.Share - scope)} against the scope.";
        return new ConditionFacts(kind, observation, "COMPARISON_GAP", worst is null ? null : (worst.Share - scope) * 100m, "POINTS", asOf, evidence, triggers,
            [BacklogAgeDefaults.Basis, "The comparison is with the other properties in the same scope, not with an approved range."]);
    }

    /// <summary>
    /// CRW6c: where a property sends more reviewed Campus Crew jobs back for rework than the scope's own share. The scope is every active property the person can see; with a property the lines are about
    /// that property alone, still against the scope's share. Ratio of sums, a property with few reviewed jobs left out and said so. Counts only: no company, worker or job is named, and nothing says whose
    /// work or why a job was sent back.
    /// </summary>
    private async Task<ConditionFacts> CrewReworkFactsAsync(long userKey, string kind, DateOnly asOf, Guid? propertyId, CancellationToken ct)
    {
        var until = asOf.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var cases = await crew.ReworkByPropertyAsync(userKey, until, until.AddDays(-CrewPerformanceParameters.WindowDays), ct);
        if (propertyId is not null && cases.All(c => c.PropertyId != propertyId)) throw ApiException.NotFound();
        var r = CrewReworkCalculator.Calculate(cases);
        var none = new HashSet<string>(StringComparer.Ordinal);
        if (r.ScopeShare is not { } scope)
            return new ConditionFacts(kind, "Crew rework cannot be compared across properties: no property has enough reviewed jobs.", "COMPARISON_GAP", null, "POINTS", asOf, [], none,
                ["Nothing is recommended because there is no comparison to act on. That is unknown, not zero."]);
        var evidence = new List<EvidenceLine>
        {
            new(EvidenceLabels.Known, $"{AiFormat.Percent(scope)} of reviewed crew jobs were sent back at least once across {r.Counted} properties ({r.Reworked} of {r.Reviewed}).", "CRW-004", "/crew-review"),
        };
        var top = r.Contributors.Where(c => propertyId is null || c.PropertyId == propertyId).Take(CrewReworkDefaults.MaxContributors).ToList();
        foreach (var c in top)
            evidence.Add(new(EvidenceLabels.Known, $"{c.PropertyName} sent {c.Reworked} of {c.Reviewed} reviewed crew jobs back, {AiFormat.Points(c.Share - scope)} against the scope, about {Math.Round(c.ExcessReworked, 0)} more than the scope's share would give.", "CRW-004", "/crew-review"));
        var triggers = new HashSet<string>(StringComparer.Ordinal);
        if (r.Excluded.Count > 0)
        {
            triggers.Add(PlaybookTriggers.HasExcluded);
            evidence.Add(new(EvidenceLabels.Known, $"{r.Excluded.Count} properties have fewer than {CrewReworkDefaults.MinimumReviewed} reviewed crew jobs and are left out of the comparison. That is unknown, not zero.", null, null));
        }
        var worst = top.Count > 0 ? top[0] : null;
        var observation = worst is null
            ? $"No counted property sends a larger share of reviewed crew jobs back than the scope's {AiFormat.Percent(scope)}."
            : $"{worst.PropertyName}'s share of reviewed crew jobs sent back is {AiFormat.Points(worst.Share - scope)} against the scope.";
        return new ConditionFacts(kind, observation, "COMPARISON_GAP", worst is null ? null : (worst.Share - scope) * 100m, "POINTS", asOf, evidence, triggers,
            [CrewReworkDefaults.Basis, "The comparison is with the other properties in the same scope, not with an approved range. It says where work is sent back more often, not whose work or why."]);
    }

    /// <summary>
    /// Phase 27 C8d: where a property's NOI for the last complete month is behind its own approved budget. The scope is every active property the person can see; with a property the lines are about that
    /// property alone, still against the scope's totals. Shortfalls are a ratio of sums, a property with a budget NOI under the floor is left out and said so, and the category steps are the bridge the
    /// dashboard draws. Amounts only: no account line and no person is named, and nothing says why NOI is behind.
    /// </summary>
    private async Task<ConditionFacts> NoiFactsAsync(long userKey, string kind, DateOnly asOf, Guid? propertyId, CancellationToken ct)
    {
        var month = new DateOnly(asOf.Year, asOf.Month, 1).AddMonths(-1);
        var period = new FinancePeriod(month, month);
        var f = await finance.FinanceAsync(userKey, asOf, period, new OccupancyFilter(), ct);
        if (propertyId is not null && f.Properties.All(p => p.Property.PropertyId != propertyId)) throw ApiException.NotFound();
        var steps = propertyId is null ? f.Bridge.Steps : (await finance.FinanceAsync(userKey, asOf, period, new OccupancyFilter(PropertyId: propertyId), ct)).Bridge.Steps;
        var r = NoiVarianceCalculator.Calculate(f.Properties.Where(p => p.HasData && p.NoiVsBudget is { Actual: not null, Comparison: not null })
            .Select(p => new NoiCase(p.Property.PropertyId, p.Property.PropertyCode, p.Property.PropertyName, p.NoiVsBudget.Actual!.Value, p.NoiVsBudget.Comparison!.Value)), steps);
        var none = new HashSet<string>(StringComparer.Ordinal);
        var label = month.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
        if (r.ScopeVariance is not { } variance)
            return new ConditionFacts(kind, $"NOI against budget cannot be compared across properties for {label}: no property has a budget NOI at or above the floor.", "COMPARISON_GAP", null, "CURRENCY", asOf, [], none,
                ["Nothing is recommended because there is no comparison to act on. That is unknown, not zero."]);

        var money = (decimal v) => $"{f.CurrencyCode} {AiFormat.Count(Math.Abs(v))}";
        var evidence = new List<EvidenceLine>
        {
            new(EvidenceLabels.Known, $"NOI for {label} is {money(variance)} {(variance >= 0m ? "ahead of" : "behind")} budget across {r.Counted} properties (actual {money(r.ScopeActual)}, budget {money(r.ScopeBudget)}).", MetricRegistry.NoiBudgetVariance, "/finance"),
        };
        var top = r.Contributors.Where(c => propertyId is null || c.PropertyId == propertyId).Take(NoiVarianceDefaults.MaxContributors).ToList();
        foreach (var c in top)
            evidence.Add(new(EvidenceLabels.Known, $"{c.PropertyName} is {money(c.Shortfall)} behind its budget NOI ({AiFormat.Percent(c.Percent)} of it), {AiFormat.Percent(c.Share)} of the shortfall across the scope.", MetricRegistry.NoiBudgetVariance, "/finance"));
        foreach (var s in r.Drivers.Take(NoiVarianceDefaults.MaxDrivers))
            evidence.Add(new(EvidenceLabels.Known, $"{s.Label} lowered NOI by {money(s.NoiImpact)} against budget in {(propertyId is null ? "the scope" : "this property")}.", MetricRegistry.NoiBudgetVariance, "/finance"));
        var triggers = new HashSet<string>(StringComparer.Ordinal);
        if (r.Excluded.Count > 0)
        {
            triggers.Add(PlaybookTriggers.HasExcluded);
            evidence.Add(new(EvidenceLabels.Known, $"{r.Excluded.Count} properties have a budget NOI under {f.CurrencyCode} {AiFormat.Count(NoiVarianceDefaults.MinimumBudgetNoi)} for the month and are left out of the comparison. That is unknown, not zero.", null, null));
        }
        var worst = top.Count > 0 ? top[0] : null;
        var observation = worst is null
            ? $"No counted property has NOI behind its budget for {label}."
            : $"{worst.PropertyName}'s NOI for {label} is {AiFormat.Percent(worst.Percent)} behind its budget.";
        return new ConditionFacts(kind, observation, "COMPARISON_GAP", worst is null ? null : worst.Shortfall, "CURRENCY", asOf, evidence, triggers,
            [NoiVarianceDefaults.Basis, "The comparison is with each property's own approved budget for the last complete month."]);
    }

    private static string Amount(string currency, decimal v) => v.ToString("N2", System.Globalization.CultureInfo.InvariantCulture) + " " + currency;

    /// <summary>
    /// Phase 27 C8e: where a marketing channel costs more per lead than the scope and converts fewer prospects to executed leases. The scope is every channel over the person's properties in the last 90
    /// days; with a property the channels are that property's alone. Ratios of sums, a channel with few prospects left out and said so, first-source attribution stated. Totals only: no prospect,
    /// applicant or property is named, and nothing says why a channel converts less.
    /// </summary>
    private async Task<ConditionFacts> MarketingFactsAsync(long userKey, string kind, DateOnly asOf, Guid? propertyId, CancellationToken ct)
    {
        var (start, end) = marketing.ResolvePeriod(asOf, null, null);
        var res = await marketing.ChannelsAsync(userKey, asOf, start, end, new OccupancyFilter(PropertyId: propertyId), ct);
        if (propertyId is not null && res.PropertiesInScope == 0) throw ApiException.NotFound();
        var r = MarketingChannelCalculator.Calculate(res.Channels.Select(c => new ChannelCase(c.LeadSourceCode, c.LeadSourceName, c.ChannelGroupCode, c.Metrics.Spend.Value ?? 0m, c.Metrics.Prospects, c.Metrics.Applications, c.Metrics.Leases)));
        var none = new HashSet<string>(StringComparer.Ordinal);
        if (r.ScopeCostPerLead is not { } scopeCost || r.ScopeConversion is not { } scopeConversion)
            return new ConditionFacts(kind, "Marketing channels cannot be compared: no channel has enough prospects and spend in the period.", "COMPARISON_GAP", null, "POINTS", asOf, [], none,
                ["Nothing is recommended because there is no comparison to act on. That is unknown, not zero."]);

        var cur = res.CurrencyCode;
        var evidence = new List<EvidenceLine>
        {
            new(EvidenceLabels.Known, $"Across {r.Counted} channels the cost per lead is {Amount(cur, scopeCost)} and {AiFormat.Percent(scopeConversion)} of prospects reach an executed lease ({r.Leases} of {r.Prospects}), {start:d MMM yyyy} to {end:d MMM yyyy}.", MetricRegistry.CostPerLead, "/marketing"),
        };
        var top = r.Contributors.Take(MarketingChannelDefaults.MaxContributors).ToList();
        foreach (var c in top)
            evidence.Add(new(EvidenceLabels.Known, $"{c.Name} costs {Amount(cur, c.CostPerLead)} per lead against {Amount(cur, scopeCost)} and {AiFormat.Percent(c.Conversion)} of its {c.Prospects} prospects reach a lease against {AiFormat.Percent(scopeConversion)}: about {Amount(cur, c.ExcessSpend)} more spent than the scope's cost per lead would give, and about {Math.Round(c.LeaseShortfall, 1)} fewer leases than the scope's rate would give.",
                MetricRegistry.CostPerLead, "/marketing"));
        var triggers = new HashSet<string>(StringComparer.Ordinal);
        if (r.Excluded.Count > 0)
        {
            triggers.Add(PlaybookTriggers.HasExcluded);
            evidence.Add(new(EvidenceLabels.Known, $"{r.Excluded.Count} channels have fewer than {MarketingChannelDefaults.MinimumProspects} prospects, or no spend, and are left out of the comparison. That is unknown, not zero.", null, null));
        }
        var worst = top.Count > 0 ? top[0] : null;
        var observation = worst is null
            ? $"No counted channel costs more per lead and converts fewer prospects than the scope's {Amount(cur, scopeCost)} and {AiFormat.Percent(scopeConversion)}."
            : $"{worst.Name} costs {Amount(cur, worst.CostPerLead)} per lead against {Amount(cur, scopeCost)} for the scope, and converts {AiFormat.Points(worst.Conversion - scopeConversion)} against it.";
        return new ConditionFacts(kind, observation, "COMPARISON_GAP", worst is null ? null : (worst.Conversion - scopeConversion) * 100m, "POINTS", asOf, evidence, triggers,
            [MarketingChannelDefaults.Basis, MarketingParameters.AttributionBasis, "The comparison is with the other channels in the same scope, not with an approved range."]);
    }

    /// <summary>
    /// Phase 27 C8f: where a vendor costs more per completed work order than the vendors as a whole and finishes fewer within target. The scope is the vendors over the person's properties in the last
    /// 90 days; with a property they are that property's alone. Ratios of sums, a vendor with few completed work orders left out and said so. Totals only: no work order, unit or person is named, and
    /// nothing says why a vendor costs more.
    /// </summary>
    private async Task<ConditionFacts> VendorFactsAsync(long userKey, string kind, DateOnly asOf, Guid? propertyId, CancellationToken ct)
    {
        var (start, end) = expenses.ResolvePeriod(asOf, null, null);
        var res = await expenses.AnalyseAsync(userKey, asOf, start, end, new OccupancyFilter(PropertyId: propertyId), ct);
        if (propertyId is not null && res.PropertiesInScope == 0) throw ApiException.NotFound();
        var r = VendorValueCalculator.Calculate(res.Vendors.Select(v => new VendorCase(v.VendorCode, v.VendorName, v.VendorCategoryCode, v.Spend, v.Completed, (int)Math.Round(v.SlaCompliance.Numerator ?? 0m))));
        var none = new HashSet<string>(StringComparer.Ordinal);
        if (r.ScopeCostPerWorkOrder is not { } scopeCost || r.ScopeOnTime is not { } scopeOnTime)
            return new ConditionFacts(kind, "Vendors cannot be compared: no vendor has enough completed work orders with a cost in the period.", "COMPARISON_GAP", null, "POINTS", asOf, [], none,
                ["Nothing is recommended because there is no comparison to act on. That is unknown, not zero."]);

        var cur = res.CurrencyCode;
        var evidence = new List<EvidenceLine>
        {
            new(EvidenceLabels.Known, $"Across {r.Counted} vendors the cost per completed work order is {Amount(cur, scopeCost)} and {AiFormat.Percent(scopeOnTime)} finish within target, {start:d MMM yyyy} to {end:d MMM yyyy}.", MetricRegistry.VendorSlaCompliance, "/procurement"),
        };
        var top = r.Contributors.Take(VendorValueDefaults.MaxContributors).ToList();
        foreach (var v in top)
            evidence.Add(new(EvidenceLabels.Known, $"{v.Name} costs {Amount(cur, v.CostPerWorkOrder)} per completed work order against {Amount(cur, scopeCost)} and {AiFormat.Percent(v.OnTimeRate)} of its {v.Completed} finish within target against {AiFormat.Percent(scopeOnTime)}: about {Amount(cur, v.ExcessSpend)} more than the scope's cost would give, and about {Math.Round(v.MissedOnTime, 1)} fewer on-time completions than the scope's rate would give.",
                MetricRegistry.VendorSlaCompliance, "/procurement"));
        var triggers = new HashSet<string>(StringComparer.Ordinal);
        if (r.Excluded.Count > 0)
        {
            triggers.Add(PlaybookTriggers.HasExcluded);
            evidence.Add(new(EvidenceLabels.Known, $"{r.Excluded.Count} vendors have fewer than {VendorValueDefaults.MinimumCompleted} completed work orders and are left out of the comparison. That is unknown, not zero.", null, null));
        }
        var worst = top.Count > 0 ? top[0] : null;
        var observation = worst is null
            ? $"No counted vendor costs more per work order and finishes fewer within target than the scope's {Amount(cur, scopeCost)} and {AiFormat.Percent(scopeOnTime)}."
            : $"{worst.Name} costs {Amount(cur, worst.CostPerWorkOrder)} per completed work order against {Amount(cur, scopeCost)} for the scope, and finishes {AiFormat.Points(worst.OnTimeRate - scopeOnTime)} within target against it.";
        return new ConditionFacts(kind, observation, "COMPARISON_GAP", worst is null ? null : (worst.OnTimeRate - scopeOnTime) * 100m, "POINTS", asOf, evidence, triggers,
            [VendorValueDefaults.Basis, ExpenseParameters.VendorBasis, "The comparison is with the other vendors in the same scope, not with an approved range."]);
    }

    private async Task<ConditionFacts> PaceGapFactsAsync(long userKey, DateOnly asOf, Guid? propertyId, CancellationToken ct)
    {
        var filter = new OccupancyFilter(PropertyId: propertyId);
        var year = await leasing.ResolveYearAsync(null, "FALL", asOf, ct) ?? throw ApiException.NotFound();
        var s = await leasing.SummaryAsync(userKey, asOf, year, "FALL", filter, ct);
        if (propertyId is not null && s.PropertiesInScope == 0) throw ApiException.NotFound();
        var g = PaceGapCalculator.Calculate(s.Properties.Select(p => p.Row));
        var none = new HashSet<string>(StringComparer.Ordinal);
        if (g.Gap is not { } gap || g.CurrentPace is not { } cur || g.PriorPace is not { } prior)
            return new ConditionFacts(ConditionKinds.PaceGap, "Leasing pace cannot be compared with last year for this scope: no property has a snapshot both now and at the matched day last year.",
                "COMPARISON_GAP", null, "POINTS", s.AsOf, [], none, ["Nothing is recommended because there is no comparison to act on. That is unknown, not zero."]);

        var evidence = new List<EvidenceLine>
        {
            new(EvidenceLabels.Known, $"Leasing pace is {AiFormat.Percent(cur)} against {AiFormat.Percent(prior)} at the same point last year, {AiFormat.Points(gap)}, across {g.Matched} properties with a comparison (net leased beds over target rentable beds).",
                MetricRegistry.PriorYearPaceDelta, "/performance"),
        };
        var triggers = new HashSet<string>(StringComparer.Ordinal);
        var top = g.Contributors.Take(PaceGapParameters.MaxStageProperties).ToList();
        foreach (var c in top)
        {
            evidence.Add(new(EvidenceLabels.Known, $"{c.PropertyName} contributed {AiFormat.Points(c.Contribution)} ({c.NetLeasedBeds} net leased beds against {c.PriorNetLeasedBeds} last year).", MetricRegistry.PriorYearPaceDelta,
                DashboardBuilder.PropertyRoutePrefix + c.PropertyId.ToString("D")));
            if (!c.LikeForLike)
            {
                triggers.Add(PlaybookTriggers.NotLikeForLike);
                evidence.Add(new(EvidenceLabels.Known, $"{c.PropertyName}'s target changed from {(c.PriorTargetBeds?.ToString() ?? "an unknown number")} to {c.TargetBeds} beds, so its comparison is not like for like.", null, null));
            }
        }
        if (g.Excluded.Count > 0)
        {
            triggers.Add(PlaybookTriggers.HasExcluded);
            evidence.Add(new(EvidenceLabels.Known, $"{g.Excluded.Count} properties have no snapshot now or at the matched day last year and are left out of the gap. That is unknown, not zero.", null, null));
        }

        if (propertyId is null && top.Count > 0)
        {
            var since = asOf.AddDays(-LeasingParameters.DefaultCohortDays);
            var scope = await leasing.FunnelAsync(userKey, asOf, since, asOf, filter, ct);
            foreach (var c in top)
            {
                var f = await leasing.FunnelAsync(userKey, asOf, since, asOf, new OccupancyFilter(PropertyId: c.PropertyId), ct);
                Stage(evidence, c.PropertyName, "lead to application", f.Metrics.LeadToApplication.Value, scope.Metrics.LeadToApplication.Value);
                Stage(evidence, c.PropertyName, "application to lease", f.Metrics.ApplicationToLease.Value, scope.Metrics.ApplicationToLease.Value);
            }
        }

        return new ConditionFacts(ConditionKinds.PaceGap, $"Leasing pace is {AiFormat.Points(gap)} against the same point last year.", "COMPARISON_GAP", gap * 100m, "POINTS", s.AsOf, evidence, triggers,
            ["The comparison is against last year's pace at the same days before term start, over the properties that have both snapshots."]);
    }

    /// <summary>A stage rate below the scope's is a measured relationship that is consistent with the gap (INDICATED); anything else is a plain reading (KNOWN). Neither is a cause.</summary>
    private static void Stage(List<EvidenceLine> evidence, string name, string stage, decimal? rate, decimal? scopeRate)
    {
        string R(decimal? v) => v is { } x ? AiFormat.Percent(x) : "no value";
        var behind = rate is { } a && scopeRate is { } b && a < b;
        evidence.Add(new(behind ? EvidenceLabels.Indicated : EvidenceLabels.Known,
            $"{name}'s {stage} rate is {R(rate)} against {R(scopeRate)} across the same scope (last {LeasingParameters.DefaultCohortDays} days, matured cohorts only).", null, null));
    }
}
