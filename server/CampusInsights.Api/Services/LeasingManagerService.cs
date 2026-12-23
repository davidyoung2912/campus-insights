using System.Globalization;
using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using R = CampusInsights.Api.Domain.LeasingManagerRules;
using P = CampusInsights.Api.Domain.LeasingManagerParameters;

namespace CampusInsights.Api.Services;

public interface ILeasingManagerService
{
    Task<ManagerMeasures> MeasuresAsync(UserRecord user, Guid? propertyId, int? extraPlaces, CancellationToken ct);
    Task<ManagerRecovery> RecoveryAsync(UserRecord user, CancellationToken ct);
    Task<ManagerRecovery> ReviewFindingAsync(UserRecord user, Guid findingId, LeasingFindingReviewRequest request, CancellationToken ct);
    Task<ManagerRecovery> AddPlanAsync(UserRecord user, LeasingPlanRequest request, CancellationToken ct);
    Task<ManagerRecovery> MilestoneAsync(UserRecord user, Guid planId, Guid milestoneId, bool done, CancellationToken ct);
    Task<ManagerRecovery> CheckAsync(UserRecord user, Guid planId, string? note, CancellationToken ct);
    Task<ManagerRecovery> CloseAsync(UserRecord user, Guid planId, string? status, CancellationToken ct);
    Task<ManagerRecovery> DraftBriefAsync(UserRecord user, CancellationToken ct);
    Task<ManagerRecovery> ApproveBriefAsync(UserRecord user, Guid briefId, CancellationToken ct);
}

/// <summary>
/// LSG15. The leasing manager's pages over their assigned properties. Every measure comes from the service that already computes it, under the manager's own scope; the new rules are in
/// <see cref="LeasingManagerRules"/>. Audit entries carry codes and public ids only, never a name, an address or a note.
/// </summary>
public sealed class LeasingManagerService(
    ILeasingManagerStore store, ILeasingFunnelStore funnelStore, ILeasingFunnelService funnelService, ILeasingService leasing, IOccupancyService occupancy, IMarketingService marketing,
    IRenewalService renewals, IAuditLog audit, IClock clock) : ILeasingManagerService
{
    private const string Term = "FALL";
    private const string RecoveryNote = "Findings, plans and briefs for your assigned properties. A finding is never changed here, a plan's verdict is about the measure and not about the plan, and nothing is sent.";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ManagerMeasures> MeasuresAsync(UserRecord user, Guid? propertyId, int? extraPlaces, CancellationToken ct)
    {
        var extra = extraPlaces ?? 0;
        if (extra is < 0 or > P.MaxExtraPlaces) throw Field("extraPlaces", $"Choose 0 to {P.MaxExtraPlaces} extra places a week.");
        var now = clock.UtcNow;
        var today = clock.Today;
        var since = now.AddDays(-P.ResponseDays);
        var ops = await store.OperationsAsync(user.Id, now, since, today.AddDays(-P.ResponseDays), today.AddDays(P.CapacityDaysAhead), ct);
        var all = ops.Properties.Select(p => new ManagerProperty(p.PropertyId, p.Name)).ToList();
        if (propertyId is not null && all.All(p => p.Id != propertyId)) throw ApiException.NotFound();
        var shown = ops.Properties.Where(p => propertyId is null || p.PropertyId == propertyId).ToList();
        var filter = new OccupancyFilter(PropertyId: propertyId);

        var cohortFrom = today.AddDays(-LeasingParameters.DefaultCohortDays);
        var funnel = await leasing.FunnelAsync(user.Id, today, cohortFrom, today, filter, ct);
        var prospect = await funnelService.ScopeAsync(user, ct);
        var facts = await funnelStore.FactsAsync(user.Id, now, now.AddDays(-LeasingFunnelParameters.WindowDays), today, ct);
        var year = await leasing.ResolveYearAsync(null, Term, today, ct);
        var summary = year is null ? null : await leasing.SummaryAsync(user.Id, today, year, Term, filter, ct);
        var cancellations = year is null ? null : await leasing.CancellationsAsync(user.Id, today, year, Term, null, null, filter, ct);
        var aging = await leasing.StageAgingAsync(user.Id, today, cohortFrom, today, filter, ct);
        var (from, to) = marketing.ResolvePeriod(today, null, null);
        var channels = await marketing.ChannelsAsync(user.Id, today, from, to, filter, ct);
        var (rentFrom, rentTo) = renewals.ResolvePeriod(today, null, null);
        var rent = await renewals.RentAsync(user.Id, today, rentFrom, rentTo, filter, ct);
        var peers = await occupancy.OccupancyAsync(user.Id, today, new OccupancyFilter(), ct);

        var sections = new List<ManagerSection>
        {
            Funnel(shown, funnel, prospect, facts, propertyId),
            Coverage(funnel, summary),
            Conversion(funnel, channels, aging, facts, propertyId),
            Response(shown, ops, now),
            Capacity(shown, ops, today, extra),
            Fallout(shown, ops, cancellations, now),
            Offers(shown, ops, rent),
            Sources(channels),
            Peers(peers, funnel, propertyId),
        };
        return new ManagerMeasures(today, all, propertyId, extra, sections);
    }

    public async Task<ManagerRecovery> RecoveryAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await store.RecoveryAsync(user.Id, clock.UtcNow, ct);
        var current = await CurrentAsync(user, rows.Properties, ct);
        var names = rows.Properties.ToDictionary(p => p.PropertyKey);
        // A finding, plan or grant at a property that is no longer active is left out.
        var findings = rows.Findings.Where(f => names.ContainsKey(f.PropertyKey)).Select(f =>
        {
            var review = rows.Reviews.FirstOrDefault(x => x.FindingKey == f.FindingKey);
            return new ManagerFinding(f.Id, names[f.PropertyKey].PropertyId, names[f.PropertyKey].Name, f.RuleCode, f.RuleName, f.RuleVersion, f.Severity, f.State, f.Title, f.Summary, f.OpenedAtUtc,
                rows.Evidence.Where(e => e.FindingKey == f.FindingKey).Select(Evidence).ToList(),
                review is null ? null : new ManagerReview(review.State, review.Owner, review.Reason is null ? null : R.DeferReasons.GetValueOrDefault(review.Reason, review.Reason), Day(review.DeferUntil), review.By, review.AtUtc));
        }).ToList();
        var owners = rows.Owners.Where(o => names.ContainsKey(o.PropertyKey)).GroupBy(o => (o.Id, o.Name)).Select(g => new ManagerOwner(g.Key.Id, g.Key.Name, g.Select(o => names[o.PropertyKey].PropertyId).ToList())).ToList();
        var plans = rows.Plans.Where(p => names.ContainsKey(p.PropertyKey)).Select(p =>
        {
            var measure = R.Measures.First(m => m.Code == p.Measure);
            var value = current.GetValueOrDefault((names[p.PropertyKey].PropertyId, p.Measure));
            var verdict = R.Verdict(p.Baseline, value, p.Target, measure.LowerIsBetter);
            return new ManagerPlan(p.Id, names[p.PropertyKey].PropertyId, names[p.PropertyKey].Name, measure.Code, measure.Label, p.Baseline, DateOnly.FromDateTime(p.BaselineDate), p.Target, value,
                verdict, R.VerdictText(verdict), p.Owner, DateOnly.FromDateTime(p.ReviewOn), p.Tactics.Split(',').Select(t => R.Tactics.GetValueOrDefault(t, t)).ToList(), p.Status,
                rows.Milestones.Where(m => m.PlanKey == p.PlanKey).Select(m => new ManagerMilestone(m.Id, m.Title, DateOnly.FromDateTime(m.DueDate), m.Done)).ToList(),
                rows.Checks.Where(k => k.PlanKey == p.PlanKey).Select(k => new ManagerCheck(DateOnly.FromDateTime(k.CheckedOn), k.Value, k.Note, k.By)).ToList());
        }).ToList();
        return new ManagerRecovery(
            clock.Today, rows.Properties.Select(p => new ManagerProperty(p.PropertyId, p.Name)).ToList(), owners, findings,
            R.DeferReasons.Select(x => new ManagerChoice(x.Key, x.Value)).ToList(),
            R.Measures.Select(m => new ManagerMeasureChoice(m.Code, m.Label, m.LowerIsBetter)).ToList(),
            R.Tactics.Select(x => new ManagerChoice(x.Key, x.Value)).ToList(),
            current.Select(x => new ManagerMeasureValue(x.Key.Property, x.Key.Measure, x.Value)).ToList(),
            plans,
            rows.Briefs.Select(b => new ManagerBrief(b.Id, DateOnly.FromDateTime(b.WeekStart), b.Status, b.CreatedAtUtc, b.ApprovedAtUtc,
                JsonSerializer.Deserialize<ManagerBriefContent>(b.Content, Json) ?? new ManagerBriefContent([], [], [], []))).ToList(),
            RecoveryNote);
    }

    public async Task<ManagerRecovery> ReviewFindingAsync(UserRecord user, Guid findingId, LeasingFindingReviewRequest r, CancellationToken ct)
    {
        var rows = await store.RecoveryAsync(user.Id, clock.UtcNow, ct);
        var finding = rows.Findings.FirstOrDefault(f => f.Id == findingId) ?? throw ApiException.NotFound();
        var errors = R.CheckReview(r, clock.Today);
        long? owner = null;
        if (r.Action == "ASSIGNED" && r.OwnerId is not null)
        {
            owner = rows.Owners.FirstOrDefault(o => o.Id == r.OwnerId && o.PropertyKey == finding.PropertyKey)?.UserKey;
            if (owner is null) errors["ownerId"] = ["Choose someone who works at this property."];
        }
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var deferred = r.Action == "DEFERRED";
        if (!await store.ReviewFindingAsync(user.Id, finding.FindingKey, r.Action!, owner, deferred ? r.Reason : null, deferred ? r.DeferUntil : null, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_FINDING_REVIEW", findingId, new { state = r.Action, reason = deferred ? r.Reason : null }, ct);
        return await RecoveryAsync(user, ct);
    }

    public async Task<ManagerRecovery> AddPlanAsync(UserRecord user, LeasingPlanRequest r, CancellationToken ct)
    {
        var today = clock.Today;
        var rows = await store.RecoveryAsync(user.Id, clock.UtcNow, ct);
        var errors = R.CheckPlan(r, today);
        var property = rows.Properties.FirstOrDefault(p => p.PropertyId == r.PropertyId);
        if (property is null) errors["propertyId"] = ["Choose one of your properties."];
        var owner = rows.Owners.FirstOrDefault(o => o.Id == r.OwnerId && o.PropertyKey == property?.PropertyKey);
        if (property is not null && owner is null) errors["ownerId"] = ["Choose someone who works at this property."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        if (rows.Plans.Count(p => p.Status == "OPEN") >= P.MaxOpenPlans) throw ApiException.Conflict($"Close a plan first: at most {P.MaxOpenPlans} can be open.");
        if (rows.Plans.Any(p => p.Status == "OPEN" && p.PropertyKey == property!.PropertyKey && p.Measure == r.MeasureCode)) throw ApiException.Conflict("This property already has an open plan for that measure.");
        // The baseline is read here, by the server, never taken from the request.
        var baseline = (await CurrentAsync(user, rows.Properties, ct)).GetValueOrDefault((property!.PropertyId, r.MeasureCode!));
        var plan = new NewRecoveryPlan(property.PropertyKey, r.MeasureCode!, baseline, today, r.Target!.Value, owner!.UserKey, r.ReviewOn!.Value, string.Join(',', r.Tactics!.Distinct()),
            (r.Milestones ?? []).Select(m => (m.Title!.Trim(), m.DueOn!.Value)).ToList());
        var id = await store.AddPlanAsync(user.Id, plan, clock.UtcNow, ct) ?? throw Changed();
        await Audit(user, "LEASING_RECOVERY_PLAN", id, new { measure = r.MeasureCode }, ct);
        return await RecoveryAsync(user, ct);
    }

    public async Task<ManagerRecovery> MilestoneAsync(UserRecord user, Guid planId, Guid milestoneId, bool done, CancellationToken ct)
    {
        if (!await store.SetMilestoneAsync(user.Id, planId, milestoneId, done, clock.UtcNow, ct)) throw ApiException.NotFound();
        await Audit(user, "LEASING_RECOVERY_MILESTONE", planId, new { done }, ct);
        return await RecoveryAsync(user, ct);
    }

    public async Task<ManagerRecovery> CheckAsync(UserRecord user, Guid planId, string? note, CancellationToken ct)
    {
        if (!R.TextFits(note, P.MaxNote)) throw Field("note", $"Keep it within {P.MaxNote} characters, without an email address.");
        var rows = await store.RecoveryAsync(user.Id, clock.UtcNow, ct);
        var plan = rows.Plans.FirstOrDefault(p => p.Id == planId) ?? throw ApiException.NotFound();
        var property = rows.Properties.First(p => p.PropertyKey == plan.PropertyKey);
        var value = (await CurrentAsync(user, rows.Properties, ct)).GetValueOrDefault((property.PropertyId, plan.Measure));
        if (!await store.AddCheckAsync(user.Id, planId, clock.Today, value, string.IsNullOrWhiteSpace(note) ? null : note.Trim(), clock.UtcNow, ct)) throw ApiException.Conflict("This plan is closed.");
        await Audit(user, "LEASING_RECOVERY_CHECK", planId, new { measured = value is not null }, ct);
        return await RecoveryAsync(user, ct);
    }

    public async Task<ManagerRecovery> CloseAsync(UserRecord user, Guid planId, string? status, CancellationToken ct)
    {
        if (status is null || !R.PlanClosings.Contains(status)) throw Field("status", "Choose completed or cancelled.");
        if (!await store.ClosePlanAsync(user.Id, planId, status, clock.UtcNow, ct)) throw ApiException.NotFound();
        await Audit(user, "LEASING_RECOVERY_CLOSE", planId, new { status }, ct);
        return await RecoveryAsync(user, ct);
    }

    public async Task<ManagerRecovery> DraftBriefAsync(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var weekStart = today.AddDays(1 - LeasingTourRules.Weekday(today));
        var now = clock.UtcNow;
        var recovery = await RecoveryAsync(user, ct);
        var prospect = await funnelService.ScopeAsync(user, ct);
        var facts = await funnelStore.FactsAsync(user.Id, now, now.AddDays(-LeasingFunnelParameters.WindowDays), today, ct);
        var measures = await MeasuresAsync(user, null, null, ct);
        var content = Brief(recovery, prospect, facts, measures, now);
        var id = await store.AddBriefAsync(user.Id, weekStart, JsonSerializer.Serialize(content, Json), now, ct);
        await Audit(user, "LEASING_BRIEF_DRAFT", id, new { }, ct);
        return await RecoveryAsync(user, ct);
    }

    public async Task<ManagerRecovery> ApproveBriefAsync(UserRecord user, Guid briefId, CancellationToken ct)
    {
        if (!await store.ApproveBriefAsync(user.Id, briefId, clock.UtcNow, ct)) throw ApiException.NotFound();
        await Audit(user, "LEASING_BRIEF_APPROVE", briefId, new { }, ct);
        return await RecoveryAsync(user, ct);
    }

    /// <summary>Every recovery measure for every property in scope, as a percentage; null when it cannot be measured.</summary>
    private async Task<Dictionary<(Guid Property, string Measure), decimal?>> CurrentAsync(UserRecord user, IReadOnlyList<MgrPropertyRow> properties, CancellationToken ct)
    {
        var today = clock.Today;
        var prospect = await funnelService.ScopeAsync(user, ct);
        var funnel = await leasing.FunnelAsync(user.Id, today, today.AddDays(-LeasingParameters.DefaultCohortDays), today, new OccupancyFilter(), ct);
        var year = await leasing.ResolveYearAsync(null, Term, today, ct);
        var summary = year is null ? null : await leasing.SummaryAsync(user.Id, today, year, Term, new OccupancyFilter(), ct);
        var values = new Dictionary<(Guid, string), decimal?>();
        foreach (var p in properties)
        {
            var card = prospect.Properties.FirstOrDefault(x => x.PropertyId == p.PropertyId);
            var warehouse = funnel.Properties.FirstOrDefault(x => x.Row.PropertyId == p.PropertyId);
            var pace = summary?.Properties.FirstOrDefault(x => x.Row.PropertyId == p.PropertyId);
            decimal? Own(string code) => card?.Measures.FirstOrDefault(m => m.Code == code)?.Value;
            values[(p.PropertyId, "LEAD_RESPONSE")] = Own("LPF-001");
            values[(p.PropertyId, "LEAD_TO_TOUR")] = Own("LPF-002");
            values[(p.PropertyId, "TOUR_TO_APPLICATION")] = Own("LPF-004");
            values[(p.PropertyId, "TOUR_NO_SHOW")] = Own("LPF-005");
            values[(p.PropertyId, "LEAD_TO_APPLICATION")] = Points(warehouse?.Metrics.LeadToApplication.Value);
            values[(p.PropertyId, "APPLICATION_TO_LEASE")] = Points(warehouse?.Metrics.ApplicationToLease.Value);
            values[(p.PropertyId, "LEASING_PACE")] = Points(pace?.Metrics.LeasingPace.Value);
        }
        return values;
    }

    // ---- the nine measure pages ----

    private static ManagerSection Funnel(IReadOnlyList<MgrPropertyRow> shown, FunnelResult funnel, ProspectFunnelData prospect, FunnelFactRows facts, Guid? propertyId)
    {
        var own = shown.Select(p =>
        {
            var leads = facts.Leads.Where(l => l.PropertyId == p.PropertyId).ToList();
            var tours = facts.Tours.Where(t => t.PropertyId == p.PropertyId).ToList();
            return Row(false, p.Name, N(leads.Count), N(leads.Count(l => l.ContactedAtUtc is not null)), N(leads.Count(l => l.HasTour)), N(tours.Count(t => t.StatusCode == "ATTENDED")),
                N(leads.Count(l => l.HasApplication)), "Not recorded", "Not recorded");
        }).ToList();
        var card = propertyId is null ? prospect.Overall : prospect.Properties.FirstOrDefault(x => x.PropertyId == propertyId) ?? prospect.Overall;
        return new ManagerSection("funnel",
        [
            new("Campus Leasing records", ["Property", "Leads", "Contacted", "Booked a tour", "Attended tours", "Applications", "Approvals", "Leases"], own, "No leads in this period.",
                $"Last {LeasingFunnelParameters.WindowDays} days. Approvals and lease signing are not recorded by this product."),
            new("Leasing records", ["Property", "Prospects", "Applications", "Leases", "Lead to application", "Application to lease"],
                funnel.Properties.Select(x => Row(false, x.Row.PropertyName, N(x.Row.UniqueProspects), N(x.Row.ProspectsWithApplication), N(x.Row.ApplicationsWithLease), Ratio(x.Metrics.LeadToApplication.Value), Ratio(x.Metrics.ApplicationToLease.Value))).ToList(),
                "No prospects in this period.", $"Cohort {D(funnel.From)} to {D(funnel.To)}. Data status: {funnel.Quality.Status}. Bed type is not recorded on prospects."),
            new("Measures", ["Measure", "Value", "Count", "Basis"],
                card.Measures.Select(m => Row(false, m.Title, R.Percent(m.Value), $"{N(m.Numerator)} of {N(m.Denominator)}", m.Basis)).ToList(), "Nothing to measure.", card.SmallSample ? "Small sample: read with care." : null)
            {
                Series = new("Funnel measures", 100, card.Measures.Select(m => new ManagerPoint(m.Title, m.Value, R.Percent(m.Value))).ToList()),
            },
        ], "Two sources are shown apart and are never added together.");
    }

    private static ManagerSection Coverage(FunnelResult funnel, LeasingSummaryResult? summary)
    {
        var gaps = new List<ManagerPoint>();
        var rows = (summary?.Properties ?? []).Select(x =>
        {
            var f = funnel.Properties.FirstOrDefault(p => p.Row.PropertyId == x.Row.PropertyId);
            var target = x.Row.TargetBeds;
            var net = x.Row.HasData ? x.Row.Net : (int?)null;
            var remaining = target is { } t && net is { } n ? Math.Max(0, t - n) : (int?)null;
            var open = f is null ? (int?)null : Math.Max(0, f.Row.UniqueProspects - f.Row.ProspectsWithApplication);
            var expected = open is { } o && f?.Metrics.LeadToApplication.Value is { } a && f.Metrics.ApplicationToLease.Value is { } b ? (int?)Math.Round(o * a * b) : null;
            var gap = remaining is { } r && expected is { } e ? (int?)Math.Max(0, r - e) : null;
            gaps.Add(new(x.Row.PropertyName, gap, N(gap)));
            return Row(gap > 0, x.Row.PropertyName, N(target), N(net), N(remaining), N(open), N(expected), N(gap));
        }).ToList();
        return new ManagerSection("coverage",
        [
            new("Next fall", ["Property", "Target beds", "Leased (confirmed)", "Still to lease", "Open prospects", "Forecast leases from them", "Forecast shortfall"], rows, "No property has a pace snapshot for next fall.",
                "Leased beds are confirmed records. The forecast columns assume open prospects convert as the last cohort did; they are not a commitment and suggest no price.") { Series = new("Forecast shortfall by property, in beds", null, gaps) },
        ], "Demand is not split by bed type, because a prospect records none. Flagged rows are short on the forecast.");
    }

    private static ManagerSection Conversion(FunnelResult funnel, MarketingResult channels, StageAgingResult aging, FunnelFactRows facts, Guid? propertyId)
    {
        var tables = new List<ManagerTable>();
        foreach (var stage in ConversionStages.All)
        {
            var result = StageConversionCalculator.Calculate(funnel.Properties.Select(p => p.Row), stage);
            tables.Add(new($"Behind the rest: {ConversionStages.Words(stage)}", ["Property", "Cases", "Converted", "Rate", "Cases short of the group rate"],
                result.Contributors.Select(c => Row(true, c.PropertyName, N(c.Eligible), N(c.Converted), Ratio(c.Rate), c.ShortfallCases.ToString("0", CultureInfo.InvariantCulture))).ToList(),
                "No property with enough cases is below the group rate.",
                $"Group rate {Ratio(result.ScopeRate)} over {result.Counted} properties." + (result.Excluded.Count > 0 ? $" Too few cases to compare: {string.Join(", ", result.Excluded)}." : "")));
        }
        tables.Add(new("By lead source", ["Source", "Prospects", "Applications", "Leases", "Lead to lease"],
            channels.Channels.Select(c => Row(false, c.LeadSourceName, N(c.Metrics.Prospects), N(c.Metrics.Applications), N(c.Metrics.Leases), Ratio(c.Metrics.LeadToLease.Value))).ToList(), "No prospects by source.", "First source only.")
        {
            Series = new("Lead to lease by source", 100, channels.Channels.Select(c => new ManagerPoint(c.LeadSourceName, Points(c.Metrics.LeadToLease.Value), Ratio(c.Metrics.LeadToLease.Value))).ToList()),
        });
        var tours = facts.Tours.Where(t => propertyId is null || t.PropertyId == propertyId).ToList();
        tables.Add(new("After a staffed tour", ["Outcome", "Tours", "Followed by an application"],
            new[] { ("Attended", "ATTENDED"), ("No-show", "NO_SHOW"), ("No outcome recorded", "BOOKED") }
                .Select(x => Row(false, x.Item1, N(tours.Count(t => t.StatusCode == x.Item2)), N(tours.Count(t => t.StatusCode == x.Item2 && t.HasApplication)))).ToList(),
            "No tours in this period.", "Only staffed tours are recorded; no other tour type to compare."));
        tables.Add(new("Time between stages", ["Stage", "Moves", "Average days", "Median days"],
            aging.Stages.Select(s => Row(false, s.Row.StageName, N(s.Row.Transitions), Number(s.Average.Value), Number(s.Row.MedianDays))).ToList(), "No stage moves in this period.", null));
        return new ManagerSection("conversion", tables, "A difference is a measured difference, not a cause. Reasons for dropping out are not collected.");
    }

    private static ManagerSection Response(IReadOnlyList<MgrPropertyRow> shown, ManagerOperationsRows ops, DateTime now)
    {
        var rows = ops.Contacts.Join(shown, c => c.PropertyKey, p => p.PropertyKey, (c, p) => (Contact: c, Property: p,
            Hours: R.BusinessHours(R.Local(c.CreatedAtUtc, p.TimeZone), R.Local(c.AnsweredAtUtc ?? now, p.TimeZone)))).ToList();
        var waiting = rows.Where(x => x.Contact.Open && x.Contact.AnsweredAtUtc is null && x.Contact.FollowUp != "NONE").OrderByDescending(x => x.Hours).ToList();
        var answered = new List<ManagerPoint>();
        return new ManagerSection("response",
        [
            new("Waiting for a person", ["Who", "Kind", "Property", "Arrived", "Business hours waiting"],
                waiting.Take(50).Select(x => Row(R.Overdue(x.Hours), x.Contact.GivenName, x.Contact.Kind, x.Property.Name, D(DateOnly.FromDateTime(R.Local(x.Contact.CreatedAtUtc, x.Property.TimeZone))), Hours(x.Hours))).ToList(),
                "Nobody is waiting.", "People who asked for no follow-up are not listed."),
            new("By property", ["Property", "Received", "Answered", "In time", "Waiting and late"],
                shown.Select(p =>
                {
                    var mine = rows.Where(x => x.Property.PropertyKey == p.PropertyKey).ToList();
                    var due = mine.Where(x => x.Contact.AnsweredAtUtc is not null || R.Overdue(x.Hours)).ToList();
                    var inTime = due.Count(x => x.Contact.AnsweredAtUtc is not null && !R.Overdue(x.Hours));
                    var late = waiting.Count(x => x.Property.PropertyKey == p.PropertyKey && R.Overdue(x.Hours));
                    decimal? share = due.Count == 0 ? null : Math.Round(100m * inTime / due.Count, 1);
                    answered.Add(new(p.Name, share, R.Percent(share)));
                    return Row(late > 0, p.Name, N(mine.Count), N(mine.Count(x => x.Contact.AnsweredAtUtc is not null)), R.Percent(share), N(late));
                }).ToList(), "No leads or questions.", null) { Series = new("Answered in time, by property", 100, answered) },
        ], $"Last {P.ResponseDays} days. A first response is in time within {P.TargetBusinessHours} business hours: Monday to Friday 09:00 to 18:00 and Saturday 10:00 to 14:00, property time. Holidays are not excluded.");
    }

    private static ManagerSection Capacity(IReadOnlyList<MgrPropertyRow> shown, ManagerOperationsRows ops, DateOnly today, int extra)
    {
        var last = today.AddDays(P.CapacityDaysAhead);
        var summary = new List<ManagerRow>();
        var days = new List<ManagerRow>();
        var hosts = new List<ManagerRow>();
        var used = new List<ManagerPoint>();
        var names = new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };
        foreach (var p in shown)
        {
            var windows = ops.Windows.Where(w => w.PropertyKey == p.PropertyKey).ToList();
            var bookings = ops.Bookings.Where(b => b.PropertyKey == p.PropertyKey && b.Status != "CANCELLED").Select(b => (Date: DateOnly.FromDateTime(b.SlotDate), b.HostName)).ToList();
            var places = 0;
            for (var d = today.AddDays(1); d <= last; d = d.AddDays(1)) places += windows.Where(w => w.Weekday == LeasingTourRules.Weekday(d)).Sum(w => w.Capacity);
            var booked = bookings.Count(b => b.Date > today && b.Date <= last);
            var recent = bookings.Where(b => b.Date < today && b.Date >= today.AddDays(-P.DemandDaysBack)).ToList();
            var weekly = Math.Round(recent.Count / (P.DemandDaysBack / 7m), 1);
            var scenario = places + extra * (P.CapacityDaysAhead / 7);
            var share = R.Utilisation(booked, places);
            used.Add(new(p.Name, share, R.Percent(share)));
            summary.Add(Row(weekly * (P.CapacityDaysAhead / 7) > scenario, p.Name, N(places), N(booked), R.Percent(R.Utilisation(booked, places)), Number(weekly), N(scenario), R.Percent(R.Utilisation(booked, scenario))));
            foreach (var weekday in windows.Select(w => w.Weekday).Concat(recent.Select(b => LeasingTourRules.Weekday(b.Date))).Distinct().Order())
            {
                var offered = windows.Where(w => w.Weekday == weekday).Sum(w => w.Capacity);
                var asked = Math.Round(recent.Count(b => LeasingTourRules.Weekday(b.Date) == weekday) / (P.DemandDaysBack / 7m), 1);
                days.Add(Row(asked > offered, p.Name, names[weekday - 1], N(offered), Number(asked)));
            }
            foreach (var host in windows.Where(w => w.HostName is not null).GroupBy(w => w.HostName!).OrderBy(g => g.Key, StringComparer.Ordinal))
                hosts.Add(Row(false, p.Name, host.Key, N(host.Count()), N(bookings.Count(b => b.HostName == host.Key && b.Date > today && b.Date <= last))));
        }
        return new ManagerSection("capacity",
        [
            new($"Next {P.CapacityDaysAhead} days", ["Property", "Places", "Booked", "Used", "Recent tours a week", "Places with the extra", "Used with the extra"], summary, "No tour times are offered.", "The last two columns are a what-if. Nothing is scheduled or changed.") { Series = new("Places booked, by property", 100, used) },
            new("By weekday", ["Property", "Day", "Places", "Recent tours a week"], days, "No tour times are offered.", $"Recent means the last {P.DemandDaysBack} days."),
            new("Hosts", ["Property", "Host", "Tour times a week", "Tours booked ahead"], hosts, "No hosts are named on the tour times.", null),
        ], "Host names come from the offered tour times. This is not a staff schedule.");
    }

    private static ManagerSection Fallout(IReadOnlyList<MgrPropertyRow> shown, ManagerOperationsRows ops, CancellationResult? cancellations, DateTime now)
    {
        var recentFrom = now.AddDays(-30);
        var recentDay = DateOnly.FromDateTime(recentFrom);
        var exits = shown.SelectMany(p =>
        {
            var withdrawn = ops.Handoffs.Where(h => h.PropertyKey == p.PropertyKey && h.Status == "WITHDRAWN").ToList();
            var cancelled = ops.Bookings.Where(b => b.PropertyKey == p.PropertyKey && b.Status == "CANCELLED").Select(b => DateOnly.FromDateTime(b.SlotDate)).Where(d => d <= DateOnly.FromDateTime(now)).ToList();
            var noShows = ops.Bookings.Where(b => b.PropertyKey == p.PropertyKey && b.Status == "NO_SHOW").Select(b => DateOnly.FromDateTime(b.SlotDate)).ToList();
            ManagerRow Line(string what, int recent, int earlier) => Row(R.IsSpike(recent, earlier, 2), p.Name, what, N(recent), N(earlier));
            return new[]
            {
                Line("Applications withdrawn", withdrawn.Count(h => h.UpdatedAtUtc >= recentFrom), withdrawn.Count(h => h.UpdatedAtUtc < recentFrom)),
                Line("Tours cancelled", cancelled.Count(d => d >= recentDay), cancelled.Count(d => d < recentDay)),
                Line("Tour no-shows", noShows.Count(d => d >= recentDay), noShows.Count(d => d < recentDay)),
            };
        }).ToList();
        return new ManagerSection("fallout",
        [
            new("Application and tour fallout", ["Property", "Event", "Last 30 days", "The 60 days before"], exits, "No fallout recorded.", $"Flagged when the last 30 days are at least {P.SpikeMinimum} and more than {P.SpikeFactor:0} times the earlier average."),
            new("Lease cancellations (next fall)", ["Property", "Executed, past the window", "Cancelled", "Rate", "Too recent to judge", "Beds cancelled"],
                (cancellations?.Properties ?? []).Select(x => Row(false, x.Row.PropertyName, N(x.Row.MatureExecuted), N(x.Row.MatureCancelled), Ratio(x.Metrics.CancellationRate.Value), N(x.Row.ImmatureExecuted), N(x.Row.MatureCancelledBeds))).ToList(),
                "No executed leases to judge.", "Cancelled beds return to inventory. Whether one was leased again is not traced.")
            {
                Series = new("Lease cancellation rate by property", 100, (cancellations?.Properties ?? []).Select(x => new ManagerPoint(x.Row.PropertyName, Points(x.Metrics.CancellationRate.Value), Ratio(x.Metrics.CancellationRate.Value))).ToList()),
            },
        ], "Application fallout, lease cancellations and tour events are different things and are not added together. Reasons are not collected.");
    }

    private static ManagerSection Offers(IReadOnlyList<MgrPropertyRow> shown, ManagerOperationsRows ops, RentResult rent)
    {
        var programmes = ops.Concessions.Join(shown, c => c.PropertyKey, p => p.PropertyKey, (c, p) =>
        {
            var flags = R.PolicyFlags(c.AmountPerBed, c.BedCap, c.BedsUsed, c.MaxAmount, c.MaxCap);
            return Row(flags.Count > 0, p.Name, c.Name, Money(c.AmountPerBed, rent.CurrencyCode), c.MaxAmount is { } m ? Money(m, rent.CurrencyCode) : "None", $"{N(c.BedsUsed)} of {N(c.BedCap)}", flags.Count == 0 ? "Within policy" : string.Join("; ", flags));
        }).ToList();
        return new ManagerSection("offers",
        [
            new("Active concession programmes", ["Property", "Programme", "Per bed", "Approved limit", "Beds used", "Against policy"], programmes, "No active programmes.", null),
            new("Rent after concessions", ["Property", "Average rent", "Effective rent", "Concession rate"],
                rent.Properties.Select(x => Row(false, x.Property.PropertyName, x.AverageRent.Value is { } a ? Money(a, rent.CurrencyCode) : "Not available", x.EffectiveRent.Value is { } e ? Money(e, rent.CurrencyCode) : "Not available", Ratio(x.ConcessionRate.Value))).ToList(),
                "No leases in force.", $"Data status: {rent.Status}.")
            {
                Series = new("Concession rate by property", 100, rent.Properties.Select(x => new ManagerPoint(x.Property.PropertyName, Points(x.ConcessionRate.Value), Ratio(x.ConcessionRate.Value))).ToList()),
            },
        ], "A flag asks for a review. Nothing here approves or changes an offer; that belongs to the pricing system and its authorised role.");
    }

    private static ManagerSection Sources(MarketingResult channels) => new("sources",
    [
        new("Source outcomes", ["Source", "Spend", "Prospects", "Applications", "Leases", "Cost per lead", "Cost per application", "Cost per lease"],
            channels.Channels.Select(c => Row(false, c.LeadSourceName, c.Metrics.Spend.Value is { } s ? Money(s, channels.CurrencyCode) : "Not available", N(c.Metrics.Prospects), N(c.Metrics.Applications), N(c.Metrics.Leases),
                Cost(c.Metrics.CostPerLead.Value, channels.CurrencyCode), Cost(c.Metrics.CostPerApplication.Value, channels.CurrencyCode), Cost(c.Metrics.CostPerExecutedLease.Value, channels.CurrencyCode))).ToList(),
            "No marketing records in this period.", $"{D(channels.From)} to {D(channels.To)}. Data status: {channels.Status}.")
        {
            Series = new("Cost per lease by source", null, channels.Channels.Select(c => new ManagerPoint(c.LeadSourceName, c.Metrics.CostPerExecutedLease.Value, Cost(c.Metrics.CostPerExecutedLease.Value, channels.CurrencyCode))).ToList()),
        },
    ], "Each prospect is credited to their first source only. This is not multi-touch attribution, and no campaign record joins to Campus Leasing leads.");

    private static ManagerSection Peers(OccupancyResult occupancy, FunnelResult funnel, Guid? propertyId)
    {
        var inputs = occupancy.Properties.Select(p => new PeerInput(p.PropertyId, p.PropertyCode, p.PropertyName, p.RegionId, p.RegionName, (int?)p.Metrics.RentableBeds.Value, (int?)p.Metrics.LeasedOccupancy.Numerator)).ToList();
        var occupied = new List<ManagerPoint>();
        var rows = inputs.Where(p => propertyId is null || p.PropertyId == propertyId).Select(p =>
        {
            var c = PeerCohortRules.Compare(inputs, p.PropertyId);
            var f = funnel.Properties.FirstOrDefault(x => x.Row.PropertyId == p.PropertyId);
            var lead = f is null ? "Not available" : $"{Ratio(f.Metrics.LeadToApplication.Value)} of {N(f.Row.EligibleProspects)}";
            var similar = c.Status == PeerCohortStatus.Ok ? c.PeerRate : null;
            occupied.Add(new(p.Name, Points(c.Subject?.Rate), c.Subject is { } own ? Ratio(own.Rate) : "Not available", Points(similar), similar is { } r ? $"similar {Ratio(r)}" : null));
            return c.Status == PeerCohortStatus.Ok
                ? Row(c.Gap < 0, p.Name, c.BandLabel!, Ratio(c.Subject!.Rate), Ratio(c.PeerRate), N(c.Size), lead)
                : Row(false, p.Name, c.BandLabel ?? "Unknown", c.Subject is { } s ? Ratio(s.Rate) : "Not available", c.Status == PeerCohortStatus.TooFew ? "Too few similar properties" : "Not available", N(c.Size), lead);
        }).ToList();
        return new ManagerSection("peers",
        [
            new("Similar properties", ["Property", "Size band", "Leased occupancy", "Similar properties together", "In the group", "Lead to application (sample)"], rows, "No properties to compare.",
                "Similar means same region and rentable-bed band among the properties you are assigned to. It is not a ranking.") { Series = new("Leased occupancy, with similar properties marked", 100, occupied) },
        ], "Market, calendar, bed mix and lead-source mix are not matched, so read a difference as a question, not a judgement.");
    }

    // ---- brief ----

    private static ManagerBriefContent Brief(ManagerRecovery recovery, ProspectFunnelData prospect, FunnelFactRows rows, ManagerMeasures measures, DateTime now)
    {
        var week = now.AddDays(-7);
        var before = now.AddDays(-14);
        var facts = new List<ManagerBriefLine>
        {
            new($"New leads in the last 7 days: {N(rows.Leads.Count(l => l.CreatedAtUtc >= week))}; in the 7 days before: {N(rows.Leads.Count(l => l.CreatedAtUtc >= before && l.CreatedAtUtc < week))}.", "funnel"),
        };
        foreach (var m in prospect.Overall.Measures.Where(m => m.Value is not null && m.Code is "LPF-001" or "LPF-002" or "LPF-004" or "LPF-005"))
            facts.Add(new($"{m.Title}: {R.Percent(m.Value)} ({N(m.Numerator)} of {N(m.Denominator)}).", "funnel"));
        var flagged = measures.Sections.SelectMany(s => s.Tables.Select(t => (s.Code, t.Title, Count: t.Rows.Count(x => x.Flag)))).Where(x => x.Count > 0).ToList();
        facts.AddRange(flagged.Select(x => new ManagerBriefLine($"{x.Title}: {N(x.Count)} flagged.", x.Code)));

        var interpretations = new List<ManagerBriefLine>();
        if (flagged.Any(x => x.Code == "response")) interpretations.Add(new("Late responses may be worth a look at who covers which hours.", "capacity"));
        if (flagged.Any(x => x.Code == "conversion")) interpretations.Add(new("A property behind on conversion may differ in product or follow-up; the figures do not say which.", "peers"));
        if (flagged.Any(x => x.Code == "offers")) interpretations.Add(new("A programme outside policy may be approved elsewhere; check with pricing before anything else.", "offers"));

        var missing = prospect.Overall.Measures.Where(m => m.Value is null).Select(m => new ManagerBriefLine($"{m.Title} cannot be measured yet.", "funnel")).ToList();
        missing.Add(new("Approvals, bed type and reasons for dropping out are not recorded.", "conversion"));

        var open = recovery.Findings.Where(f => f.Review is null).Select(f => new ManagerBriefLine($"Finding not yet reviewed: {f.Title} ({f.PropertyName}).", "findings"))
            .Concat(recovery.Plans.Where(p => p.Status == "OPEN").Select(p => new ManagerBriefLine($"Open plan: {p.MeasureLabel} at {p.PropertyName}, owner {p.Owner}, review on {D(p.ReviewOn)}. {p.VerdictText}", "plans"))).ToList();
        return new ManagerBriefContent(facts, interpretations, missing, open);
    }

    private static string Evidence(MgrEvidenceRow e) =>
        e.Label + ": " + (e.Actual is { } a ? a.ToString("0.##", CultureInfo.InvariantCulture) : "not available")
        + (e.Threshold is { } t ? $" against {t.ToString("0.##", CultureInfo.InvariantCulture)}" : "") + $" ({e.Unit.ToLowerInvariant()}{(e.Period is null ? "" : ", " + e.Period)})";

    private static ManagerRow Row(bool flag, params string[] cells) => new(cells, flag);
    private static string N(int? v) => v is { } x ? x.ToString("#,##0", CultureInfo.InvariantCulture) : "Not available";
    private static string Number(decimal? v) => v is { } x ? x.ToString("0.#", CultureInfo.InvariantCulture) : "Not available";
    private static string Hours(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);
    private static decimal? Points(decimal? ratio) => ratio is { } r ? Math.Round(100m * r, 1) : null;
    private static string Ratio(decimal? ratio) => R.Percent(Points(ratio));
    private static string Money(decimal v, string currency) => $"{currency} {v.ToString("#,##0", CultureInfo.InvariantCulture)}";
    private static string Cost(decimal? v, string currency) => v is { } x ? Money(x, currency) : "Not available";
    private static string D(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    private static DateOnly? Day(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;

    private Task Audit(UserRecord user, string code, Guid id, object metadata, CancellationToken ct) =>
        audit.WriteAsync(user.ExternalSubject, code, "LeasingManager", id, AuditOutcome.Success, metadata, ct);
    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });
    private static ApiException Changed() => ApiException.Conflict("This changed while you were working. Reload and try again.");
}
