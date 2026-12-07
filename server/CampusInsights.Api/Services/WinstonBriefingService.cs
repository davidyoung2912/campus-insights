using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IWinstonBriefingService
{
    Task<WinstonBriefingData> BriefAsync(UserRecord user, DateOnly today, CancellationToken ct);
}

/// <summary>
/// Reads the person's own open exceptions and assigned actions through the action service (so scope is applied exactly as the Work screens apply it) and hands them to the pure
/// rules. It uses no model and writes nothing, so it works with no key and costs nothing.
/// </summary>
public sealed class WinstonBriefingService(IActionService actions, IAccessService access, IReportStore reports, IDataOpsService dataOps, IAccessAdminService accessAdmin) : IWinstonBriefingService
{
    public async Task<WinstonBriefingData> BriefAsync(UserRecord user, DateOnly today, CancellationToken ct)
    {
        var take = WinstonBriefingParameters.ExceptionItemsPerSeverity;
        var critical = await actions.ListExceptionsAsync(user, new ExceptionFilter(null, null, Lifecycle.Open, "CRITICAL"), null, take, ct);
        var high = await actions.ListExceptionsAsync(user, new ExceptionFilter(null, null, Lifecycle.Open, "HIGH"), null, take, ct);
        var mine = await actions.ListActionsAsync(user, new ActionFilter(null, null, null, AssignedToMe: true), null, ActionService.MaxPageSize, ct);
        var permissions = await access.PermissionsAsync(ct);
        var canCreate = permissions.Contains(PermissionCodes.ActionsWrite);
        var items = WinstonBriefingRules.Build(critical.Items, high.Items, mine.Items, today, canCreate, await SignalsAsync(user, permissions, ct));
        return new WinstonBriefingData(today, items.Select(i => new BriefingItemData(i.Code, i.Severity, i.Text, i.Rule, i.Route, i.Proposal, i.ExceptionId, i.PropertyId, i.Subject)).ToList());
    }

    /// <summary>The counts behind the approval, data and grant items. Each source is read only when the person holds the permission its own screen needs, and the read goes through the same service or store that screen uses.</summary>
    private async Task<BriefingSignals> SignalsAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
    {
        int? reportCount = null, delegations = null, datasets = null, expiring = null, review = null;
        string? worst = null;
        if (permissions.Contains(PermissionCodes.ReportsApprove)) reportCount = (await reports.ListPendingAsync(50, ct)).Count;
        if (permissions.Contains(PermissionCodes.AdminData))
        {
            var health = await dataOps.HealthAsync(ct);
            var needing = health.Datasets.Where(d => d.StatusCode != DataOps.Current).ToList();
            datasets = needing.Count;
            worst = needing.OrderByDescending(d => DataOps.Rank(d.StatusCode)).Select(d => d.StatusCode).FirstOrDefault();
        }
        if (permissions.Contains(PermissionCodes.AdminAccess))
        {
            var list = await accessAdmin.ListAsync(user, true, ct);
            delegations = list.Items.Count(d => d.StatusCode == AccessRules.Requested && d.CanDecide);
            var grants = await accessAdmin.ReviewListAsync(user, ct);
            expiring = grants.Items.Count(g => g.Flags.Contains("EXPIRING_SOON"));
            review = grants.Items.Count(g => g.Flags.Contains("REVIEW_OVERDUE"));
        }
        return new BriefingSignals(reportCount, delegations, datasets, worst, expiring, review);
    }
}
