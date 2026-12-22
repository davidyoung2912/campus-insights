using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Family sharing (LSG12). The prospect's <c>/leasing/me/shares*</c> routes need the same relationship as their other pages (<see cref="LeasingOwnProspectFilter"/>); the supporter's
/// <c>/leasing/support*</c> routes need a <c>SUPPORTER</c> relationship. All need <c>LEASING.USE</c>; none names a person: "me" is the token and a share is addressed by its public id.
/// </summary>
public static class LeasingSupportEndpoints
{
    public static RouteGroupBuilder MapLeasingSupportEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";
        var own = v1.MapGroup("").AddEndpointFilter<LeasingOwnProspectFilter>();

        own.MapGet("/leasing/me/shares", async (HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SharesAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("listLeasingShares");

        own.MapPost("/leasing/me/shares", async (CreateShareRequest? request, HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CreateShareAsync(await current.LoadAsync(ct), request ?? new CreateShareRequest(null, null, null, false, false, null, null, false), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("createLeasingShare");

        own.MapPut("/leasing/me/shares/{shareId:guid}/notes", async (Guid shareId, ShareNotesRequest? request, HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.NotesAsync(await current.LoadAsync(ct), shareId, request ?? new ShareNotesRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("saveLeasingShareNotes");

        own.MapPost("/leasing/me/shares/{shareId:guid}/revoke", async (Guid shareId, HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RevokeAsync(await current.LoadAsync(ct), shareId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("revokeLeasingShare");

        own.MapPost("/leasing/me/shares/revoke-all", async (HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RevokeAllAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("revokeAllLeasingShares");

        own.MapPost("/leasing/me/shares/{shareId:guid}/family", async (Guid shareId, FamilyConfirmRequest? request, HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ConfirmFamilyAsync(await current.LoadAsync(ct), shareId, request ?? new FamilyConfirmRequest(false), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("confirmLeasingFamily");

        var support = v1.MapGroup("").AddEndpointFilter<LeasingSupporterFilter>();

        support.MapGet("/leasing/support", async (HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.HomeAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("getLeasingSupport");

        support.MapPut("/leasing/support/shares/{shareId:guid}/party", async (Guid shareId, SupporterPartyRequest? request, HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PartyAsync(await current.LoadAsync(ct), shareId, request ?? new SupporterPartyRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("saveLeasingSupporterParty");

        support.MapPost("/leasing/support/callbacks", async (CallbackRequest? request, HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CallbackAsync(await current.LoadAsync(ct), request ?? new CallbackRequest(null, null, null, null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("askLeasingCallback");

        support.MapPut("/leasing/support/preferences", async (SupporterPreferencesRequest? request, HttpContext http, ICurrentUser current, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PreferencesAsync(await current.LoadAsync(ct), request ?? new SupporterPreferencesRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("saveLeasingSupporterPreferences");

        support.MapGet("/leasing/support/properties/{propertyId:guid}", async (Guid propertyId, HttpContext http, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PropertyAsync(propertyId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("getLeasingSupportProperty");

        support.MapGet("/leasing/support/properties/{propertyId:guid}/costs", async (Guid propertyId, string? planCode, int? months, bool? parking, bool? pet, HttpContext http, ILeasingSupportService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CostsAsync(propertyId, planCode, months, parking ?? false, pet ?? false, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("estimateLeasingCosts");
        return v1;
    }
}

/// <summary>Only a family supporter has these pages: a prospect, a co-applicant and every other relationship are refused.</summary>
public sealed class LeasingSupporterFilter(ICurrentUser current, IConstituentStore store, IClock clock) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var ct = context.HttpContext.RequestAborted;
        var user = await current.LoadAsync(ct);
        var rows = await store.ActiveAsync(user.Id, "leasing", clock.UtcNow, ct);
        if (!rows.Any(r => r.RelationshipCode == "SUPPORTER")) throw ApiException.Forbidden();
        return await next(context);
    }
}
