using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Family authorized payer record, history, autopay, reminders and cases (FAM10). Every route needs <c>FAMILY.USE</c> and none names a person: "me" is the token, and the optional
/// relationship id (a public id) picks one of several. Only the person's own payer relationship reaches them.
/// </summary>
public static class FamilyPayerEndpoints
{
    public static RouteGroupBuilder MapFamilyPayerEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Family";

        v1.MapGet("/family/payer/authority", async (HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AuthorityAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyPayerAuthority");

        v1.MapGet("/family/payer/payments", async (HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PaymentsAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyPayments");

        v1.MapGet("/family/payer/payments/export", async (ICurrentUser current, IFamilyPayerService svc, Guid? relationshipId, CancellationToken ct) =>
            {
                var file = await svc.ExportAsync(await current.LoadAsync(ct), relationshipId, ct);
                return Results.File(file.Bytes, "text/csv; charset=utf-8", file.FileName);
            })
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("exportFamilyPayments");

        v1.MapGet("/family/payer/autopay", async (HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AutopayAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyAutopay");

        v1.MapPut("/family/payer/autopay", async (SetFamilyAutopayRequest? request, HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetAutopayAsync(await current.LoadAsync(ct), relationshipId, request ?? new SetFamilyAutopayRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("setFamilyAutopay");

        v1.MapPost("/family/payer/autopay/end", async (HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.EndAutopayAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("endFamilyAutopay");

        v1.MapGet("/family/payer/reminders", async (HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RemindersAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyPayerReminders");

        v1.MapPut("/family/payer/reminders/{category}", async (string category, FamilyContactChangeRequest? request, HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetReminderAsync(await current.LoadAsync(ct), relationshipId, category, request ?? new FamilyContactChangeRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("setFamilyPayerReminder");

        v1.MapGet("/family/payer/cases", async (HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CasesAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyPayerCases");

        v1.MapPost("/family/payer/cases", async (CreateFamilyPayerCaseRequest? request, HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), relationshipId, request ?? new CreateFamilyPayerCaseRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("askFamilyPayerCase");

        v1.MapGet("/family/payer/answers", async (HttpContext http, ICurrentUser current, IFamilyPayerService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AnswersAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyBillingAnswers");
        return v1;
    }
}
