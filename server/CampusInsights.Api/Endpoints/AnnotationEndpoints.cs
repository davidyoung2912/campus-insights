using CampusInsights.Api.Domain;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Annotations and search (Phase 16 part E). Any signed-in person reads and writes the notes they can see (the service and SQL apply scope); a note on a metric or month alone needs
/// <c>PORTFOLIO.READ</c>. Search returns only what the caller's permissions and scope reach.
/// </summary>
public static class AnnotationEndpoints
{
    private const string Tag = "Annotations & Search";

    public static RouteGroupBuilder MapAnnotationEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/annotations", async (Guid? propertyId, string? metricCode, DateOnly? periodMonthStartDate, Guid? reportId, HttpContext http, ICurrentUser current, IAccessService access, IAnnotationService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), new AnnotationFilter(propertyId, metricCode, periodMonthStartDate, reportId), ct))))
            .RequirePermission().WithName("listAnnotations").WithTags(Tag);

        v1.MapPost("/annotations", async (AnnotationCreateRequest body, HttpContext http, ICurrentUser current, IAccessService access, IAnnotationService svc, IClock clock, CancellationToken ct) =>
        {
            var created = await svc.CreateAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct);
            return Results.Created($"/api/v1/annotations/{created.AnnotationId}", Envelope.Of(http, clock, created));
        }).RequirePermission().WithName("createAnnotation").WithTags(Tag);

        v1.MapDelete("/annotations/{annotationId:guid}", async (Guid annotationId, ICurrentUser current, IAccessService access, IAnnotationService svc, CancellationToken ct) =>
        {
            await svc.RemoveAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), annotationId, ct);
            return Results.NoContent();
        }).RequirePermission().WithName("removeAnnotation").WithTags(Tag);

        v1.MapGet("/search", async (string? q, HttpContext http, ICurrentUser current, IAccessService access, IAnnotationService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SearchAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), q, ct))))
            .RequirePermission().WithName("searchAcrossDomains").WithTags(Tag);

        return v1;
    }
}
