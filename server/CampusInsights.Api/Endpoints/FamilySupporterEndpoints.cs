using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The family supporter's pages (FAM7), all under <c>/family/supporter</c> and <c>FAMILY.USE</c>. No route names a person.</summary>
public static class FamilySupporterEndpoints
{
    public static RouteGroupBuilder MapFamilySupporterEndpoints(this RouteGroupBuilder v1)
    {
        const string family = "Campus Family";

        v1.MapGet("/family/supporter/progress", async (HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ProgressAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilySupporterProgress");

        v1.MapGet("/family/supporter/arrival", async (HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ArrivalAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilySupporterArrival");

        v1.MapGet("/family/supporter/tasks", async (HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.TasksAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilySupporterTasks");

        v1.MapPost("/family/supporter/tasks/{taskId:guid}/acknowledge", async (Guid taskId, HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeAsync(await current.LoadAsync(ct), relationshipId, taskId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("acknowledgeFamilySupporterTask");

        v1.MapPost("/family/supporter/tasks/{taskId:guid}/done", async (Guid taskId, HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CompleteAsync(await current.LoadAsync(ct), relationshipId, taskId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("completeFamilySupporterTask");

        v1.MapGet("/family/supporter/contact", async (HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ContactAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilySupporterContact");

        v1.MapPut("/family/supporter/contact/{category}", async (string category, FamilyContactChangeRequest? request, HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetContactAsync(await current.LoadAsync(ct), relationshipId, category, request ?? new FamilyContactChangeRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("setFamilySupporterContact");

        v1.MapGet("/family/supporter/cases", async (HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CasesAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilySupporterCases");

        v1.MapPost("/family/supporter/cases", async (CreateFamilyCaseRequest? request, HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), relationshipId, request ?? new CreateFamilyCaseRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("createFamilySupporterCase");

        v1.MapGet("/family/supporter/answers", async (HttpContext http, ICurrentUser current, IFamilySupporterService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AnswersAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilySupporterAnswers");
        return v1;
    }
}
