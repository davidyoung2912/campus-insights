using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Handover (collaboration C10, MEM-01). Staff only. Reads need PORTFOLIO.READ; offering, answering and withdrawing need ACTIONS.WRITE.</summary>
public static class HandoverEndpoints
{
    public static RouteGroupBuilder MapHandoverEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Handover";
        const string read = PermissionCodes.PortfolioRead;
        const string write = PermissionCodes.ActionsWrite;

        v1.MapGet("/handovers", async (HttpContext http, ICurrentUser current, IAccessService access, IHandoverService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(read).WithName("listHandovers").WithTags(tag);

        v1.MapGet("/handovers/options", async (HttpContext http, ICurrentUser current, IAccessService access, IHandoverService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.OptionsAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(write).WithName("getHandoverOptions").WithTags(tag);

        v1.MapGet("/handovers/preview", async (Guid propertyId, string? dutyCode, Guid? fromUserId, HttpContext http, ICurrentUser current, IAccessService access, IHandoverService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PreviewAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, dutyCode, fromUserId, ct))))
            .RequirePermission(write).WithName("previewHandover").WithTags(tag);

        v1.MapGet("/handovers/{handoverId:guid}", async (Guid handoverId, HttpContext http, ICurrentUser current, IAccessService access, IHandoverService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), handoverId, ct))))
            .RequirePermission(read).WithName("getHandover").WithTags(tag);

        v1.MapPost("/handovers", async (HandoverCreateRequest body, HttpContext http, ICurrentUser current, IAccessService access, IHandoverService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.OfferAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(write).WithName("offerHandover").WithTags(tag);

        v1.MapPost("/handovers/{handoverId:guid}/answer", async (Guid handoverId, HandoverAnswerRequest body, HttpContext http, ICurrentUser current, IAccessService access, IHandoverService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AnswerAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), handoverId, body, ct))))
            .RequirePermission(write).WithName("answerHandover").WithTags(tag);

        v1.MapPost("/handovers/{handoverId:guid}/withdraw", async (Guid handoverId, HttpContext http, ICurrentUser current, IAccessService access, IHandoverService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.WithdrawAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), handoverId, ct))))
            .RequirePermission(write).WithName("withdrawHandover").WithTags(tag);

        return v1;
    }
}
