using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Leasing prospect pages (LSG5). Every route needs <c>LEASING.USE</c> and none names a person: "me" is the token. A place is addressed by its public id. The report route stands in
/// for the simulated application system and works only on the caller's own application.
/// </summary>
public static class LeasingProspectEndpoints
{
    public static RouteGroupBuilder MapLeasingProspectEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";
        // LEASING.USE is held by every outside leasing account; a person's own saved places and application need the relationship too (LSG8).
        var own = v1.MapGroup("").AddEndpointFilter<LeasingOwnProspectFilter>();

        own.MapGet("/leasing/me/prospect", async (HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("getLeasingProspect");

        own.MapPost("/leasing/me/verification", async (StartVerificationRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StartVerificationAsync(await current.LoadAsync(ct), request ?? new StartVerificationRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("startLeasingVerification");

        own.MapPost("/leasing/me/verification/confirm", async (ConfirmVerificationRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ConfirmVerificationAsync(await current.LoadAsync(ct), request ?? new ConfirmVerificationRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("confirmLeasingVerification");

        own.MapPut("/leasing/me/contact", async (ContactChoicesRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SaveContactAsync(await current.LoadAsync(ct), request ?? new ContactChoicesRequest(null, null, false, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("saveLeasingContact");

        own.MapPut("/leasing/me/saved/{propertyId:guid}", async (Guid propertyId, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SavePlaceAsync(await current.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("saveLeasingPlace");

        own.MapDelete("/leasing/me/saved/{propertyId:guid}", async (Guid propertyId, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RemovePlaceAsync(await current.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("removeLeasingPlace");

        own.MapGet("/leasing/me/tours", async (HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ToursAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("listLeasingProspectTours");

        own.MapPut("/leasing/me/saved/{propertyId:guid}/note", async (Guid propertyId, SavedNoteRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.NotePlaceAsync(await current.LoadAsync(ct), propertyId, request ?? new SavedNoteRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("noteLeasingPlace");

        own.MapPut("/leasing/me/preferences", async (ProspectPreferencesRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SavePreferencesAsync(await current.LoadAsync(ct), request ?? new ProspectPreferencesRequest(false, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("saveLeasingPreferences");

        own.MapPost("/leasing/me/forget", async (HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ForgetAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("forgetLeasingDetails");

        own.MapPost("/leasing/me/application", async (ApplyRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ApplyAsync(await current.LoadAsync(ct), request ?? new ApplyRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("handOffLeasingApplication");

        own.MapPost("/leasing/me/application/{applicationId:guid}/report", async (Guid applicationId, SimulatedReportRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReportAsync(await current.LoadAsync(ct), applicationId, request ?? new SimulatedReportRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("reportLeasingApplication");
        return v1;
    }
}

/// <summary>Refuses a signed-in leasing account that holds no relationship of its own to a search or an application (a family supporter, a co-applicant). A group filter, so it runs before the permission filter, which still refuses every other audience.</summary>
public sealed class LeasingOwnProspectFilter(ICurrentUser current, IConstituentStore store, IClock clock) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var ct = context.HttpContext.RequestAborted;
        var user = await current.LoadAsync(ct);
        var rows = await store.ActiveAsync(user.Id, "leasing", clock.UtcNow, ct);
        if (!rows.Any(r => ConstituentCatalog.LeasingOwnProspect.Contains(r.RelationshipCode))) throw ApiException.Forbidden();
        return await next(context);
    }
}
