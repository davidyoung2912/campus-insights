using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Predictions with a track record (industry expansion V7c). A prediction the person may not read is absent; property scope applies to its history and its test.</summary>
public static class PredictionEndpoints
{
    public static RouteGroupBuilder MapPredictionEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/predictions", async (HttpContext http, ICurrentUser cu, IAccessService access, IPredictionReader predictions, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await predictions.ListAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getPredictions").WithTags("Predictions");

        return v1;
    }
}
