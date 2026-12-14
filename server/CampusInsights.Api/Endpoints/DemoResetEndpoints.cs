using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Reset the demonstration data from the app (Mycroft M7). The status is anonymous and holds state and counts only. The full reset needs <c>ADMIN.DATA</c> and <c>ADMIN.DEMO</c> (platform administrators), the
/// typed phrase and <c>Demo:ResetEnabled</c>; it answers 202 and runs in the background. The Mycroft-only reset needs <c>ADMIN.DATA</c> and <c>MYCROFT.SIMULATE</c>. Both are audited.
/// </summary>
public static class DemoResetEndpoints
{
    private const string Tag = "Demonstration";

    public static RouteGroupBuilder MapDemoResetEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/demo/status", (HttpContext http, IDemoResetService svc, IClock clock) => Results.Ok(Envelope.Of(http, clock, svc.Status())))
            .AllowAnonymous().WithName("getDemoResetStatus").WithTags(Tag);

        v1.MapPost("/admin/demo/reset", async (DemoResetRequest body, HttpContext http, ICurrentUser current, IDemoResetService svc, IClock clock, CancellationToken ct) =>
            Results.Accepted(null, Envelope.Of(http, clock, await svc.StartAsync(await current.LoadAsync(ct), body.Confirm, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.AdminData, PermissionCodes.AdminDemo).WithName("resetDemonstrationData").WithTags(Tag);

        v1.MapPost("/admin/mycroft/reset", async (DemoResetRequest body, HttpContext http, ICurrentUser current, IMycroftResetService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ResetAsync(await current.LoadAsync(ct), body.Confirm, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.AdminData, PermissionCodes.MycroftSimulate).WithName("resetMycroftState").WithTags(Tag);
        return v1;
    }
}
