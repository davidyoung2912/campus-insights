using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Reviews (expansion batch 3: R4 to R7). Each review has its own read permission and each action its own, so they are checked in <see cref="ReviewService"/> rather than on the route.
/// </summary>
public static class ReviewEndpoints
{
    public static RouteGroupBuilder MapReviewEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Reviews";

        v1.MapGet("/reviews", async (HttpContext http, IReviewService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ListAsync(ct)))).RequirePermission().WithName("listReviews").WithTags(tag);
        v1.MapGet("/reviews/{reviewCode}", async (string reviewCode, Guid? propertyId, string? measure, HttpContext http, ICurrentUser cu, IReviewService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.GetAsync(await cu.LoadAsync(ct), reviewCode, propertyId, ct, measure), DataStatuses.Illustrative)))
            .RequirePermission().WithName("getReview").WithTags(tag);
        v1.MapPost("/reviews/{reviewCode}/actions/{actionCode}", async (string reviewCode, string actionCode, ReviewActionRequest body, HttpContext http, ICurrentUser cu, IReviewService s,
            IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ActAsync(await cu.LoadAsync(ct), reviewCode, actionCode, body, ct))))
            .RequirePermission().WithName("actOnReview").WithTags(tag);
        v1.MapPost("/reviews/{reviewCode}/actions/{actionCode}/bulk", async (string reviewCode, string actionCode, ReviewBulkRequest body, HttpContext http, ICurrentUser cu, IReviewService s,
            IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.BulkAsync(await cu.LoadAsync(ct), reviewCode, actionCode, body, ct))))
            .RequirePermission().WithName("actOnReviewRows").WithTags(tag);
        v1.MapGet("/reviews/{reviewCode}/rows/{rowRef}/detail", async (string reviewCode, string rowRef, Guid? propertyId, HttpContext http, ICurrentUser cu, IReviewService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DetailAsync(await cu.LoadAsync(ct), reviewCode, rowRef, propertyId, ct), DataStatuses.Illustrative)))
            .RequirePermission().WithName("getReviewRowDetail").WithTags(tag);
        v1.MapPost("/reviews/{reviewCode}/records/{recordId:guid}/lines", async (string reviewCode, Guid recordId, ReviewLineRequest body, HttpContext http, ICurrentUser cu, IReviewService s,
            IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AddLineAsync(await cu.LoadAsync(ct), reviewCode, recordId, body, ct))))
            .RequirePermission().WithName("addReviewRecordLine").WithTags(tag);
        v1.MapDelete("/reviews/{reviewCode}/records/{recordId:guid}/lines/{lineId:guid}", async (string reviewCode, Guid recordId, Guid lineId, HttpContext http, ICurrentUser cu, IReviewService s,
            IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.RemoveLineAsync(await cu.LoadAsync(ct), reviewCode, recordId, lineId, ct))))
            .RequirePermission().WithName("removeReviewRecordLine").WithTags(tag);
        v1.MapPost("/reviews/{reviewCode}/records/{recordId:guid}/evidence", async (string reviewCode, Guid recordId, ReviewEvidenceRequest body, HttpContext http, ICurrentUser cu, IReviewService s,
            IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AddEvidenceAsync(await cu.LoadAsync(ct), reviewCode, recordId, body, ct))))
            .RequirePermission().WithName("addReviewRecordEvidence").WithTags(tag);
        v1.MapGet("/reviews/{reviewCode}/workbook", async (string reviewCode, Guid? propertyId, string? measure, HttpContext http, ICurrentUser cu, IReviewService s, IAuditLog audit, CancellationToken ct) =>
        {
            var user = await cu.LoadAsync(ct);
            // Built by the same service as the page, so the file never holds more than the caller can see there.
            var review = await s.GetAsync(user, reviewCode, propertyId, ct, measure);
            var bytes = XlsxWriter.Write(ReviewWorkbook.Sheets(review));
            await audit.WriteAsync(user.ExternalSubject, "EXPORT_DOWNLOADED", "EXPORT", null, AuditOutcome.Success, new { review = reviewCode, rows = review.Lists.Sum(l => l.Rows.Count) }, ct);
            http.Response.Headers.CacheControl = "no-store";
            return Results.File(bytes, XlsxWriter.ContentType, $"{review.ReviewCode}-review-{review.AsOfDate:yyyy-MM-dd}.xlsx");
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("downloadReviewWorkbook").WithTags(tag);
        return v1;
    }
}
