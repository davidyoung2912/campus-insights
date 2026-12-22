using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Living: the resident's own record. Every route needs <c>LIVING.USE</c>, held only by the RESIDENT access domain, and none names a resident: "me" is implied by the token
/// and resolved on the server (plan section 4.4).
/// </summary>
public static class LivingEndpoints
{
    public static RouteGroupBuilder MapLivingEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Living";
        var g = v1.MapGroup("/living").WithTags(tag);

        g.MapGet("/me", async (HttpContext http, ICurrentUser current, ILivingService living, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await living.MeAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingMe");

        g.MapPost("/me/phase-seen", async (HttpContext http, ICurrentUser current, ILivingService living, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await living.MarkPhaseSeenAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("markLivingPhaseSeen");

        g.MapPost("/demo/next-phase", async (HttpContext http, ICurrentUser current, ILivingService living, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await living.NextPhaseAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("advanceLivingDemoPhase");

        // "Privacy and my data": the resident's own record as a CSV the server builds, never the browser.
        g.MapGet("/my-data", async (HttpContext http, ICurrentUser current, ILivingRecordsService records, IAuditLog audit, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var file = await records.MyDataAsync(user, ct);
            await audit.WriteAsync(user.ExternalSubject, "LIVING_DATA_DOWNLOAD", "LIVING", null, AuditOutcome.Success, new { rows = file.Rows }, ct);
            http.Response.Headers.CacheControl = "no-store";
            return Results.File(file.Bytes, "text/csv; charset=utf-8", file.FileName);
        }).RequirePermission(PermissionCodes.LivingUse).WithName("downloadLivingMyData");

        return v1;
    }
}
