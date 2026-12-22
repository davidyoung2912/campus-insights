using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The site team's day (collaboration C4d), on one route set for the Living team and one for Campus Insights staff.</summary>
public static class DayEndpoints
{
    public static RouteGroupBuilder MapDayEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Day";

        v1.MapGet("/day", async (Guid? propertyId, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.BoardAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getDayBoard").WithTags(tag);

        v1.MapPost("/day/entries", async (DayEntryRequest body, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AddEntryAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("addDayEntry").WithTags(tag);

        v1.MapPost("/day/entries/{entryId:guid}/pass", async (Guid entryId, DayPassRequest body, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PassAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), entryId, body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("passDayEntry").WithTags(tag);

        v1.MapPost("/day/entries/{entryId:guid}/acknowledge", async (Guid entryId, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), entryId, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("acknowledgeDayEntry").WithTags(tag);

        v1.MapPost("/day/entries/{entryId:guid}/done", async (Guid entryId, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.DoneAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), entryId, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("finishDayEntry").WithTags(tag);

        v1.MapPost("/day/checks", async (DayCheckRequest body, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AddCheckAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("addDayCheck").WithTags(tag);

        v1.MapPut("/day/checks/{checkId:guid}/tick", async (Guid checkId, DayTickRequest body, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.TickAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), checkId, body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("tickDayCheck").WithTags(tag);

        v1.MapDelete("/day/checks/{checkId:guid}", async (Guid checkId, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RemoveCheckAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), checkId, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("removeDayCheck").WithTags(tag);

        v1.MapGet("/living/team/day", async (Guid? propertyId, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.BoardAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("getLivingDayBoard").WithTags(tag);

        v1.MapPost("/living/team/day/entries", async (DayEntryRequest body, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AddEntryAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("addLivingDayEntry").WithTags(tag);

        v1.MapPost("/living/team/day/entries/{entryId:guid}/pass", async (Guid entryId, DayPassRequest body, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PassAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), entryId, body, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("passLivingDayEntry").WithTags(tag);

        v1.MapPost("/living/team/day/entries/{entryId:guid}/acknowledge", async (Guid entryId, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), entryId, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("acknowledgeLivingDayEntry").WithTags(tag);

        v1.MapPost("/living/team/day/entries/{entryId:guid}/done", async (Guid entryId, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.DoneAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), entryId, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("finishLivingDayEntry").WithTags(tag);

        v1.MapPost("/living/team/day/checks", async (DayCheckRequest body, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AddCheckAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("addLivingDayCheck").WithTags(tag);

        v1.MapPut("/living/team/day/checks/{checkId:guid}/tick", async (Guid checkId, DayTickRequest body, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.TickAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), checkId, body, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("tickLivingDayCheck").WithTags(tag);

        v1.MapDelete("/living/team/day/checks/{checkId:guid}", async (Guid checkId, HttpContext http, ICurrentUser current, IAccessService access, IDayService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RemoveCheckAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), checkId, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("removeLivingDayCheck").WithTags(tag);
        return v1;
    }
}
