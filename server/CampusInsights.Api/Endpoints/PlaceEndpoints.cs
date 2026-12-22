using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Place pages (collaboration C4b). Staff only; who belongs to a place is read from access.</summary>
public static class PlaceEndpoints
{
    public static RouteGroupBuilder MapPlaceEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Places";
        const string read = PermissionCodes.PortfolioRead;

        v1.MapGet("/places", async (HttpContext http, ICurrentUser current, IAccessService access, IPlaceService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(read).WithName("listPlaces").WithTags(tag);

        v1.MapGet("/places/page", async (string? kind, Guid? placeId, string? dutyCode, HttpContext http, ICurrentUser current, IAccessService access, IPlaceService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PageAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), kind, placeId, dutyCode, ct))))
            .RequirePermission(read).WithName("getPlacePage").WithTags(tag);

        v1.MapGet("/places/threads/{threadId:guid}", async (Guid threadId, HttpContext http, ICurrentUser current, IAccessService access, IPlaceService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ThreadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), threadId, ct))))
            .RequirePermission(read).WithName("getPlaceThread").WithTags(tag);

        v1.MapPost("/places/threads", async (PlaceThreadRequest body, HttpContext http, ICurrentUser current, IAccessService access, IPlaceService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.StartThreadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(read).WithName("startPlaceThread").WithTags(tag);

        v1.MapPost("/places/archive", async (PlaceArchiveRequest body, HttpContext http, ICurrentUser current, IAccessService access, IPlaceService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ArchiveAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("archivePlace").WithTags(tag);

        return v1;
    }
}
