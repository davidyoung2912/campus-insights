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
public sealed class WinstonBriefingService(IActionService actions, IAccessService access) : IWinstonBriefingService
{
    public async Task<WinstonBriefingData> BriefAsync(UserRecord user, DateOnly today, CancellationToken ct)
    {
        var take = WinstonBriefingParameters.ExceptionItemsPerSeverity;
        var critical = await actions.ListExceptionsAsync(user, new ExceptionFilter(null, null, Lifecycle.Open, "CRITICAL"), null, take, ct);
        var high = await actions.ListExceptionsAsync(user, new ExceptionFilter(null, null, Lifecycle.Open, "HIGH"), null, take, ct);
        var mine = await actions.ListActionsAsync(user, new ActionFilter(null, null, null, AssignedToMe: true), null, ActionService.MaxPageSize, ct);
        var canCreate = (await access.PermissionsAsync(ct)).Contains(PermissionCodes.ActionsWrite);
        var items = WinstonBriefingRules.Build(critical.Items, high.Items, mine.Items, today, canCreate);
        return new WinstonBriefingData(today, items.Select(i => new BriefingItemData(i.Code, i.Severity, i.Text, i.Rule, i.Route, i.Proposal, i.ExceptionId, i.PropertyId, i.Subject)).ToList());
    }
}
