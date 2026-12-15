using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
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

        v1.MapGet("/leasing/me/prospect", async (HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("getLeasingProspect");

        v1.MapPost("/leasing/me/verification", async (StartVerificationRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StartVerificationAsync(await current.LoadAsync(ct), request ?? new StartVerificationRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("startLeasingVerification");

        v1.MapPost("/leasing/me/verification/confirm", async (ConfirmVerificationRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ConfirmVerificationAsync(await current.LoadAsync(ct), request ?? new ConfirmVerificationRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("confirmLeasingVerification");

        v1.MapPut("/leasing/me/contact", async (ContactChoicesRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SaveContactAsync(await current.LoadAsync(ct), request ?? new ContactChoicesRequest(null, null, false, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("saveLeasingContact");

        v1.MapPut("/leasing/me/saved/{propertyId:guid}", async (Guid propertyId, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SavePlaceAsync(await current.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("saveLeasingPlace");

        v1.MapDelete("/leasing/me/saved/{propertyId:guid}", async (Guid propertyId, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RemovePlaceAsync(await current.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("removeLeasingPlace");

        v1.MapPost("/leasing/me/application", async (ApplyRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ApplyAsync(await current.LoadAsync(ct), request ?? new ApplyRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("handOffLeasingApplication");

        v1.MapPost("/leasing/me/application/{applicationId:guid}/report", async (Guid applicationId, SimulatedReportRequest? request, HttpContext http, ICurrentUser current, ILeasingProspectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReportAsync(await current.LoadAsync(ct), applicationId, request ?? new SimulatedReportRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("reportLeasingApplication");
        return v1;
    }
}
