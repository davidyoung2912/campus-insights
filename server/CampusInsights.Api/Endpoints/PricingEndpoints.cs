using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Floor plan pricing (expansion plan R2). Reading needs <c>LEASING.READ</c>; proposing and deciding have their own permissions, and a change is decided by a second person.</summary>
public static class PricingEndpoints
{
    public static RouteGroupBuilder MapPricingEndpoints(this RouteGroupBuilder v1)
    {
        const string read = PermissionCodes.LeasingRead;
        const string propose = PermissionCodes.PricingPropose;
        const string tag = "Pricing";

        v1.MapGet("/pricing/floor-plans", async (Guid propertyId, HttpContext http, ICurrentUser cu, IPricingService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SheetAsync(await cu.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative))).RequirePermission(read).WithName("getFloorPlanPricing").WithTags(tag);
        v1.MapPost("/pricing/rate-changes", async (RateChangeRequest body, HttpContext http, ICurrentUser cu, IPricingService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ProposeAsync(await cu.LoadAsync(ct), body, ct)))).RequirePermission(read, propose).WithName("proposeRateChange").WithTags(tag);
        v1.MapPost("/pricing/rate-changes/{rateChangeId:guid}/decide", async (Guid rateChangeId, DecisionRequest body, HttpContext http, ICurrentUser cu, IPricingService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DecideAsync(await cu.LoadAsync(ct), rateChangeId, body, ct)))).RequirePermission(read, PermissionCodes.PricingApprove).WithName("decideRateChange").WithTags(tag);
        v1.MapPost("/pricing/rate-changes/{rateChangeId:guid}/withdraw", async (Guid rateChangeId, HttpContext http, ICurrentUser cu, IPricingService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.WithdrawAsync(await cu.LoadAsync(ct), rateChangeId, ct)))).RequirePermission(read, propose).WithName("withdrawRateChange").WithTags(tag);
        v1.MapPost("/pricing/concessions", async (ConcessionRequest body, HttpContext http, ICurrentUser cu, IPricingService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.CreateConcessionAsync(await cu.LoadAsync(ct), body, ct)))).RequirePermission(read, propose).WithName("startConcession").WithTags(tag);
        v1.MapPost("/pricing/concessions/{concessionId:guid}/end", async (Guid concessionId, HttpContext http, ICurrentUser cu, IPricingService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.EndConcessionAsync(await cu.LoadAsync(ct), concessionId, ct)))).RequirePermission(read, propose).WithName("endConcession").WithTags(tag);
        return v1;
    }
}
