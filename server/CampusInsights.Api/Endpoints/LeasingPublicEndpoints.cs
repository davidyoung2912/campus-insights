using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Leasing public content and lead capture (LSG1). Every route is anonymous (a prospect is not a signed-in person) and rate limited. Nothing here reads revenue, occupancy or a resident.
/// A lead is accepted only with consent at the current wording version and a passing (simulated) bot check.
/// </summary>
public static class LeasingPublicEndpoints
{
    public static RouteGroupBuilder MapLeasingPublicEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";

        v1.MapGet("/leasing/public/properties", async (HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("listLeasingProperties");

        v1.MapGet("/leasing/public/properties/{propertyId:guid}", async (Guid propertyId, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DetailAsync(propertyId, ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("getLeasingProperty");

        v1.MapGet("/leasing/public/lead-challenge", (HttpContext http, ILeasingPublicService svc, IClock clock) =>
                Results.Ok(Envelope.Of(http, clock, svc.Challenge(), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("getLeasingLeadChallenge");

        v1.MapPost("/leasing/public/leads", async (CreateLeasingLeadRequest? request, HttpContext http, ILeasingPublicService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SubmitLeadAsync(request ?? new CreateLeasingLeadRequest(null, null, null, null, null, null, false, null, null, null), ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("createLeasingLead");
        return v1;
    }
}
