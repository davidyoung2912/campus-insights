using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ICrewBatchService
{
    Task<CrewBatchesData> BatchesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<CrewBatchesData> PlanAsync(UserRecord user, Guid? relationshipId, CreateCrewBatchRequest request, CancellationToken ct);
    Task<CrewBatchesData> SetUnitAsync(UserRecord user, Guid? relationshipId, Guid batchId, Guid turnId, SetCrewBatchUnitRequest request, CancellationToken ct);
    Task<CrewBatchesPropertyData> PropertyAsync(UserRecord user, CancellationToken ct);
}

/// <summary>
/// CRW5. Turn crews. A vendor person reads the batches of the company of their own crew relationship (a technician only the batches they lead) and a manager role plans them from the turns at the
/// properties the company is approved for. The turn board is only read: a batch never moves a turn's stage, changes a work order or writes any fact in dw. Every change is checked here against what
/// the person was shown, repeated in SQL against the company, the property approval, the turn board and the lead's day, audited with codes only, and answered with the refreshed list. The property
/// team reads the batches at the properties they can see, with no worker named.
/// </summary>
public sealed class CrewBatchService(ICrewBatchStore store, IVendorService vendors, IAuditLog audit, IClock clock) : ICrewBatchService
{
    private sealed record Context(CrewBatchRows Rows, CrewCompanyData Company);

    private const string Note = "A batch is one crew lead's day on one floor of one building in one phase of the turn. Units show where the property has each turn; marking a unit done or sending it back does not move the turn. Places are shown by property, building, floor and unit code, never by resident. Nothing here is a real company's record.";
    private const string PropertyNote = "These are the crew batches at your properties. A unit's readiness is read from the turn board; a batch never moves a turn, and no worker is named here.";

    public async Task<CrewBatchesData> BatchesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) => Build(await LoadAsync(user, relationshipId, ct));

    public async Task<CrewBatchesData> PlanAsync(UserRecord user, Guid? relationshipId, CreateCrewBatchRequest request, CancellationToken ct)
    {
        var turnIds = (request.TurnIds ?? []).Distinct().ToList();
        var errors = CrewBatchRules.CheckPlan(request.PhaseCode, request.WorkDate, clock.Today, turnIds.Count, request.LeadId is not null);
        if (request.PropertyId is null) errors["propertyId"] = ["Choose the property."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var ctx = await LoadAsync(user, relationshipId, ct);
        var chosen = ctx.Rows.Candidates.Where(c => turnIds.Contains(c.TurnId)).ToList();
        var approved = ctx.Rows.Candidates.Any(c => c.PropertyId == request.PropertyId);
        var block = CrewBatchRules.PlanBlock(ctx.Company.RoleCode, ctx.Company.BlockReason, approved);
        if (block is not null) throw ApiException.Conflict(block);
        if (chosen.Count != turnIds.Count || chosen.Any(c => c.PropertyId != request.PropertyId || !CrewBatchRules.CanJoin(request.PhaseCode!, c.TurnStage)))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["turnIds"] = ["Choose units at this property that this phase can still reach and that are in no other open batch."] });
        if (chosen.Select(c => (c.BuildingCode, c.FloorNumber)).Distinct().Count() != 1)
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["turnIds"] = ["A batch is one floor of one building. Choose units on the same floor."] });
        if (Leads(ctx).All(w => w.Id != request.LeadId))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["leadId"] = ["Choose someone from your company who can be offered work."] });
        var already = LeadUnits(ctx.Rows, request.LeadId!.Value, request.WorkDate!.Value);
        var capacity = CrewBatchRules.LeadCapacityBlock(already, turnIds.Count);
        if (capacity is not null) throw ApiException.Conflict(capacity);
        var id = await store.CreateAsync(user.Id, relationshipId, clock.UtcNow, clock.Today, request.PropertyId!.Value, request.PhaseCode!, request.WorkDate!.Value, request.LeadId!.Value,
            turnIds, CrewBatchRules.JoinableStages(request.PhaseCode!), CrewBatchRules.LeadDayCapacity, ct);
        if (id is null) throw ApiException.Conflict("One of these units has changed or is in another batch. Reload and choose again.");
        await audit.WriteAsync(user.ExternalSubject, "CREW_BATCH_PLANNED", "CrewBatch", id.Value, AuditOutcome.Success, new { phase = request.PhaseCode, units = turnIds.Count, date = request.WorkDate }, ct);
        return await BatchesAsync(user, relationshipId, ct);
    }

    public async Task<CrewBatchesData> SetUnitAsync(UserRecord user, Guid? relationshipId, Guid batchId, Guid turnId, SetCrewBatchUnitRequest request, CancellationToken ct)
    {
        var errors = CrewBatchRules.CheckMark(request.Status, request.ReasonCode);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var ctx = await LoadAsync(user, relationshipId, ct);
        var batch = ctx.Rows.Batches.FirstOrDefault(b => b.Id == batchId) ?? throw ApiException.NotFound();
        if (!CrewBatchRules.CanSee(ctx.Company.RoleCode, IsLead(ctx.Rows, batch)) || ctx.Rows.Units.All(u => u.BatchId != batchId || u.TurnId != turnId)) throw ApiException.NotFound();
        var block = CrewBatchRules.MarkBlock(ctx.Company.RoleCode, IsLead(ctx.Rows, batch), ctx.Company.BlockReason, batch.WorkDate, clock.Today, request.Status!);
        if (block is not null) throw ApiException.Conflict(block);
        if (!await store.SetUnitAsync(user.Id, relationshipId, clock.UtcNow, clock.Today, batchId, turnId, request.Status!, request.ReasonCode, ct))
            throw ApiException.Conflict("This unit has already changed. Reload and check its state.");
        await audit.WriteAsync(user.ExternalSubject, "CREW_BATCH_UNIT_MARKED", "CrewBatch", batchId, AuditOutcome.Success, new { status = request.Status, reason = request.ReasonCode }, ct);
        return await BatchesAsync(user, relationshipId, ct);
    }

    public async Task<CrewBatchesPropertyData> PropertyAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await store.PropertyAsync(user.Id, clock.UtcNow, clock.Today, CrewBatchRules.RecentDays, ct);
        var units = rows.Units.ToLookup(u => u.BatchId);
        var batches = rows.Batches.Select(b => Batch(b, units[b.Id].ToList(), false, 0, "Only the vendor company marks its units.", clock.Today, includeLead: false)).ToList();
        var open = batches.Sum(b => b.UnitCount - b.DoneCount);
        var rework = batches.Sum(b => b.ReworkCount);
        return new CrewBatchesPropertyData(clock.Today, open, rework,
            batches.OrderByDescending(b => b.ReworkCount > 0).ThenBy(b => b.WorkDate).ThenBy(b => b.PropertyName, StringComparer.Ordinal).ToList(), PropertyNote);
    }

    private async Task<Context> LoadAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var rows = await store.LoadAsync(user.Id, relationshipId, clock.UtcNow, clock.Today, CrewBatchRules.RecentDays, ct) ?? throw ApiException.NotFound();
        return new Context(rows, await vendors.CompanyAsync(user, relationshipId, ct));
    }

    private static bool IsLead(CrewBatchRows rows, CrewBatchRow batch) => rows.OwnWorkerId is not null && batch.LeadId == rows.OwnWorkerId;

    private static int LeadUnits(CrewBatchRows rows, Guid leadId, DateOnly day) =>
        rows.Units.Count(u => rows.Batches.Any(b => b.Id == u.BatchId && b.LeadId == leadId && b.WorkDate == day));

    private static IReadOnlyList<CrewAssignableWorkerData> Leads(Context ctx) =>
        CrewJobRules.IsManager(ctx.Company.RoleCode)
            ? ctx.Company.Workers.Where(w => CrewJobRules.WorkerCanTakeJobs(w.RoleCode, w.CanBeAssigned)).Select(w => new CrewAssignableWorkerData(w.Id, w.GivenName, w.RoleName)).ToList()
            : [];

    private static CrewBatchData Batch(CrewBatchRow b, IReadOnlyList<CrewBatchUnitRow> units, bool leadIsYou, int leadUnits, string? markBlock, DateOnly today, bool includeLead = true)
    {
        var done = units.Count(u => u.StatusCode == CrewBatchRules.Done);
        var rework = units.Count(u => u.StatusCode == CrewBatchRules.Rework);
        var state = CrewBatchRules.State(units.Count, done, rework, b.WorkDate, today);
        var data = units.Select(u =>
        {
            var readiness = CrewBatchRules.Readiness(b.PhaseCode, u.TurnStage);
            return new CrewBatchUnitData(u.TurnId, u.UnitCode, u.StatusCode, CrewBatchRules.UnitStateLabel(u.StatusCode), u.ReasonCode, u.ReasonCode is null ? null : CrewBatchRules.ReasonTitle(u.ReasonCode),
                u.TurnStage, CrewBatchRules.StageTitle(u.TurnStage), readiness, CrewBatchRules.ReadinessLabel(readiness, b.PhaseCode, u.TurnStage), u.MoveInDate, u.FailedInspections, markBlock is null, markBlock);
        }).ToList();
        return new CrewBatchData(b.Id, b.PropertyId, b.PropertyName, b.CompanyName, b.BuildingCode, b.FloorNumber, b.PhaseCode, CrewBatchRules.PhaseTitle(b.PhaseCode), b.WorkDate,
            includeLead ? b.LeadId : null, includeLead ? b.LeadGivenName : null, leadIsYou, leadUnits, units.Count, done, rework, CrewBatchRules.ProgressPercent(units.Count, done),
            state, CrewBatchRules.StateLabel(state), data);
    }

    private CrewBatchesData Build(Context ctx)
    {
        var role = ctx.Company.RoleCode;
        var today = clock.Today;
        var units = ctx.Rows.Units.ToLookup(u => u.BatchId);
        var shown = new List<CrewBatchData>();
        foreach (var b in ctx.Rows.Batches)
        {
            var lead = IsLead(ctx.Rows, b);
            if (!CrewBatchRules.CanSee(role, lead)) continue;
            var markBlock = CrewBatchRules.MarkBlock(role, lead, ctx.Company.BlockReason, b.WorkDate, today, CrewBatchRules.Rework);
            shown.Add(Batch(b, units[b.Id].ToList(), lead, LeadUnits(ctx.Rows, b.LeadId, b.WorkDate), markBlock, today));
        }
        var planBlock = CrewBatchRules.PlanBlock(role, ctx.Company.BlockReason, true);
        var canPlan = planBlock is null;
        return new CrewBatchesData(role, ctx.Company.RoleName, today, shown.Count, shown.Count(b => b.WorkDate == today), shown.Sum(b => b.ReworkCount), canPlan, planBlock,
            shown, canPlan ? ctx.Rows.Candidates.Select(c => new CrewBatchCandidateData(c.TurnId, c.PropertyId, c.PropertyName, c.BuildingCode, c.FloorNumber, c.UnitCode, c.TurnStage, CrewBatchRules.StageTitle(c.TurnStage), c.MoveInDate)).ToList() : [],
            CrewBatchRules.Phases.Select(p => new CrewChoiceData(p, CrewBatchRules.PhaseTitle(p))).ToList(),
            CrewBatchRules.ReworkReasons.Select(r => new CrewChoiceData(r, CrewBatchRules.ReasonTitle(r))).ToList(),
            Leads(ctx), CrewBatchRules.MaxUnits, CrewBatchRules.LeadDayCapacity, CrewBatchRules.PlanHorizonDays, Note);
    }
}
