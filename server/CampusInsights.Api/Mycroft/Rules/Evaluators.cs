using CampusInsights.Api.Auth;
using CampusInsights.Api.Mycroft.Capture;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>The reads the two evaluators need, kept apart from the rule logic so the logic is pure and the reads are one place (Dapper, hand-written SQL).</summary>
public interface IRuleSourceReader
{
    /// <summary>Applications in one of the stages, not in an excluded status, with the time each entered its current stage; one application when a code is given.</summary>
    Task<IReadOnlyList<ApplicationStageRow>> OpenApplicationsAsync(string? applicationCode, IReadOnlyList<string> stages, IReadOnlyList<string> excludedStatuses, CancellationToken ct);
    /// <summary>Work orders of the given priorities and statuses with the day each opened; one work order when a public id is given.</summary>
    Task<IReadOnlyList<OpenWorkOrderRow>> OpenWorkOrdersAsync(Guid? publicId, IReadOnlyList<string> priorities, IReadOnlyList<string> statuses, CancellationToken ct);
    /// <summary>Each property's newest pace snapshots (up to <paramref name="maxRank"/>) of its current term on or before the date, with last year's snapshot at the same point (M6, LEAS-004).</summary>
    Task<IReadOnlyList<PaceSnapshotRow>> PaceSnapshotsAsync(DateOnly today, int maxRank, CancellationToken ct);
    /// <summary>Each property's funnel counts for the last cohort period ending on the date (the dashboards' own function), active properties only (Phase 27 C8a, LEAS-008 and LEAS-009).</summary>
    Task<IReadOnlyList<StageFunnelRow>> StageFunnelAsync(DateOnly today, CancellationToken ct);
    /// <summary>Every turn on the board of each active property (Phase 27 C8b, OPS-003). One row per turn; the evaluator reduces it to counts.</summary>
    Task<IReadOnlyList<TurnSourceRow>> TurnBoardAsync(CancellationToken ct);
    /// <summary>Open work orders by property and priority at the date, with the oldest age band (Phase 27 C8c, OPS-005), from the dashboards' own function; active properties only.</summary>
    Task<IReadOnlyList<BacklogSourceRow>> BacklogAsync(DateOnly today, CancellationToken ct);
    /// <summary>Reviewed Campus Crew jobs and how many were sent back for rework, by active property, over the 90 days ending on the date (CRW6b, OPS-006). Counts only.</summary>
    Task<IReadOnlyList<CrewReworkSourceRow>> CrewReworkAsync(DateOnly today, CancellationToken ct);
    /// <summary>Each active property's Campus Crew measures (CRW-001, 002, 003, 005, 006, 007) over the 90 days ending on the date (CRW6c, OPS-007..012). Counts and hours only.</summary>
    Task<IReadOnlyList<CrewMeasureSourceRow>> CrewMeasuresAsync(DateOnly today, CancellationToken ct);
    /// <summary>Each active property's rentable and leased beds on the latest snapshot on or before the date, with its region (Phase 27 C8g, OCC-006); a property with no snapshot has null beds.</summary>
    Task<IReadOnlyList<PeerSourceRow>> PeerOccupancyAsync(DateOnly today, CancellationToken ct);
    /// <summary>Operating expense posted so far in the month against its approved budget, by property (M6, FIN-001); the period status is the month's status when the period table has one.</summary>
    Task<IReadOnlyList<ExpenseMonthRow>> ExpenseMonthAsync(DateOnly monthStart, DateOnly today, CancellationToken ct);
    /// <summary>Each active property's actual and approved-budget ledger lines for one month, with the month's period status (Phase 27 C8d, FIN-003); a property with no lines on either side is left out.</summary>
    Task<IReadOnlyList<NoiMonthSource>> NoiMonthAsync(DateOnly monthStart, CancellationToken ct);
    /// <summary>Every dataset's recorded state (M6, DATA-001).</summary>
    Task<IReadOnlyList<DatasetFreshnessRow>> DatasetStatesAsync(CancellationToken ct);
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

/// <summary>LEAS-004 (see <see cref="PaceShortfall"/>). Its answer changes with the date as well as with a snapshot, so it also scans on a schedule: a second clear reading is what recovers a finding.</summary>
public sealed class PaceShortfallEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "LEAS004_PACE_SHORTFALL";
    public string EvaluatorCode => Code;
    public string EntityType => PaceShortfallParameters.EntityType;
    public string MetricCode => PaceShortfallParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.LeasingRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = PaceShortfallParameters.Parse(request.Rule.ParametersJson);
        var rows = await reader.PaceSnapshotsAsync(request.Today, p.Persistence, ct);
        return PaceShortfall.Observe(rows, p);
    }
}

/// <summary>LEAS-008 and LEAS-009 (see <see cref="StageConversion"/>). One evaluator, two rules: the rule version's parameters name the stage. Scans on a schedule because the cohort moves with the date.</summary>
public sealed class StageConversionEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "LEAS008_STAGE_CONVERSION";
    public string EvaluatorCode => Code;
    public string EntityType => StageConversionParameters.EntityType;
    public string MetricCode => StageConversionParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.LeasingRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = StageConversionParameters.Parse(request.Rule.ParametersJson);
        var rows = await reader.StageFunnelAsync(request.Today, ct);
        var all = StageConversion.Observe(rows, p, request.Rule.RuleCode);
        return request.EntityKey is { } one ? all.Where(o => o.EntityKey == one).ToList() : all;
    }
}

/// <summary>OPS-003 (see <see cref="TurnReadiness"/>). Scans on a schedule because risk moves with the date as well as with the board.</summary>
public sealed class TurnReadinessEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "OPS003_TURN_READINESS";
    public string EvaluatorCode => Code;
    public string EntityType => TurnReadinessParameters.EntityType;
    public string MetricCode => TurnReadinessParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.OperationsRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = TurnReadinessParameters.Parse(request.Rule.ParametersJson);
        var all = TurnReadiness.Observe(await reader.TurnBoardAsync(ct), request.Today, p);
        return request.EntityKey is { } one ? all.Where(o => o.EntityKey == one).ToList() : all;
    }
}

/// <summary>OPS-005 (see <see cref="BacklogAgeRule"/>). Scans on a schedule because age moves with the date as well as with the work orders.</summary>
public sealed class BacklogAgeEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "OPS005_BACKLOG_AGE";
    public string EvaluatorCode => Code;
    public string EntityType => BacklogAgeParameters.EntityType;
    public string MetricCode => BacklogAgeParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.OperationsRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = BacklogAgeParameters.Parse(request.Rule.ParametersJson);
        var all = BacklogAgeRule.Observe(await reader.BacklogAsync(request.Today, ct), p);
        return request.EntityKey is { } one ? all.Where(o => o.EntityKey == one).ToList() : all;
    }
}

/// <summary>OPS-006 (see <see cref="CrewReworkRule"/>). Scans on a schedule because the window moves with the date as well as with the reviews.</summary>
public sealed class CrewReworkEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "OPS006_CREW_REWORK";
    public string EvaluatorCode => Code;
    public string EntityType => CrewReworkParameters.EntityType;
    public string MetricCode => CrewReworkParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.OperationsRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = CrewReworkParameters.Parse(request.Rule.ParametersJson);
        var all = CrewReworkRule.Observe(await reader.CrewReworkAsync(request.Today, ct), p);
        return request.EntityKey is { } one ? all.Where(o => o.EntityKey == one).ToList() : all;
    }
}

/// <summary>OPS-007 to OPS-012 (see <see cref="CrewMeasureRule"/>). One evaluator serves the six rules; the rule code says which measure. Scans on a schedule because the window moves with the date.</summary>
public sealed class CrewMeasureEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "OPS007_CREW_MEASURE";
    public string EvaluatorCode => Code;
    public string EntityType => CrewMeasureParameters.EntityType;
    public string MetricCode => CrewMeasureParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.OperationsRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        if (CrewMeasureParameters.Parse(request.Rule.RuleCode, request.Rule.ParametersJson) is not { } p) return [];
        var all = CrewMeasureRule.Observe(await reader.CrewMeasuresAsync(request.Today, ct), p);
        return request.EntityKey is { } one ? all.Where(o => o.EntityKey == one).ToList() : all;
    }
}

/// <summary>FIN-003 (see <see cref="NoiBehindBudget"/>). The month is the last complete month before the as-of date. Scans on a schedule so a finding qualified by stale data returns to active when the data is current again.</summary>
public sealed class NoiBehindBudgetEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "FIN003_NOI_BEHIND_BUDGET";
    public string EvaluatorCode => Code;
    public string EntityType => NoiBehindBudgetParameters.EntityType;
    public string MetricCode => NoiBehindBudgetParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.FinanceRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = NoiBehindBudgetParameters.Parse(request.Rule.ParametersJson);
        var month = new DateOnly(request.Today.Year, request.Today.Month, 1).AddMonths(-1);
        var all = NoiBehindBudget.Observe(await reader.NoiMonthAsync(month, ct), p, month);
        return request.EntityKey is { } one ? all.Where(o => o.EntityKey == one).ToList() : all;
    }
}

/// <summary>OCC-006 (see <see cref="PeerOutlierRule"/>). Scans on a schedule because a snapshot arrives with the data, not with a captured change.</summary>
public sealed class PeerOutlierEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "OCC006_PEER_OUTLIER";
    public string EvaluatorCode => Code;
    public string EntityType => PeerOutlierParameters.EntityType;
    public string MetricCode => PeerOutlierParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.PortfolioRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = PeerOutlierParameters.Parse(request.Rule.ParametersJson);
        var all = PeerOutlierRule.Observe(await reader.PeerOccupancyAsync(request.Today, ct), p);
        return request.EntityKey is { } one ? all.Where(o => o.EntityKey == one).ToList() : all;
    }
}

/// <summary>FIN-001 (see <see cref="BudgetVariance"/>). The month is the as-of date's month. Scans on a schedule so a finding qualified by stale data returns to active when the data is current again.</summary>
public sealed class BudgetVarianceEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "FIN001_BUDGET_VARIANCE";
    public string EvaluatorCode => Code;
    public string EntityType => BudgetVarianceParameters.EntityType;
    public string MetricCode => BudgetVarianceParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.FinanceRead;
    public bool ScansOnSchedule => true;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = BudgetVarianceParameters.Parse(request.Rule.ParametersJson);
        var month = new DateOnly(request.Today.Year, request.Today.Month, 1);
        var rows = await reader.ExpenseMonthAsync(month, request.Today, ct);
        return BudgetVariance.Observe(rows, p, month);
    }
}

/// <summary>DATA-001 (see <see cref="DatasetFreshness"/>). A platform rule: its finding has no property. Anyone who can read Mycroft may be told it; the audience policy picks the roles.</summary>
public sealed class DatasetFreshnessEvaluator(IRuleSourceReader reader) : IRuleEvaluator
{
    public const string Code = "DATA001_FRESHNESS";
    public string EvaluatorCode => Code;
    public string EntityType => DatasetFreshnessParameters.EntityType;
    public string MetricCode => DatasetFreshnessParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.MycroftRead;
    public bool ScansOnSchedule => true;
    public bool PropertyScoped => false;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = DatasetFreshnessParameters.Parse(request.Rule.ParametersJson);
        var rows = await reader.DatasetStatesAsync(ct);
        if (request.EntityKey is { } one) rows = rows.Where(r => r.DatasetCode == one).ToList();
        return DatasetFreshness.Observe(rows, p, request.NowUtc);
    }
}

/// <summary>DATA-003 (see <see cref="CaptureLag"/>). Reads the capture provider's own health. A provider whose objects are not installed gives no reading, so no finding (the Mycroft overview already says so).</summary>
public sealed class CaptureLagEvaluator(IChangeCaptureProvider provider) : IRuleEvaluator
{
    public const string Code = "DATA003_CAPTURE_LAG";
    public string EvaluatorCode => Code;
    public string EntityType => CaptureLagParameters.EntityType;
    public string MetricCode => CaptureLagParameters.MetricCode;
    public string RequiredPermission => PermissionCodes.AdminData;
    public bool ScansOnSchedule => true;
    public bool PropertyScoped => false;

    public async Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        var p = CaptureLagParameters.Parse(request.Rule.ParametersJson);
        CaptureHealth h;
        try { h = await provider.HealthAsync(ct); }
        catch (Exception e) when (e is not OperationCanceledException) { return []; }
        return CaptureLag.Observe(new CaptureHealthRow(h.ProviderCode, h.AgentState, h.PendingChanges, h.LagSeconds, h.Verified), p);
    }
}
