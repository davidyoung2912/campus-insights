using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ICrewFieldService
{
    Task<CrewFieldData> FieldAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct);
    Task<CrewFieldData> ArriveAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct);
    Task<CrewFieldData> SetCheckAsync(UserRecord user, Guid? relationshipId, Guid jobId, string itemCode, SetCrewCheckRequest request, CancellationToken ct);
    Task<CrewFieldData> AddLineAsync(UserRecord user, Guid? relationshipId, Guid jobId, AddCrewLineRequest request, CancellationToken ct);
    Task<CrewFieldData> RemoveLineAsync(UserRecord user, Guid? relationshipId, Guid jobId, Guid lineId, CancellationToken ct);
    Task<CrewFieldData> AddEvidenceAsync(UserRecord user, Guid? relationshipId, Guid jobId, AddCrewEvidenceRequest request, CancellationToken ct);
    Task<CrewFieldData> BlockAsync(UserRecord user, Guid? relationshipId, Guid jobId, CrewExceptionRequest request, CancellationToken ct);
    Task<CrewFieldData> CompleteAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct);
    Task<CrewConditionData> ConditionAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct);
    Task<CrewConditionData> RecordConditionAsync(UserRecord user, Guid? relationshipId, Guid jobId, CrewConditionCheckRequest request, CancellationToken ct);
}

/// <summary>
/// CRW3. Field execution on an accepted job. A person reads only jobs of the company of their own crew relationship (a technician only their own); only the person a job is assigned to works it, and
/// only while the company and the person can take work (<see cref="VendorRules"/>). Every change is checked here against what the person was shown, repeated in SQL against the company, the
/// assignment and the visit's state, audited with codes only, and answered with the refreshed job. Evidence is a sample code (a picker), never a file. The work order fact is never changed;
/// handing a job over marks it waiting for the property to review, and the property decides in CRW4 (<see cref="CrewReviewRules"/>).
/// </summary>
public sealed class CrewFieldService(ICrewFieldStore store, IVendorService vendors, IAuditLog audit, IClock clock) : ICrewFieldService
{
    private sealed record Context(CrewFieldRows Rows, CrewCompanyData Company, bool Yours, string Visit, string? WorkBlock);

    public async Task<CrewFieldData> FieldAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct) =>
        Build(await LoadAsync(user, relationshipId, jobId, ct));

    public async Task<CrewFieldData> ArriveAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct)
    {
        var ctx = await LoadAsync(user, relationshipId, jobId, ct);
        Require(CrewFieldRules.ArriveBlock(ctx.WorkBlock, ctx.Visit));
        Changed(await store.ArriveAsync(user.Id, relationshipId, jobId, clock.UtcNow, ct));
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_ARRIVED", "CrewJob", jobId, AuditOutcome.Success, new { resumed = ctx.Visit == CrewFieldRules.Blocked }, ct);
        return await FieldAsync(user, relationshipId, jobId, ct);
    }

    public async Task<CrewFieldData> SetCheckAsync(UserRecord user, Guid? relationshipId, Guid jobId, string itemCode, SetCrewCheckRequest request, CancellationToken ct)
    {
        if (!CrewFieldRules.IsChecklistItem(itemCode)) throw ApiException.NotFound();
        if (request.Done is not { } done) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["done"] = ["Say whether the item is done."] });
        var ctx = await LoadAsync(user, relationshipId, jobId, ct);
        Require(CrewFieldRules.EditBlock(ctx.WorkBlock, ctx.Visit));
        Changed(await store.SetCheckAsync(user.Id, relationshipId, jobId, itemCode, done, clock.UtcNow, ct));
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_CHECK", "CrewJob", jobId, AuditOutcome.Success, new { item = itemCode, done }, ct);
        return await FieldAsync(user, relationshipId, jobId, ct);
    }

    public async Task<CrewFieldData> AddLineAsync(UserRecord user, Guid? relationshipId, Guid jobId, AddCrewLineRequest request, CancellationToken ct)
    {
        var errors = CrewFieldRules.CheckLine(request.Kind, request.ItemCode, request.Quantity);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var ctx = await LoadAsync(user, relationshipId, jobId, ct);
        Require(CrewFieldRules.EditBlock(ctx.WorkBlock, ctx.Visit));
        if (ctx.Rows.Lines.Count >= CrewFieldRules.MaxLines) throw ApiException.Conflict($"A job holds at most {CrewFieldRules.MaxLines} lines.");
        Changed(await store.AddLineAsync(user.Id, relationshipId, jobId, request.Kind!, request.Kind == CrewFieldRules.Labour ? null : request.ItemCode, request.Quantity!.Value, CrewFieldRules.MaxLines, clock.UtcNow, ct));
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_LINE_ADDED", "CrewJob", jobId, AuditOutcome.Success, new { kind = request.Kind, item = request.ItemCode }, ct);
        return await FieldAsync(user, relationshipId, jobId, ct);
    }

    public async Task<CrewFieldData> RemoveLineAsync(UserRecord user, Guid? relationshipId, Guid jobId, Guid lineId, CancellationToken ct)
    {
        var ctx = await LoadAsync(user, relationshipId, jobId, ct);
        if (ctx.Rows.Lines.All(l => l.PublicId != lineId)) throw ApiException.NotFound();
        Require(CrewFieldRules.EditBlock(ctx.WorkBlock, ctx.Visit));
        Changed(await store.RemoveLineAsync(user.Id, relationshipId, jobId, lineId, clock.UtcNow, ct));
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_LINE_REMOVED", "CrewJob", jobId, AuditOutcome.Success, new { line = lineId }, ct);
        return await FieldAsync(user, relationshipId, jobId, ct);
    }

    public async Task<CrewFieldData> AddEvidenceAsync(UserRecord user, Guid? relationshipId, Guid jobId, AddCrewEvidenceRequest request, CancellationToken ct)
    {
        if (!CrewFieldRules.IsSample(request.SampleCode))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["sampleCode"] = ["Choose one of the sample pictures."] });
        var ctx = await LoadAsync(user, relationshipId, jobId, ct);
        Require(CrewFieldRules.EditBlock(ctx.WorkBlock, ctx.Visit));
        Changed(await store.AddEvidenceAsync(user.Id, relationshipId, jobId, request.SampleCode!, clock.UtcNow, ct));
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_EVIDENCE", "CrewJob", jobId, AuditOutcome.Success, new { sample = request.SampleCode }, ct);
        return await FieldAsync(user, relationshipId, jobId, ct);
    }

    public async Task<CrewFieldData> BlockAsync(UserRecord user, Guid? relationshipId, Guid jobId, CrewExceptionRequest request, CancellationToken ct)
    {
        if (!CrewFieldRules.IsExceptionReason(request.ReasonCode))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["reasonCode"] = ["Choose why the work cannot go ahead."] });
        var ctx = await LoadAsync(user, relationshipId, jobId, ct);
        Require(CrewFieldRules.EditBlock(ctx.WorkBlock, ctx.Visit));
        Changed(await store.BlockAsync(user.Id, relationshipId, jobId, request.ReasonCode!, clock.UtcNow, ct));
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_BLOCKED", "CrewJob", jobId, AuditOutcome.Success, new { reason = request.ReasonCode }, ct);
        return await FieldAsync(user, relationshipId, jobId, ct);
    }

    public async Task<CrewFieldData> CompleteAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct)
    {
        var ctx = await LoadAsync(user, relationshipId, jobId, ct);
        Require(CrewFieldRules.CompleteBlock(CrewFieldRules.EditBlock(ctx.WorkBlock, ctx.Visit), Missing(ctx)));
        Changed(await store.CompleteAsync(user.Id, relationshipId, jobId, CrewFieldRules.ChecklistItems.Count, clock.UtcNow, ct));
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_COMPLETED", "CrewJob", jobId, AuditOutcome.Success, new { lines = ctx.Rows.Lines.Count }, ct);
        return await FieldAsync(user, relationshipId, jobId, ct);
    }

    private static void Require(string? block)
    {
        if (block is not null) throw ApiException.Conflict(block);
    }

    private static void Changed(bool ok)
    {
        if (!ok) throw ApiException.Conflict("This job has already changed. Reload and check its state.");
    }

    public async Task<CrewConditionData> ConditionAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct)
    {
        var ctx = await LoadAsync(user, relationshipId, jobId, ct);
        var checks = await store.ConditionChecksAsync(user.Id, relationshipId, jobId, clock.UtcNow, ct);
        var unit = ctx.Rows.Job.UnitCode;
        var block = unit is null ? "This work order names no unit." : CrewFieldRules.EditBlock(ctx.WorkBlock, ctx.Visit);
        var kinds = FieldCheckService.Kinds(FieldCheckRules.Kinds.Where(k => FieldCheckRules.CrewKinds.Contains(k.Code)));
        return new CrewConditionData(unit, kinds, FieldCheckService.Describe(checks), block is null, block);
    }

    public async Task<CrewConditionData> RecordConditionAsync(UserRecord user, Guid? relationshipId, Guid jobId, CrewConditionCheckRequest request, CancellationToken ct)
    {
        var answers = (request.Items ?? []).Select(a => (a.ItemCode, a.ConditionCode)).ToList();
        var errors = FieldCheckRules.Problems(request.Kind, answers);
        if (errors.Count == 0 && !FieldCheckRules.CrewKinds.Contains(request.Kind!)) errors["kind"] = ["Choose a kind of check."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var now = await ConditionAsync(user, relationshipId, jobId, ct);
        Require(now.Block);
        Changed(await store.AddConditionCheckAsync(user.Id, relationshipId, jobId, request.Kind!, answers.Select(a => (a.ItemCode!, a.ConditionCode!)).ToList(), clock.Today, clock.UtcNow, ct));
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_CONDITION_CHECK", "CrewJob", jobId, AuditOutcome.Success, new { kind = request.Kind }, ct);
        return await ConditionAsync(user, relationshipId, jobId, ct);
    }

    private async Task<Context> LoadAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct)
    {
        var rows = await store.LoadAsync(user.Id, relationshipId, jobId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var company = await vendors.CompanyAsync(user, relationshipId, ct);
        var yours = rows.OwnWorkerId is not null && rows.Job.AssignedWorkerId == rows.OwnWorkerId;
        if (!CrewJobRules.CanSee(company.RoleCode, yours)) throw ApiException.NotFound();
        var state = CrewJobRules.State(rows.Job.StatusCode, DateOnly.FromDateTime(rows.Job.OfferedUntil), clock.Today);
        var visit = CrewFieldRules.VisitState(rows.Job.VisitStatusCode);
        return new Context(rows, company, yours, visit, CrewFieldRules.WorkBlock(state, yours, company.BlockReason));
    }

    private static IReadOnlyList<string> Missing(Context ctx) =>
        CrewFieldRules.CompleteMissing(ctx.Rows.Checks, ctx.Rows.Lines.Select(l => l.KindCode).ToList(), ctx.Rows.Samples);

    private static CrewFieldData Build(Context ctx)
    {
        var j = ctx.Rows.Job;
        var missing = Missing(ctx);
        var arrive = CrewFieldRules.ArriveBlock(ctx.WorkBlock, ctx.Visit);
        var edit = CrewFieldRules.EditBlock(ctx.WorkBlock, ctx.Visit);
        var complete = CrewFieldRules.CompleteBlock(edit, missing);
        var review = CrewReviewRules.State(ctx.Visit, j.LastDecision, j.CompletedAtUtc, j.LastReviewedAtUtc);
        var stateLabel = review == CrewReviewRules.Closed ? CrewReviewRules.StateLabel(review, j.LastDecision) : CrewFieldRules.FieldLabel(ctx.Visit, j.ExceptionCode);
        var note = "The checklist, lines and pictures belong to this job only. Pictures are a sample picker in this demonstration: nothing is uploaded. Handing the job over asks the property team to review it; it does not close the work order.";
        return new CrewFieldData(
            j.PublicId, j.WorkOrderCode, j.PropertyName, j.UnitCode, Title(j.CategoryCode), j.Summary,
            ctx.Visit, stateLabel, j.ExceptionCode, j.ExceptionCode is null ? null : CrewFieldRules.ExceptionTitle(j.ExceptionCode),
            Utc(j.ArrivedAtUtc), Utc(j.CompletedAtUtc),
            CrewFieldRules.ChecklistItems.Select(c => new CrewFieldCheckData(c, CrewFieldRules.ChecklistTitle(c), ctx.Rows.Checks.Contains(c))).ToList(),
            ctx.Rows.Lines.Select(l => new CrewFieldLineData(l.PublicId, l.KindCode, l.ItemCode, CrewFieldRules.LineTitle(l.KindCode, l.ItemCode), l.Quantity, CrewFieldRules.QuantityLabel(l.KindCode, l.Quantity))).ToList(),
            CrewFieldRules.Samples.Select(s => new CrewFieldEvidenceData(s, CrewFieldRules.SampleTitle(s), ctx.Rows.Samples.Contains(s))).ToList(),
            arrive is null, arrive, edit is null, edit, complete is null, complete, ctx.Visit == CrewFieldRules.Arrived ? missing : [],
            CrewFieldRules.ExceptionReasons.Select(c => new CrewChoiceData(c, CrewFieldRules.ExceptionTitle(c))).ToList(),
            CrewFieldRules.Materials.Select(c => new CrewChoiceData(c, CrewFieldRules.MaterialTitle(c))).ToList(),
            CrewFieldRules.MaxLines, CrewFieldRules.MaxLabourHours, CrewFieldRules.MaxMaterialQuantity, note,
            review, CrewReviewRules.VendorNote(review, j.LastDecision, j.LastReasonCode));
    }

    private static DateTime? Utc(DateTime? t) => t is null ? null : DateTime.SpecifyKind(t.Value, DateTimeKind.Utc);

    private static string Title(string code)
    {
        var t = VendorRules.CategoryTitle(code);
        if (!string.Equals(t, code, StringComparison.Ordinal)) return t;
        var words = code.Replace('_', ' ').ToLowerInvariant();
        return words.Length == 0 ? code : char.ToUpperInvariant(words[0]) + words[1..];
    }
}
