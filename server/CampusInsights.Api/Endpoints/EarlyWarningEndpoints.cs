using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Early warning (collaboration C5). Heads-ups are open to all three staff apps; the horizon and alerts are Campus Insights'.</summary>
public static class EarlyWarningEndpoints
{
    public static RouteGroupBuilder MapEarlyWarningEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "EarlyWarning";

        v1.MapGet("/early-warning/horizon", async (int? days, HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.HorizonAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), days, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getHorizon").WithTags(tag);

        v1.MapGet("/early-warning/knock-ons", async (HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AlertsAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listKnockOnAlerts").WithTags(tag);

        v1.MapPost("/early-warning/knock-ons/{alertId:guid}/response", async (Guid alertId, KnockOnResponseRequest body, HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RespondAsync(await current.LoadAsync(ct), alertId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("answerKnockOnAlert").WithTags(tag);

        v1.MapGet("/early-warning/rules", async (HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RulesAsync(ct))))
            .RequirePermission(PermissionCodes.ResponsibilityManage).WithName("listKnockOnRules").WithTags(tag);

        v1.MapPut("/early-warning/rules/{ruleCode}", async (string ruleCode, KnockOnRuleRequest body, HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SetRuleAsync(await current.LoadAsync(ct), ruleCode, body, ct))))
            .RequirePermission(PermissionCodes.ResponsibilityManage).WithName("setKnockOnRule").WithTags(tag);

        v1.MapGet("/heads-ups", async (HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.HeadsUpsAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listHeadsUps").WithTags(tag);

        v1.MapPost("/heads-ups", async (HeadsUpRequest body, HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RaiseHeadsUpAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("raiseHeadsUp").WithTags(tag);

        v1.MapPost("/heads-ups/{headsUpId:guid}/close", async (Guid headsUpId, HeadsUpCloseRequest body, HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CloseHeadsUpAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), headsUpId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("closeHeadsUp").WithTags(tag);

        v1.MapGet("/living/team/heads-ups", async (HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.HeadsUpsAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("listLivingHeadsUps").WithTags(tag);

        v1.MapPost("/living/team/heads-ups", async (HeadsUpRequest body, HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RaiseHeadsUpAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("raiseLivingHeadsUp").WithTags(tag);

        v1.MapPost("/living/team/heads-ups/{headsUpId:guid}/close", async (Guid headsUpId, HeadsUpCloseRequest body, HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CloseHeadsUpAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), headsUpId, body, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("closeLivingHeadsUp").WithTags(tag);

        v1.MapGet("/leasing/team/heads-ups", async (HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.HeadsUpsAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("listLeasingHeadsUps").WithTags(tag);

        v1.MapPost("/leasing/team/heads-ups", async (HeadsUpRequest body, HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RaiseHeadsUpAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("raiseLeasingHeadsUp").WithTags(tag);

        v1.MapPost("/leasing/team/heads-ups/{headsUpId:guid}/close", async (Guid headsUpId, HeadsUpCloseRequest body, HttpContext http, ICurrentUser current, IAccessService access, IEarlyWarningService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CloseHeadsUpAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), headsUpId, body, ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("closeLeasingHeadsUp").WithTags(tag);
        return v1;
    }
}
