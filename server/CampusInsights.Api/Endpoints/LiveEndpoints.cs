using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The change cursor behind `/hubs/live` (collaboration C1d). Every signed-in audience may call it, and each person reads only their own changes.</summary>
public static class LiveEndpoints
{
    public static RouteGroupBuilder MapLiveEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/me/changes", async (string? after, HttpContext http, ICurrentUser current, ILiveService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ChangesAsync(await current.LoadAsync(ct), after, ct))))
            .RequireAnyAudience().WithName("listMyChanges").WithTags("Inbox");
        return v1;
    }
}
