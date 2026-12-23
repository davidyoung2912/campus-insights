using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The living simulation (industry expansion V7a): SEASON.PLAY reads a season and decides in it, SEASON.RUN starts, moves and resets it.</summary>
public static class SeasonEndpoints
{
    public static RouteGroupBuilder MapSeasonEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Season";

        v1.MapGet("/season/notice", async (HttpContext http, ISeasonService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.NoticeAsync(ct), DataStatuses.Illustrative)))
            .RequirePermission().WithName("getSeasonNotice").WithTags(tag);

        v1.MapGet("/season", async (HttpContext http, ICurrentUser cu, IAccessService access, ISeasonService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.GetAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.SeasonPlay).WithName("getSeason").WithTags(tag);

        v1.MapPost("/season", async (SeasonStartRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISeasonService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.StartAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.SeasonRun).WithName("startSeason").WithTags(tag);

        v1.MapPut("/season/decisions", async (SeasonDecisionRequest body, HttpContext http, ICurrentUser cu, IAccessService access, ISeasonService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DecideAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.SeasonPlay).WithName("decideInSeason").WithTags(tag);

        v1.MapPost("/season/advance", async (HttpContext http, ICurrentUser cu, IAccessService access, ISeasonService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AdvanceAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.SeasonRun).WithName("advanceSeason").WithTags(tag);

        v1.MapPost("/season/end", async (HttpContext http, ICurrentUser cu, IAccessService access, ISeasonService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.EndAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.SeasonRun).WithName("endSeason").WithTags(tag);

        v1.MapPost("/season/reset", async (HttpContext http, ICurrentUser cu, IAccessService access, ISeasonService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ResetAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.SeasonRun).WithName("resetSeason").WithTags(tag);

        return v1;
    }
}
