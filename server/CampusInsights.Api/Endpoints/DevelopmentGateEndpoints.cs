using CampusInsights.Api.Domain;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Underwriting-versus-actual comparison and stage gates for capital projects (Phase 16 part E6). Same permissions and project grants as the other development endpoints; deciding a gate also needs
/// <c>REPORTS.APPROVE</c>.
/// </summary>
public static class DevelopmentGateEndpoints
{
    private static readonly string[] Read = [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead];
    private static readonly string[] Decide = [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead, PermissionCodes.ReportsApprove];
    private const string Tag = "Development Analytics";

    public static RouteGroupBuilder MapDevelopmentGateEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/development/comparison", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IDevelopmentService svc, IDevelopmentGateStore benefits, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await DevelopmentEndpoints.LoadAsync(q, current, svc, clock, ct);
            var u = await current.LoadAsync(ct);
            var facts = await benefits.BenefitsAsync(u.Id, clock.UtcNow, asOf, ct);
            var rows = DevelopmentComparison.Compare(r.Projects, facts).Select(c => new ComparisonRowData(c.Result.Project.ProjectId, c.Result.Project.ProjectCode, c.Result.Project.ProjectName,
                string.IsNullOrEmpty(c.Result.Project.PropertyName) ? null : c.Result.Project.PropertyName, c.Result.Project.StatusCode, c.IsComplete, c.Result.Project.CurrencyCode, c.Result.Project.ApprovedBudget,
                c.Result.Project.SpentCost, c.Result.ForecastAtCompletion, c.Result.CostVariance, c.Result.CostVarianceRatio, c.Result.Project.BaselineEnd, c.ForecastFinish, c.FinishSlipDays,
                c.Benefit?.BaselineAnnualNoi, c.Benefit?.MeasuredAnnualNoi, c.NoiChangeRatio, c.Benefit?.MeasuredThrough)).ToList();
            var data = new DevelopmentComparisonData(rows, "Each project against its own underwriting: approved budget, baseline finish date and baseline NOI. Forecast at completion is spent plus approved commitments, so it is a floor. A project with no benefit measurement has no NOI change. Amounts are never added across projects or currencies.");
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, rows.Count > 0, asOf, filter);
        }).RequirePermission(Read).WithName("getDevelopmentComparison").WithTags(Tag);

        v1.MapGet("/development/projects/{projectId:guid}/gates", async (Guid projectId, HttpContext http, ICurrentUser cu, IDevelopmentGateService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.GatesAsync(await cu.LoadAsync(ct), projectId, ct)))).RequirePermission(Read).WithName("listProjectGates").WithTags(Tag);
        v1.MapPost("/development/projects/{projectId:guid}/gates", async (Guid projectId, GateRequestRequest body, HttpContext http, ICurrentUser cu, IDevelopmentGateService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.RequestAsync(await cu.LoadAsync(ct), projectId, body, ct)))).RequirePermission(Read).WithName("requestProjectGate").WithTags(Tag);
        v1.MapPost("/development/projects/{projectId:guid}/gates/{gateId:guid}/evidence", async (Guid projectId, Guid gateId, GateEvidenceRequest body, HttpContext http, ICurrentUser cu, IDevelopmentGateService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AddEvidenceAsync(await cu.LoadAsync(ct), projectId, gateId, body, ct)))).RequirePermission(Read).WithName("addProjectGateEvidence").WithTags(Tag);
        v1.MapPost("/development/projects/{projectId:guid}/gates/{gateId:guid}/approve", async (Guid projectId, Guid gateId, GateDecisionRequest body, HttpContext http, ICurrentUser cu, IDevelopmentGateService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DecideAsync(await cu.LoadAsync(ct), projectId, gateId, true, body, ct)))).RequirePermission(Decide).WithName("approveProjectGate").WithTags(Tag);
        v1.MapPost("/development/projects/{projectId:guid}/gates/{gateId:guid}/reject", async (Guid projectId, Guid gateId, GateDecisionRequest body, HttpContext http, ICurrentUser cu, IDevelopmentGateService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DecideAsync(await cu.LoadAsync(ct), projectId, gateId, false, body, ct)))).RequirePermission(Decide).WithName("rejectProjectGate").WithTags(Tag);
        return v1;
    }
}
