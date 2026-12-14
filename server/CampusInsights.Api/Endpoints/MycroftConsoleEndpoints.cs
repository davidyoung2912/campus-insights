using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The data administrator's console for Mycroft and Winston (M8). Reading is <c>ADMIN.DATA</c>; changing a setting or replaying an event also needs <c>MYCROFT.ADMIN</c> and is audited.
/// </summary>
public static partial class MycroftConsoleEndpoints
{
    private const string Tag = "Mycroft Administration";

    [GeneratedRegex("^[A-Za-z0-9.]{1,80}$")]
    private static partial Regex SettingCodePattern();

    [GeneratedRegex("^[A-Z]{2,6}-[0-9]{3}$")]
    private static partial Regex RuleCodePattern();

    public static RouteGroupBuilder MapMycroftConsoleEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/admin/mycroft/configuration", async (HttpContext http, IAccessService access, IMycroftConfigService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ListAsync((await access.PermissionsAsync(ct)).Contains(PermissionCodes.MycroftAdmin), ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("getMycroftConfiguration").WithTags(Tag);

        v1.MapPut("/admin/mycroft/configuration/{code}", async (string code, MycroftSettingRequest body, HttpContext http, ICurrentUser current, IMycroftConfigService svc, IClock clock, CancellationToken ct) =>
        {
            if (!SettingCodePattern().IsMatch(code)) throw ApiException.NotFound("That setting was not found.");
            return Results.Ok(Envelope.Of(http, clock, await svc.SetAsync(await current.LoadAsync(ct), code, body.Value, Correlation.Of(http), ct)));
        }).RequirePermission(PermissionCodes.AdminData, PermissionCodes.MycroftAdmin).WithName("setMycroftSetting").WithTags(Tag);

        v1.MapDelete("/admin/mycroft/configuration/{code}", async (string code, HttpContext http, ICurrentUser current, IMycroftConfigService svc, IClock clock, CancellationToken ct) =>
        {
            if (!SettingCodePattern().IsMatch(code)) throw ApiException.NotFound("That setting was not found.");
            return Results.Ok(Envelope.Of(http, clock, await svc.ClearAsync(await current.LoadAsync(ct), code, Correlation.Of(http), ct)));
        }).RequirePermission(PermissionCodes.AdminData, PermissionCodes.MycroftAdmin).WithName("clearMycroftSetting").WithTags(Tag);

        v1.MapGet("/admin/mycroft/delivery", async (int? windowHours, HttpContext http, IMycroftConsoleService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DeliveryAsync(windowHours, ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("getMycroftDelivery").WithTags(Tag);

        v1.MapPost("/admin/mycroft/events/{eventId:guid}/replay", async (Guid eventId, HttpContext http, ICurrentUser current, IMycroftConsoleService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ReplayAsync(await current.LoadAsync(ct), eventId, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.AdminData, PermissionCodes.MycroftAdmin).WithName("replayMycroftEvent").WithTags(Tag);

        v1.MapGet("/admin/mycroft/findings/{id:guid}", async (Guid id, HttpContext http, IMycroftConsoleService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.FindingAsync(id, ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("getMycroftAdminFinding").WithTags(Tag);

        v1.MapGet("/admin/mycroft/rules/{ruleCode}", async (string ruleCode, HttpContext http, IMycroftConsoleService svc, IClock clock, CancellationToken ct) =>
        {
            if (!RuleCodePattern().IsMatch(ruleCode)) throw ApiException.NotFound("That monitor was not found.");
            return Results.Ok(Envelope.Of(http, clock, await svc.RuleAsync(ruleCode, ct)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("getMycroftRule").WithTags(Tag);

        v1.MapGet("/admin/winston/briefing", async (HttpContext http, IMycroftConsoleService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.WinstonBriefingAsync(ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("getWinstonAdminBriefing").WithTags("Administration & Data Operations");

        v1.MapGet("/admin/winston/evaluation", (HttpContext http, IMycroftConsoleService svc, IClock clock) =>
            Results.Ok(Envelope.Of(http, clock, svc.WinstonEvaluation())))
            .RequirePermission(PermissionCodes.AdminData).WithName("getWinstonAdminEvaluation").WithTags("Administration & Data Operations");
        return v1;
    }
}
