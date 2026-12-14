using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>The reads the two evaluators need, kept apart from the rule logic so the logic is pure and the reads are one place (Dapper, hand-written SQL).</summary>
public interface IRuleSourceReader
{
    /// <summary>Applications in one of the stages, not in an excluded status, with the time each entered its current stage; one application when a code is given.</summary>
    Task<IReadOnlyList<ApplicationStageRow>> OpenApplicationsAsync(string? applicationCode, IReadOnlyList<string> stages, IReadOnlyList<string> excludedStatuses, CancellationToken ct);
    /// <summary>Work orders of the given priorities and statuses with the day each opened; one work order when a public id is given.</summary>
    Task<IReadOnlyList<OpenWorkOrderRow>> OpenWorkOrdersAsync(Guid? publicId, IReadOnlyList<string> priorities, IReadOnlyList<string> statuses, CancellationToken ct);
}

/// <summary>LEAS-001 (see <see cref="StageAging"/>).</summary>
public sealed class StageAgingEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "LEAS001_STAGE_AGING";
    public string EvaluatorCode => Code;
    public string EntityType => StageAgingParameters.EntityType;
    public string MetricCode => StageAgingParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.LeasingRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = StageAgingParameters.Parse(request.Rule.ParametersJson);
        var rows = await reader.OpenApplicationsAsync(request.EntityKey, p.StageSlaHours.Keys.ToList(), p.ClosedStatuses, ct);
        return StageAging.Observe(rows, p, request.NowUtc);
    }
}

/// <summary>OPS-001 (see <see cref="WorkOrderAging"/>).</summary>
public sealed class WorkOrderAgingEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "OPS001_CRITICAL_WORK_ORDER";
    public string EvaluatorCode => Code;
    public string EntityType => WorkOrderAgingParameters.EntityType;
    public string MetricCode => WorkOrderAgingParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.OperationsRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = WorkOrderAgingParameters.Parse(request.Rule.ParametersJson);
        Guid? id = request.EntityKey is { } k && Guid.TryParse(k, out var g) ? g : null;
        if (request.EntityKey is not null && id is null) return []; // a key that is not a public id names no work order
        var rows = await reader.OpenWorkOrdersAsync(id, p.Priorities, p.OpenStatuses, ct);
        return WorkOrderAging.Observe(rows, p, request.Today);
    }
}
