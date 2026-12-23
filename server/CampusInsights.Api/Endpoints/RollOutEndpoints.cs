using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Roll-outs across properties (collaboration C10, CAS-09). Staff only. Reads need PORTFOLIO.READ; starting one needs ACTIONS.WRITE.</summary>
public static class RollOutEndpoints
{
    public static RouteGroupBuilder MapRollOutEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Roll-outs";
        const string read = PermissionCodes.PortfolioRead;
        const string write = PermissionCodes.ActionsWrite;

        v1.MapGet("/roll-outs", async (HttpContext http, ICurrentUser current, IRollOutService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(read).WithName("listRollOuts").WithTags(tag);

        v1.MapGet("/roll-outs/{rollOutId:guid}", async (Guid rollOutId, HttpContext http, ICurrentUser current, IRollOutService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), rollOutId, ct))))
            .RequirePermission(read).WithName("getRollOut").WithTags(tag);

        v1.MapPost("/roll-outs", async (RollOutCreateRequest body, HttpContext http, ICurrentUser current, IRollOutService svc, IIdempotencyGuard idem, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var made = await idem.RunAsync(user.Id, "createRollOut", http.Request.Headers["Idempotency-Key"].FirstOrDefault(), () => svc.CreateAsync(user, body, ct));
            return Results.Ok(Envelope.Of(http, clock, made));
        }).RequirePermission(write).WithName("createRollOut").WithTags(tag);

        return v1;
    }
}
