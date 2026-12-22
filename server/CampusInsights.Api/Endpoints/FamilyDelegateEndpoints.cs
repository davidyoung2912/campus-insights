using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The move-in delegate's pages and the emergency contact's Contacts pages (FAM8), with the resident's and the front desk's side of a pickup. No route names a person.
/// </summary>
public static class FamilyDelegateEndpoints
{
    public static RouteGroupBuilder MapFamilyDelegateEndpoints(this RouteGroupBuilder v1)
    {
        const string living = "Campus Living", family = "Campus Family";

        v1.MapGet("/family/delegate/arrival", async (Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ArrivalAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyDelegateArrival");

        v1.MapGet("/family/delegate/tasks", async (Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.TasksAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyDelegateTasks");

        v1.MapPost("/family/delegate/tasks/{taskId:guid}/done", async (Guid taskId, Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CompleteAsync(await current.LoadAsync(ct), relationshipId, taskId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("completeFamilyDelegateTask");

        v1.MapGet("/family/delegate/pickups", async (Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PickupsAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyDelegatePickups");

        v1.MapGet("/family/delegate/status", async (Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StatusAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyDelegateStatus");

        v1.MapGet("/family/delegate/delay", async (Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DelayAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyDelegateDelay");

        v1.MapPost("/family/delegate/delay", async (ReportFamilyDelayRequest? request, Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReportDelayAsync(await current.LoadAsync(ct), relationshipId, request ?? new ReportFamilyDelayRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("reportFamilyDelegateDelay");

        v1.MapPost("/family/delegate/delay/withdraw", async (Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WithdrawDelayAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("withdrawFamilyDelegateDelay");

        v1.MapGet("/family/delegate/receipt", async (Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReceiptAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyDelegateReceipt");

        v1.MapGet("/family/contacts/verification", async (Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.VerificationAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyContactVerification");

        v1.MapPost("/family/contacts/verification/start", async (StartFamilyVerificationRequest? request, Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StartVerificationAsync(await current.LoadAsync(ct), relationshipId, request ?? new StartFamilyVerificationRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("startFamilyContactVerification");

        v1.MapPost("/family/contacts/verification/confirm", async (ConfirmFamilyVerificationRequest? request, Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ConfirmVerificationAsync(await current.LoadAsync(ct), relationshipId, request ?? new ConfirmFamilyVerificationRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("confirmFamilyContactVerification");

        v1.MapGet("/family/contacts/notices", async (Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.NoticesAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyContactNotices");

        v1.MapPut("/family/contacts/notices/{category}", async (string category, FamilyContactChangeRequest? request, Guid? relationshipId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetNoticeAsync(await current.LoadAsync(ct), relationshipId, category, request ?? new FamilyContactChangeRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("setFamilyContactNotice");

        v1.MapGet("/living/family/delegates", async (HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ResidentAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("getLivingFamilyDelegates");

        v1.MapPost("/living/family/{relationshipId:guid}/pickups", async (Guid relationshipId, NameFamilyPickupRequest? request, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.NamePickupAsync(await current.LoadAsync(ct), relationshipId, request ?? new NameFamilyPickupRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("nameLivingFamilyPickup");

        v1.MapPost("/living/family/pickups/{pickupId:guid}/withdraw", async (Guid pickupId, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WithdrawPickupAsync(await current.LoadAsync(ct), pickupId, ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("withdrawLivingFamilyPickup");

        v1.MapGet("/living/team/desk/delegate-pickups", async (HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DeskPickupsAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingDeskUse).WithName("getDeskDelegatePickups");

        v1.MapPost("/living/team/desk/delegate-pickups/release", async (ReleaseDelegatePickupRequest? request, HttpContext http, ICurrentUser current, IFamilyDelegateService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReleaseAsync(await current.LoadAsync(ct), request ?? new ReleaseDelegatePickupRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingDeskUse).WithName("releaseDeskDelegatePickup");
        return v1;
    }
}
