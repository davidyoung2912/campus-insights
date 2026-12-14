using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Endpoints;

/// <summary>Phase 27 C7: the chart-to-action loop in counts (design section 15), for data administrators.</summary>
public static class ChartLoopEndpoints
{
    public static RouteGroupBuilder MapChartLoopEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/ops/chart-loop", async (int? days, HttpContext http, IChartLoopStore store, IClock clock, CancellationToken ct) =>
        {
            var span = Math.Clamp(days ?? ChartLoopReportRules.DefaultDays, 1, 365);
            var since = DateOnly.FromDateTime(clock.UtcNow).AddDays(-span);
            var report = ChartLoopReportRules.Build(await store.CountsAsync(since, ct), await store.AverageDaysToRecoveryAsync(since, ct));
            return Results.Ok(Envelope.Of(http, clock, ChartLoopMapper.Map(span, since, report), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.AdminData).WithName("getChartLoop").WithTags("Administration & Data Operations");

        return v1;
    }
}
