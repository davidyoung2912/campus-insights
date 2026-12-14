using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IWinstonStarterService
{
    Task<IReadOnlyList<WinstonStarter>> StartersAsync(UserRecord user, string? roleCode, string pageKey, Guid? propertyId, DateOnly today, CancellationToken ct);
}

/// <summary>Reads the person's briefing (so scope and permission are exactly the briefing's) and hands it to the pure starter rules. No model, nothing written.</summary>
public sealed class WinstonStarterService(IWinstonBriefingService briefing) : IWinstonStarterService
{
    public async Task<IReadOnlyList<WinstonStarter>> StartersAsync(UserRecord user, string? roleCode, string pageKey, Guid? propertyId, DateOnly today, CancellationToken ct) =>
        WinstonStarterRules.Build(pageKey, (await briefing.BriefAsync(user, roleCode, today, ct)).Items.Select(i =>
            new BriefingItem(i.Code, i.Severity, i.Text, i.Rule, i.Route, i.Proposal, i.ExceptionId, i.PropertyId, i.Subject)).ToList(), propertyId);
}
