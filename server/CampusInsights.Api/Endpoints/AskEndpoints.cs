using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Industry expansion V2l: what residents, prospects and the leasing desk file onto the Insights reviews. "Me" is the token; no route names a resident.</summary>
public static class AskEndpoints
{
    public static RouteGroupBuilder MapAskEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/living/asks", async (HttpContext http, ICurrentUser current, IAskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MineAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Living").RequirePermission(PermissionCodes.LivingUse).WithName("getLivingAsks");

        v1.MapPost("/living/asks", async (CreateAskRequest request, HttpContext http, ICurrentUser current, IAskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Living").RequirePermission(PermissionCodes.LivingUse).WithName("createLivingAsk");

        v1.MapPost("/leasing/me/group-enquiry", async (CreateGroupEnquiryRequest request, ICurrentUser current, IAskService svc, CancellationToken ct) =>
            {
                await svc.EnquireAsync(await current.LoadAsync(ct), request, ct);
                return Results.NoContent();
            })
            .WithTags("Campus Leasing").RequirePermission(PermissionCodes.LeasingUse).WithName("createLeasingGroupEnquiry");

        v1.MapPost("/leasing/team/leads/{leadId:guid}/lost", async (Guid leadId, LeadLostRequest request, ICurrentUser current, ILeasingDeskService svc, CancellationToken ct) =>
            {
                await svc.LostAsync(await current.LoadAsync(ct), leadId, request, ct);
                return Results.NoContent();
            })
            .WithTags("Campus Leasing").RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("setLeasingDeskLeadLost");

        return v1;
    }
}
