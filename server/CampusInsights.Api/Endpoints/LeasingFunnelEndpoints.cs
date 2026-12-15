using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The Campus Leasing funnel for the property team (LSG6). The measures need <c>LEASING.READ</c>; the waiting leads and tours and the two things a person records need <c>LEASING.MANAGE</c>. Every
/// route is scoped to the properties the person may see, a lead and a tour are addressed by public id, and no route returns an email address or a number.
/// </summary>
public static class LeasingFunnelEndpoints
{
    public static RouteGroupBuilder MapLeasingFunnelEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";

        v1.MapGet("/analytics/leasing/prospect-funnel", async (HttpContext http, ICurrentUser current, ILeasingFunnelService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ScopeAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingRead).WithName("getLeasingProspectFunnel");

        v1.MapGet("/leasing/funnel/work", async (HttpContext http, ICurrentUser current, ILeasingFunnelService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WorkAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingManage).WithName("getLeasingFunnelWork");

        v1.MapPost("/leasing/funnel/leads/{leadId:guid}/contacted", async (Guid leadId, HttpContext http, ICurrentUser current, ILeasingFunnelService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MarkContactedAsync(await current.LoadAsync(ct), leadId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingManage).WithName("markLeasingLeadContacted");

        v1.MapPost("/leasing/funnel/questions/{questionId:guid}/answered", async (Guid questionId, HttpContext http, ICurrentUser current, ILeasingFunnelService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MarkQuestionAnsweredAsync(await current.LoadAsync(ct), questionId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingManage).WithName("markLeasingQuestionAnswered");

        v1.MapPost("/leasing/funnel/tours/{bookingId:guid}/outcome", async (Guid bookingId, RecordTourOutcomeRequest? request, HttpContext http, ICurrentUser current, ILeasingFunnelService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RecordOutcomeAsync(await current.LoadAsync(ct), bookingId, request ?? new RecordTourOutcomeRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingManage).WithName("recordLeasingTourOutcome");
        return v1;
    }
}
