using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Phase 27 C5: a recommendation for a measure. Read-only: nothing is stored and nothing is created. A measure with no playbook family is a 422; a property out of scope is a 404.
/// </summary>
public static partial class RecommendationEndpoints
{
    [GeneratedRegex("^[A-Z]{2,4}-[0-9]{3}$")]
    private static partial Regex CodePattern();

    public static RouteGroupBuilder MapRecommendationEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/recommendations", async (string metricCode, Guid? propertyId, DateOnly? asOfDate, HttpContext http, ICurrentUser current, IAccessService access, IRecommendationService svc, IChartLoopCounter loop, IClock clock, CancellationToken ct) =>
        {
            if (!CodePattern().IsMatch(metricCode)) throw ApiException.Invalid("metricCode must look like LEA-012.");
            var u = await current.LoadAsync(ct);
            var data = await svc.ForMetricAsync(u.Id, await access.PermissionsAsync(ct), metricCode, propertyId, asOfDate ?? clock.Today, ct)
                ?? throw ApiException.Invalid("No playbook answers that measure yet.");
            if (data.Steps.Count > 0) await loop.CountAsync(ChartLoopEvents.Shown, "", ct);
            return Results.Ok(Envelope.Of(http, clock, data));
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getRecommendations").WithTags("Recommendations");

        return v1;
    }
}
