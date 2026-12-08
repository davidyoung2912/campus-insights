using System.Text;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>R8: working together and the export studio.</summary>
public static class TeamworkEndpoints
{
    private const string Tag = "Teamwork";

    public static RouteGroupBuilder MapTeamworkEndpoints(this RouteGroupBuilder v1)
    {
        const string portfolio = PermissionCodes.PortfolioRead;

        async Task<IResult> Reply<T>(HttpContext http, ICurrentUser current, IClock clock, Func<UserRecord, Task<T>> run, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await run(await current.LoadAsync(ct)), DataStatuses.Illustrative));

        v1.MapGet("/annotations/{annotationId:guid}/thread", (Guid annotationId, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.ThreadAsync(u, annotationId, ct), ct)).RequirePermission().WithName("getNoteThread").WithTags(Tag);
        v1.MapPost("/annotations/{annotationId:guid}/replies", (Guid annotationId, NoteReplyRequest body, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.ReplyAsync(u, annotationId, body, ct), ct)).RequirePermission().WithName("replyToNote").WithTags(Tag);
        v1.MapPut("/annotations/{annotationId:guid}/resolved", (Guid annotationId, NoteResolveRequest body, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.ResolveAsync(u, annotationId, body.Resolved, ct), ct)).RequirePermission().WithName("resolveNote").WithTags(Tag);

        v1.MapGet("/saved-views/{viewId:guid}/shares", (Guid viewId, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SharesAsync(u, viewId, ct), ct)).RequirePermission(portfolio).WithName("getSavedViewShares").WithTags(Tag);
        v1.MapPut("/saved-views/{viewId:guid}/shares", (Guid viewId, ViewShareData body, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.ShareViewAsync(u, viewId, body, ct), ct)).RequirePermission(portfolio).WithName("setSavedViewShares").WithTags(Tag);

        v1.MapGet("/page-collections", (HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.CollectionsAsync(u, ct), ct)).RequirePermission().WithName("listCollections").WithTags(Tag);
        v1.MapPost("/page-collections", (CollectionRequest body, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.CreateCollectionAsync(u, body, ct), ct)).RequirePermission().WithName("createCollection").WithTags(Tag);
        v1.MapPost("/page-collections/{collectionId:guid}/items", (Guid collectionId, CollectionItemRequest body, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.AddItemAsync(u, collectionId, body, ct), ct)).RequirePermission().WithName("addCollectionItem").WithTags(Tag);
        v1.MapDelete("/page-collections/{collectionId:guid}/items/{itemId:guid}", (Guid collectionId, Guid itemId, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.RemoveItemAsync(u, collectionId, itemId, ct), ct)).RequirePermission().WithName("removeCollectionItem").WithTags(Tag);
        v1.MapDelete("/page-collections/{collectionId:guid}", (Guid collectionId, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.RemoveCollectionAsync(u, collectionId, ct), ct)).RequirePermission().WithName("removeCollection").WithTags(Tag);

        v1.MapGet("/decisions", (Guid? propertyId, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.DecisionsAsync(u, propertyId, ct), ct)).RequirePermission(portfolio).WithName("listDecisions").WithTags(Tag);
        v1.MapPost("/decisions", (RecordDecisionRequest body, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.DecideAsync(u, body, ct), ct)).RequirePermission(portfolio).WithName("recordDecision").WithTags(Tag);
        v1.MapGet("/meeting-packs/{packId:guid}/minutes", async (Guid packId, DateOnly? date, HttpContext http, ICurrentUser cu, ITeamworkService s, CancellationToken ct) =>
        {
            var text = await s.MinutesAsync(await cu.LoadAsync(ct), packId, date, ct);
            http.Response.Headers.CacheControl = "no-store";
            return Results.File(Encoding.UTF8.GetBytes(text), "text/plain; charset=utf-8", "minutes.txt");
        }).RequirePermission(portfolio).WithName("downloadMinutes").WithTags(Tag);

        v1.MapGet("/follows", (HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.FollowsAsync(u, ct), ct)).RequirePermission(portfolio).WithName("listFollows").WithTags(Tag);
        v1.MapPost("/follows", (FollowRequest body, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.FollowAsync(u, body, ct), ct)).RequirePermission(portfolio).WithName("follow").WithTags(Tag);
        v1.MapDelete("/follows/{followId:guid}", (Guid followId, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.UnfollowAsync(u, followId, ct), ct)).RequirePermission(portfolio).WithName("unfollow").WithTags(Tag);

        v1.MapGet("/me/since", (DateTime? sinceUtc, HttpContext http, ICurrentUser cu, ITeamworkService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SinceAsync(u, sinceUtc, ct), ct)).RequirePermission(portfolio).WithName("getSinceLastVisit").WithTags(Tag);

        v1.MapGet("/exports/actions", async (Guid? propertyId, string? initiativeCode, bool? assignedToMe, string? format, HttpContext http, ICurrentUser cu, IStudioService s, IAuditLog audit, CancellationToken ct) =>
        {
            var user = await cu.LoadAsync(ct);
            var file = await s.ActionRegisterAsync(user, propertyId, initiativeCode, assignedToMe ?? false, (format ?? ExportFormats.Csv).ToUpperInvariant(), ct);
            await audit.WriteAsync(user.ExternalSubject, "EXPORT_DOWNLOADED", "EXPORT", null, AuditOutcome.Success, new { dashboard = "actions", rows = file.Rows }, ct);
            http.Response.Headers.CacheControl = "no-store";
            return Results.File(file.Bytes, file.ContentType, file.FileName);
        }).RequirePermission(PermissionCodes.ReportsExport, portfolio).WithName("downloadActionRegister").WithTags(Tag);

        v1.MapGet("/calendar/dates", async (HttpContext http, ICurrentUser cu, IStudioService s, CancellationToken ct) =>
        {
            var bytes = await s.DatesAsync(await cu.LoadAsync(ct), ct);
            http.Response.Headers.CacheControl = "no-store";
            return Results.File(bytes, CalendarFile.ContentType, "campus-insights-dates.ics");
        }).RequirePermission().WithName("downloadDatesCalendar").WithTags(Tag);

        v1.MapGet("/reports/builder/catalogue", async (HttpContext http, IStudioService s, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await s.CatalogueAsync(ct), DataStatuses.Illustrative))).RequirePermission(portfolio).WithName("getReportBuilderCatalogue").WithTags(Tag);
        v1.MapGet("/reports/builder", (string? measures, string? groupBy, string? compare, HttpContext http, ICurrentUser cu, IAccessService access, IStudioService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, async u => await s.BuildAsync(u, await access.PermissionsAsync(ct), measures, groupBy, compare, ct), ct)).RequirePermission(portfolio).WithName("buildReport").WithTags(Tag);
        v1.MapGet("/exports/builder", async (string? measures, string? groupBy, string? compare, string? format, HttpContext http, ICurrentUser cu, IAccessService access, IStudioService s, IAuditLog audit, CancellationToken ct) =>
        {
            var user = await cu.LoadAsync(ct);
            var kind = (format ?? ExportFormats.Csv).ToUpperInvariant();
            if (kind is not (ExportFormats.Csv or ExportFormats.Xlsx)) throw ApiException.Invalid("This report is CSV or XLSX.");
            var report = await s.BuildAsync(user, await access.PermissionsAsync(ct), measures, groupBy, compare, ct);
            var headers = new[] { "Name" }.Concat(report.Columns.Select(c => c.Label)).ToList();
            var rows = report.Rows.Select(r => (IReadOnlyList<object?>)new object?[] { r.Name }.Concat(report.Columns.Select(c => (object?)r.Values.GetValueOrDefault(c.Key))).ToList()).ToList();
            string[] notes = ["Synthetic demonstration data.", report.Basis, $"As of {report.AsOfDate:yyyy-MM-dd}. Percentages are ratios (0.9 is 90%)."];
            await audit.WriteAsync(user.ExternalSubject, "EXPORT_DOWNLOADED", "EXPORT", null, AuditOutcome.Success, new { dashboard = "builder", rows = rows.Count }, ct);
            http.Response.Headers.CacheControl = "no-store";
            return kind == ExportFormats.Xlsx
                ? Results.File(XlsxWriter.Write("Report", notes, headers, rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "report.xlsx")
                : Results.File(Encoding.UTF8.GetBytes(CsvWriter.Write(notes, headers, rows)), "text/csv; charset=utf-8", "report.csv");
        }).RequirePermission(PermissionCodes.ReportsExport, portfolio).WithName("downloadBuiltReport").WithTags(Tag);

        return v1;
    }
}
