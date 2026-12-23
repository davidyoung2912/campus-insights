using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The automation builder (industry expansion V7d). AUTOMATION.MANAGE composes and switches; ACTIONS.WRITE uses a draft, within property scope. Either may list.</summary>
public static class AutomationEndpoints
{
    public static RouteGroupBuilder MapAutomationEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Automations";

        v1.MapGet("/automations", async (HttpContext http, ICurrentUser cu, IAccessService access, IAutomationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ListAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequireAnyPermission(PermissionCodes.ActionsWrite, PermissionCodes.AutomationManage).WithName("listAutomations").WithTags(tag);

        v1.MapPost("/automations", async (AutomationRequest body, HttpContext http, ICurrentUser cu, IAccessService access, IAutomationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.CreateAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.AutomationManage).WithName("createAutomation").WithTags(tag);

        v1.MapPost("/automations/dry-run", async (AutomationRequest body, HttpContext http, ICurrentUser cu, IAccessService access, IAutomationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DryRunAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.AutomationManage).WithName("dryRunAutomation").WithTags(tag);

        v1.MapPut("/automations/{automationId:guid}/state", async (Guid automationId, AutomationSwitchRequest body, HttpContext http, ICurrentUser cu, IAccessService access, IAutomationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SwitchAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), automationId, body.On, ct))))
            .RequirePermission(PermissionCodes.AutomationManage).WithName("switchAutomation").WithTags(tag);

        v1.MapPost("/automations/drafts/{draftId:guid}/use", async (Guid draftId, HttpContext http, ICurrentUser cu, IAccessService access, IAutomationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.UseAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), draftId, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("useAutomationDraft").WithTags(tag);

        v1.MapPost("/automations/drafts/{draftId:guid}/dismiss", async (Guid draftId, HttpContext http, ICurrentUser cu, IAccessService access, IAutomationService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DismissAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), draftId, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("dismissAutomationDraft").WithTags(tag);

        return v1;
    }
}
