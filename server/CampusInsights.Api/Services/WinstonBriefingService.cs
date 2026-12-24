using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IWinstonBriefingService
{
    Task<WinstonBriefingData> BriefAsync(UserRecord user, string? roleCode, DateOnly today, CancellationToken ct);
}

/// <summary>
/// With portfolio read, reads the person's own open exceptions and assigned actions through the action service (so scope is applied exactly as the Work screens apply it) and hands them to the pure
/// rules. It uses no model and writes nothing, so it works with no key and costs nothing.
/// </summary>
public sealed class WinstonBriefingService(IActionService actions, IAccessService access, IReportStore reports, IDataOpsService dataOps, IAccessAdminService accessAdmin, ILeasingService leasing, IFinanceService finance,
    IHomeScorecardService scorecards, IPartnershipService partnerships, ILegalService legal, IDevelopmentService development, IDevelopmentGateStore gates, IFacilitiesService facilities, IInvestorService investor,
    IClock clock, ILogger<WinstonBriefingService> log, IWinstonOutcomeStore? outcomes = null, IMycroftFindingService? mycroft = null,
    IReviewService? reviews = null, IFieldCheckStore? fieldChecks = null) : IWinstonBriefingService
{
    /// <summary>Work orders past target are said to the roles that run them, not to everyone who may read operations.</summary>
    private static readonly IReadOnlySet<string> WorkOrderRoles = new HashSet<string>(StringComparer.Ordinal) { "FACILITIES", "PROPERTY_MANAGER", "REGIONAL_MANAGER" };

    /// <summary>The roles that meet a deposit deadline or an energy limit; the board reads many reviews, so it is not built for everyone's Home.</summary>
    private static readonly IReadOnlySet<string> BoardRoles = new HashSet<string>(StringComparer.Ordinal) { "PROPERTY_MANAGER", "REGIONAL_MANAGER", "FINANCE", "ASSET_MANAGER", "COO" };

    /// <param name="roleCode">The role the person is working as, already checked to be one they hold. It picks the scorecard and the work-order item; permissions decide what is read.</param>
    public async Task<WinstonBriefingData> BriefAsync(UserRecord user, string? roleCode, DateOnly today, CancellationToken ct)
    {
        var permissions = await access.PermissionsAsync(ct);
        IReadOnlyList<ExceptionSummary> critical = [], high = [];
        IReadOnlyList<ActionItem> mine = [];
        // The Work screens need portfolio read, so their records are not read at all without it.
        if (permissions.Contains(PermissionCodes.PortfolioRead))
        {
            var take = WinstonBriefingParameters.ExceptionItemsPerSeverity;
            critical = (await actions.ListExceptionsAsync(user, new ExceptionFilter(null, null, Lifecycle.Open, "CRITICAL"), null, take, ct)).Items;
            high = (await actions.ListExceptionsAsync(user, new ExceptionFilter(null, null, Lifecycle.Open, "HIGH"), null, take, ct)).Items;
            mine = (await actions.ListActionsAsync(user, new ActionFilter(null, null, null, AssignedToMe: true), null, ActionService.MaxPageSize, ct)).Items;
        }
        var canCreate = permissions.Contains(PermissionCodes.ActionsWrite);
        var signals = await PersonaSignalsAsync(await SignalsAsync(user, permissions, today, ct), user, roleCode, permissions, today, ct);
        // Mycroft findings addressed to this person (M5), read through the finding service so audience, scope and the evidence permission are applied as on the finding screen.
        if (mycroft is not null && permissions.Contains(PermissionCodes.MycroftRead))
            await SourceAsync("mycroft", ct, async () =>
            {
                var open = await mycroft.MineAsync(user, permissions, "open", null, MycroftFindingService.DefaultLimit, ct);
                signals = signals with
                {
                    Findings = open.Items.Where(f => WinstonBriefingParameters.FindingSeverities.Contains(f.Severity) && WinstonBriefingParameters.FindingStates.Contains(f.State))
                        .Select(f => new BriefingFinding(f.Id, f.Severity, f.Title, f.PropertyName)).ToList(),
                };
            });
        IReadOnlyList<BriefingItem> items = WinstonBriefingRules.Build(critical, high, mine, today, canCreate, signals);
        // W5: what this person already confirmed today or keeps dismissing. A failed read leaves the briefing as it was.
        if (outcomes is not null)
            await SourceAsync("outcomes", ct, async () => items = WinstonOutcomeRules.Apply(items, await outcomes.RecentAsync(user.Id, today, ct), today));
        return new WinstonBriefingData(today, items.Select(i => new BriefingItemData(i.Code, i.Severity, i.Text, i.Rule, i.Route, i.Proposal, i.ExceptionId, i.PropertyId, i.Subject)).ToList());
    }

    /// <summary>
    /// One optional source. A failure is logged and leaves that item out; it never takes the exceptions and actions down with it. When the caller has gone away the exception is let
    /// through, so no further source is read: SqlClient can report a cancelled command as a SqlException ("Operation cancelled by user"), which is not a failed source.
    /// </summary>
    private async Task SourceAsync(string name, CancellationToken ct, Func<Task> read)
    {
        try { await read(); }
        catch (Exception e) when (e is not OperationCanceledException && !ct.IsCancellationRequested) { log.LogWarning(e, "Winston briefing source {Source} failed", name); }
    }

    /// <summary>The counts and figures behind the pace, NOI, approval, data and grant items. Each source is read only when the person holds the permission its own screen needs, and the read goes through the same service or store that screen uses.</summary>
    private async Task<BriefingSignals> SignalsAsync(UserRecord user, IReadOnlySet<string> permissions, DateOnly today, CancellationToken ct)
    {
        int? reportCount = null, delegations = null, datasets = null, expiring = null, review = null;
        string? worst = null;
        if (permissions.Contains(PermissionCodes.ReportsApprove))
            await SourceAsync("approvals", ct, async () => reportCount = await reports.CountPendingForApproverAsync(user.Id, ct));
        if (permissions.Contains(PermissionCodes.AdminData))
        {
            await SourceAsync("data", ct, async () =>
            {
                var health = await dataOps.HealthAsync(ct);
                var needing = health.Datasets.Where(d => d.StatusCode != DataOps.Current).ToList();
                datasets = needing.Count;
                worst = needing.OrderByDescending(d => DataOps.Rank(d.StatusCode)).Select(d => d.StatusCode).FirstOrDefault();
            });
        }
        if (permissions.Contains(PermissionCodes.AdminAccess))
        {
            await SourceAsync("access", ct, async () =>
            {
                var list = await accessAdmin.ListAsync(user, true, ct);
                delegations = list.Items.Count(d => d.StatusCode == AccessRules.Requested && d.CanDecide);
                var grants = await accessAdmin.ReviewListAsync(user, ct);
                expiring = grants.Items.Count(g => g.Flags.Contains("EXPIRING_SOON"));
                review = grants.Items.Count(g => g.Flags.Contains("REVIEW_OVERDUE"));
            });
        }
        decimal? pace = null, noiVariance = null, noiBudget = null;
        int? matched = null;
        string? currency = null, through = null;
        if (permissions.Contains(PermissionCodes.PortfolioRead) && permissions.Contains(PermissionCodes.LeasingRead))
        {
            await SourceAsync("pace", ct, async () =>
            {
                if (await leasing.ResolveYearAsync(null, "FALL", today, ct) is not { } year) return;
                var summary = await leasing.SummaryAsync(user.Id, today, year, "FALL", new OccupancyFilter(), ct);
                pace = summary.Metrics.PriorYear.Delta.Value;
                matched = summary.Metrics.PriorYear.MatchedProperties;
            });
        }
        if (permissions.Contains(PermissionCodes.FinanceRead))
        {
            await SourceAsync("noi", ct, async () =>
            {
                var period = finance.ResolvePeriod(today, null, null);
                var result = await finance.FinanceAsync(user.Id, today, period, new OccupancyFilter(), ct);
                (noiVariance, noiBudget, currency, through) = (result.Bridge.Variance, result.Bridge.Starting, result.CurrencyCode, period.ToMonth.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture));
            });
        }
        return new BriefingSignals(reportCount, delegations, datasets, worst, expiring, review, pace, matched, noiVariance, noiBudget, currency, through);
    }

    /// <summary>The persona signals, each read only with the permission its own screen needs; agreements, vehicles and projects are reached only through grants of their own, inside the services.</summary>
    private async Task<BriefingSignals> PersonaSignalsAsync(BriefingSignals signals, UserRecord user, string? roleCode, IReadOnlySet<string> permissions, DateOnly today, CancellationToken ct)
    {
        var s = signals;
        var home = WorkspaceCatalog.For(roleCode);
        if (WorkspaceCatalog.CanOpenHome(home, permissions))
            await SourceAsync("scorecard", ct, async () => s = s with { Behind = WinstonBriefingRules.Behind(await scorecards.CardsAsync(user.Id, home.HomeDashboard!, today, ct)) });
        if (permissions.Contains(PermissionCodes.PartnerRead))
            await SourceAsync("partnerships", ct, async () =>
            {
                var (from, to) = partnerships.ResolvePeriod(today, null, null);
                var totals = (await partnerships.PartnershipsAsync(user.Id, today, from, to, new OccupancyFilter(), ct)).Totals;
                s = s with { PartnerOverdue = totals.OverdueCount, PartnerDueSoon = totals.DueSoonCount };
            });
        if (permissions.Contains(PermissionCodes.LegalRead))
            await SourceAsync("legal", ct, async () =>
            {
                var totals = (await legal.LegalAsync(user.Id, today, ct)).Totals;
                s = s with { LegalOverdue = totals.OverdueCount, LegalDueSoon = totals.DueSoonCount };
            });
        if (permissions.Contains(PermissionCodes.FinanceRead) && permissions.Contains(PermissionCodes.OperationsRead))
        {
            await SourceAsync("milestones", ct, async () => s = s with { MilestonesOverdue = (await development.DevelopmentAsync(user.Id, today, new OccupancyFilter(), ct)).Totals.OverdueMilestones });
            if (permissions.Contains(PermissionCodes.ReportsApprove))
                await SourceAsync("gates", ct, async () => s = s with { GatesAwaitingDecision = await gates.CountAwaitingAsync(user.Id, clock.UtcNow, ct) });
        }
        if (roleCode is not null && WorkOrderRoles.Contains(roleCode) && permissions.Contains(PermissionCodes.OperationsRead))
            await SourceAsync("work orders", ct, async () =>
            {
                var (from, to) = facilities.ResolvePeriod(today, null, null);
                s = s with { WorkOrdersOverdue = (await facilities.FacilitiesAsync(user.Id, today, from, to, new OccupancyFilter(), ct)).OverdueOpen };
            });
        if (reviews is not null && roleCode is not null && BoardRoles.Contains(roleCode) && permissions.Contains(PermissionCodes.PortfolioRead))
            await SourceAsync("opportunity board", ct, async () =>
            {
                var board = await reviews.GetAsync(user, OpportunityReviews.Code, null, ct);
                s = s with { BoardAtRisk = board.Lists.FirstOrDefault(l => l.Key == "atrisk")?.TotalRows };
            });
        if (fieldChecks is not null && roleCode is not null && WorkOrderRoles.Contains(roleCode) && permissions.Contains(PermissionCodes.OperationsRead))
            await SourceAsync("field checks", ct, async () =>
            {
                var rows = await fieldChecks.RecentAsync(user.Id, clock.UtcNow, today, null, FieldCheckService.MaxRecent, ct);
                var items = rows.Items.ToLookup(i => i.CheckId);
                s = s with
                {
                    FieldChecksFlagged = rows.Checks.Count(c => c.BusinessDate > today.AddDays(-WinstonBriefingParameters.FieldCheckDays)
                        && items[c.PublicId].Any(i => FieldCheckRules.IsFlagged(c.KindCode, i.ConditionCode))),
                };
            });
        if (permissions.Contains(PermissionCodes.InvestorRead))
            await SourceAsync("vehicles", ct, async () => s = s with { VehiclesWithoutSnapshot = (await investor.InvestorAsync(user.Id, today, ct)).Vehicles.Count(v => !v.Vehicle.HasPosition) });
        return s;
    }
}
