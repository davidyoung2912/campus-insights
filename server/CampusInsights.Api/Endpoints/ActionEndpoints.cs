using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Exceptions, actions and notifications. Reads need PORTFOLIO.READ and writes ACTIONS.WRITE; scope is applied in the store, so an exception, action or property outside the
/// caller's scope is a 404 that reveals nothing. Notifications belong to the caller alone, so any signed-in person may read and mark their own.
/// </summary>
public static class ActionEndpoints
{
    public static RouteGroupBuilder MapActionEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Exceptions & Actions";
        const string read = PermissionCodes.PortfolioRead;
        const string write = PermissionCodes.ActionsWrite;

        v1.MapGet("/actions/assignees", async (Guid propertyId, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAssigneesAsync(await current.LoadAsync(ct), propertyId, ct))))
            .RequirePermission(read).WithName("listActionAssignees").WithTags(tag);

        v1.MapGet("/actions/{actionId:guid}/comments", async (Guid actionId, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListCommentsAsync(await current.LoadAsync(ct), actionId, ct), DataStatuses.Illustrative)))
            .RequirePermission(read).WithName("listActionComments").WithTags(tag);

        v1.MapGet("/exceptions", async (Guid? regionId, Guid? propertyId, string? status, string? severity, int? pageSize, string? cursor, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListExceptionsAsync(await current.LoadAsync(ct), new ExceptionFilter(regionId, propertyId, status, severity), cursor, pageSize, ct), DataStatuses.Illustrative)))
            .RequirePermission(read).WithName("listExceptions").WithTags(tag);

        v1.MapGet("/exceptions/{exceptionId:guid}", async (Guid exceptionId, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetExceptionAsync(await current.LoadAsync(ct), exceptionId, ct), DataStatuses.Illustrative)))
            .RequirePermission(read).WithName("getException").WithTags(tag);

        v1.MapGet("/exceptions/{exceptionId:guid}/plan", async (Guid exceptionId, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetExceptionPlanAsync(await current.LoadAsync(ct), exceptionId, ct), DataStatuses.Illustrative)))
            .RequirePermission(read).WithName("getExceptionPlan").WithTags(tag);

        v1.MapPost("/exceptions", async (ExceptionCreateRequest body, HttpContext http, ICurrentUser current, IActionService svc, IIdempotencyGuard idem, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var created = await idem.RunAsync(user.Id, "createException", http.Request.Headers["Idempotency-Key"].FirstOrDefault(), () => svc.CreateExceptionAsync(user, body, ct));
            return Results.Created($"/api/v1/exceptions/{created.ExceptionId}", Envelope.Of(http, clock, created, DataStatuses.Illustrative));
        }).RequirePermission(write).WithName("createException").WithTags(tag);

        v1.MapPatch("/exceptions/{exceptionId:guid}", async (Guid exceptionId, ExceptionUpdateRequest body, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.UpdateExceptionAsync(await current.LoadAsync(ct), exceptionId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(write).WithName("updateException").WithTags(tag);

        v1.MapGet("/actions", async (Guid? propertyId, string? status, string? severity, bool? assignedToMe, int? pageSize, string? cursor, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListActionsAsync(await current.LoadAsync(ct), new ActionFilter(propertyId, status, severity, assignedToMe == true), cursor, pageSize, ct), DataStatuses.Illustrative)))
            .RequirePermission(read).WithName("listActions").WithTags(tag);

        v1.MapGet("/actions/summary", async (Guid? regionId, Guid? propertyId, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CountActionsAsync(await current.LoadAsync(ct), regionId, propertyId, ct), DataStatuses.Illustrative)))
            .RequirePermission(read).WithName("getActionSummary").WithTags(tag);

        v1.MapGet("/actions/calendar", async (HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct) =>
        {
            var mine = await svc.ListActionsAsync(await current.LoadAsync(ct), new ActionFilter(null, null, null, true), null, ActionService.MaxPageSize, ct);
            var entries = mine.Items.Where(a => a.DueDate is not null && !Lifecycle.ActionClosed(a.StatusCode)).Select(a => new CalendarEntry(a.ActionId, a.DueDate!.Value, $"{a.ActionCode} {a.Title}"));
            http.Response.Headers.CacheControl = "no-store";
            return Results.File(CalendarFile.Write(entries, clock.UtcNow), CalendarFile.ContentType, "my-actions.ics");
        }).RequirePermission(read).WithName("downloadActionCalendar").WithTags(tag);

        v1.MapGet("/actions/{actionId:guid}", async (Guid actionId, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetActionAsync(await current.LoadAsync(ct), actionId, ct), DataStatuses.Illustrative)))
            .RequirePermission(read).WithName("getAction").WithTags(tag);

        v1.MapPost("/actions", async (ActionCreateRequest body, HttpContext http, ICurrentUser current, IActionService svc, IIdempotencyGuard idem, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var created = await idem.RunAsync(user.Id, "createAction", http.Request.Headers["Idempotency-Key"].FirstOrDefault(), () => svc.CreateActionAsync(user, body, ct));
            return Results.Created($"/api/v1/actions/{created.ActionId}", Envelope.Of(http, clock, created, DataStatuses.Illustrative));
        }).RequirePermission(write).WithName("createAction").WithTags(tag);

        v1.MapPatch("/actions/{actionId:guid}", async (Guid actionId, ActionUpdateRequest body, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.UpdateActionAsync(await current.LoadAsync(ct), actionId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(write).WithName("updateAction").WithTags(tag);

        v1.MapPost("/actions/{actionId:guid}/comments", async (Guid actionId, ActionCommentRequest body, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct) =>
        {
            var comment = await svc.AddCommentAsync(await current.LoadAsync(ct), actionId, body, ct);
            return Results.Created($"/api/v1/actions/{actionId}", Envelope.Of(http, clock, comment, DataStatuses.Illustrative));
        }).RequirePermission(write).WithName("addActionComment").WithTags(tag);

        v1.MapGet("/notifications", async (bool? unreadOnly, int? pageSize, string? cursor, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListNotificationsAsync(await current.LoadAsync(ct), unreadOnly == true, cursor, pageSize, ct))))
            .RequirePermission().WithName("listNotifications").WithTags("Notifications");

        v1.MapPost("/notifications/{notificationId:guid}/read", async (Guid notificationId, HttpContext http, ICurrentUser current, IActionService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.MarkNotificationReadAsync(await current.LoadAsync(ct), notificationId, ct))))
            .RequirePermission().WithName("markNotificationRead").WithTags("Notifications");

        return v1;
    }
}
