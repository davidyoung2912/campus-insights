using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ICrewJobService
{
    Task<CrewJobsData> JobsAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<CrewJobsData> AcceptAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct);
    Task<CrewJobsData> DeclineAsync(UserRecord user, Guid? relationshipId, Guid jobId, DeclineCrewJobRequest request, CancellationToken ct);
    Task<CrewJobsData> AssignAsync(UserRecord user, Guid? relationshipId, Guid jobId, AssignCrewJobRequest request, CancellationToken ct);
    Task<CrewJobsData> AskAsync(UserRecord user, Guid? relationshipId, Guid jobId, AskCrewJobRequest request, CancellationToken ct);
}

/// <summary>
/// CRW2. A vendor person reads only the jobs offered to the company of their own crew relationship, and only the ones their role may see (a technician sees the jobs assigned to them). Whether
/// the company or the worker may be offered work at all is the vendor rules (<see cref="VendorRules"/>); the job's own state, the property approval and who may act are <see cref="CrewJobRules"/>.
/// Every change is checked here against what the person was shown, repeated in SQL against the company, audited with codes only, and answered with the refreshed queue. The work order
/// fact is never changed. The property team writes back by publishing to the job (C9).
/// </summary>
public sealed class CrewJobService(ICrewJobStore store, IVendorService vendors, IAuditLog audit, IClock clock) : ICrewJobService
{
    private sealed record Context(CrewJobRows Rows, CrewCompanyData Company);

    public async Task<CrewJobsData> JobsAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        Build(await LoadAsync(user, relationshipId, ct));

    public async Task<CrewJobsData> AcceptAsync(UserRecord user, Guid? relationshipId, Guid jobId, CancellationToken ct)
    {
        var ctx = await LoadAsync(user, relationshipId, ct);
        var job = Find(ctx, jobId);
        var block = CrewJobRules.AcceptBlock(ctx.Company.RoleCode, job.AssignedToYou, job.State, ctx.Company.BlockReason, job.PropertyApproved);
        if (block is not null) throw ApiException.Conflict(block);
        if (!await store.AcceptAsync(user.Id, relationshipId, jobId, clock.UtcNow, clock.Today, ct)) throw ApiException.Conflict("This job has already changed. Reload and check its state.");
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_ACCEPTED", "CrewJob", jobId, AuditOutcome.Success, new { role = ctx.Company.RoleCode }, ct);
        return await JobsAsync(user, relationshipId, ct);
    }

    public async Task<CrewJobsData> DeclineAsync(UserRecord user, Guid? relationshipId, Guid jobId, DeclineCrewJobRequest request, CancellationToken ct)
    {
        if (!CrewJobRules.IsDeclineReason(request.ReasonCode))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["reasonCode"] = ["Choose a reason for declining."] });
        var ctx = await LoadAsync(user, relationshipId, ct);
        var job = Find(ctx, jobId);
        var block = CrewJobRules.DeclineBlock(ctx.Company.RoleCode, job.AssignedToYou, job.State);
        if (block is not null) throw ApiException.Conflict(block);
        if (!await store.DeclineAsync(user.Id, relationshipId, jobId, request.ReasonCode!, clock.UtcNow, clock.Today, ct)) throw ApiException.Conflict("This job has already changed. Reload and check its state.");
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_DECLINED", "CrewJob", jobId, AuditOutcome.Success, new { reason = request.ReasonCode }, ct);
        return await JobsAsync(user, relationshipId, ct);
    }

    public async Task<CrewJobsData> AssignAsync(UserRecord user, Guid? relationshipId, Guid jobId, AssignCrewJobRequest request, CancellationToken ct)
    {
        var ctx = await LoadAsync(user, relationshipId, ct);
        var job = Find(ctx, jobId);
        var block = CrewJobRules.AssignBlock(ctx.Company.RoleCode, job.State, job.PropertyApproved, job.FieldState != CrewFieldRules.NotStarted);
        if (block is not null) throw ApiException.Conflict(block);
        var allowed = Assignable(ctx);
        if (request.WorkerId is not { } workerId || !allowed.Any(w => w.Id == workerId))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["workerId"] = ["Choose someone from your company who can be offered work."] });
        if (!await store.AssignAsync(user.Id, relationshipId, jobId, workerId, clock.UtcNow, ct)) throw ApiException.Conflict("This job has already changed. Reload and check its state.");
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_ASSIGNED", "CrewJob", jobId, AuditOutcome.Success, new { worker = workerId }, ct);
        return await JobsAsync(user, relationshipId, ct);
    }

    public async Task<CrewJobsData> AskAsync(UserRecord user, Guid? relationshipId, Guid jobId, AskCrewJobRequest request, CancellationToken ct)
    {
        var errors = CrewJobRules.CheckQuestion(request.Topic, request.Note);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var ctx = await LoadAsync(user, relationshipId, ct);
        var job = Find(ctx, jobId);
        var block = CrewJobRules.AskBlock(ctx.Company.RoleCode, job.AssignedToYou, job.State)
            ?? PublicationRules.VendorAskProblem(ctx.Rows.Messages.Where(m => m.JobId == jobId).Select(m => (m.SideCode == "PROPERTY", m.CreatedAtUtc)));
        if (block is not null) throw ApiException.Conflict(block);
        var sender = ctx.Company.You?.GivenName ?? ctx.Company.RoleName;
        if (!await store.AskAsync(user.Id, relationshipId, jobId, sender, request.Topic!, CrewJobRules.CleanNote(request.Note), clock.UtcNow, ct)) throw ApiException.Conflict("This job has already changed. Reload and check its state.");
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_QUESTION", "CrewJob", jobId, AuditOutcome.Success, new { topic = request.Topic }, ct);
        return await JobsAsync(user, relationshipId, ct);
    }

    private async Task<Context> LoadAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var rows = await store.LoadAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var company = await vendors.CompanyAsync(user, relationshipId, ct);
        return new Context(rows, company);
    }

    private CrewJobData Find(Context ctx, Guid jobId) =>
        Visible(ctx).FirstOrDefault(j => j.Id == jobId) ?? throw ApiException.NotFound();

    private static IReadOnlyList<CrewVendorWorker> Assignable(Context ctx) =>
        CrewJobRules.IsManager(ctx.Company.RoleCode)
            ? ctx.Company.Workers.Where(w => CrewJobRules.WorkerCanTakeJobs(w.RoleCode, w.CanBeAssigned)).Select(w => new CrewVendorWorker(w.Id, w.GivenName, w.RoleName)).ToList()
            : [];

    private sealed record CrewVendorWorker(Guid Id, string GivenName, string RoleName);

    private IReadOnlyList<CrewJobData> Visible(Context ctx)
    {
        var today = clock.Today;
        var role = ctx.Company.RoleCode;
        var own = ctx.Rows.OwnWorkerId;
        var approvedByProperty = new Dictionary<string, bool>();
        foreach (var c in ctx.Company.Coverage) approvedByProperty.TryAdd(c.PropertyName, c.Approved);
        var messages = ctx.Rows.Messages.ToLookup(m => m.JobId);
        var result = new List<CrewJobData>();
        foreach (var j in ctx.Rows.Jobs)
        {
            var yours = own is not null && j.AssignedWorkerId == own;
            if (!CrewJobRules.CanSee(role, yours)) continue;
            var until = DateOnly.FromDateTime(j.OfferedUntil);
            var state = CrewJobRules.State(j.StatusCode, until, today);
            var approved = approvedByProperty.TryGetValue(j.PropertyName, out var a) && a;
            var accept = state == CrewJobRules.Offered ? CrewJobRules.AcceptBlock(role, yours, state, ctx.Company.BlockReason, approved) : null;
            var decline = CrewJobRules.DeclineBlock(role, yours, state);
            var visit = CrewFieldRules.VisitState(j.VisitStatusCode);
            var assign = CrewJobRules.AssignBlock(role, state, approved, visit != CrewFieldRules.NotStarted);
            var said = messages[j.PublicId].Select(m => (FromStaff: m.SideCode == "PROPERTY", AtUtc: DateTime.SpecifyKind(m.CreatedAtUtc, DateTimeKind.Utc))).ToList();
            var ask = CrewJobRules.AskBlock(role, yours, state) ?? PublicationRules.VendorAskProblem(said);
            result.Add(new CrewJobData(
                j.PublicId, j.WorkOrderCode, j.PropertyName, j.UnitCode, j.CategoryCode, Title(j.CategoryCode), j.PriorityCode, j.Summary,
                DateOnly.FromDateTime(j.WindowDate), j.WindowCode, CrewJobRules.WindowTitle(j.WindowCode), until, state, CrewJobRules.StateLabel(state),
                j.DeclineReasonCode, j.DeclineReasonCode is null ? null : CrewJobRules.DeclineReasonTitle(j.DeclineReasonCode),
                j.AssignedWorkerId, j.AssignedGivenName, yours, approved,
                state == CrewJobRules.Offered && accept is null, state == CrewJobRules.Offered ? accept : null,
                state == CrewJobRules.Offered && decline is null, assign is null, assign, ask is null, ask,
                visit, CrewFieldRules.FieldLabel(visit, j.VisitExceptionCode), CrewFieldRules.WorkBlock(state, yours, ctx.Company.BlockReason) is null,
                messages[j.PublicId].Select(m => new CrewJobMessageData(m.SideCode, m.SenderGivenName, m.QuestionCode, CrewJobRules.QuestionTitle(m.QuestionCode), m.Note, DateTime.SpecifyKind(m.CreatedAtUtc, DateTimeKind.Utc))).ToList(),
                PublicationRules.ReplyNote(PublicationRules.OldestWaiting(said), clock.UtcNow)));
        }
        return result;
    }

    private CrewJobsData Build(Context ctx)
    {
        var jobs = Visible(ctx);
        var role = ctx.Company.RoleCode;
        var note = role == "INVOICE_SUBMITTER"
            ? "Your role does not work the queue. Invoices come later, and a submission will never approve or pay anything."
            : "A job is an offer to your company. Accepting or declining answers the property team; neither changes the work order itself. Places are shown by property and unit code, never by resident. Nothing here is a real company's record.";
        return new CrewJobsData(role, ctx.Company.RoleName, clock.Today,
            jobs.Count(j => j.State == CrewJobRules.Offered), jobs.Count(j => j.State == CrewJobRules.Accepted), jobs.Count(j => j.State is CrewJobRules.Declined or CrewJobRules.Expired),
            ctx.Company.CanBeAssigned, ctx.Company.BlockReason, jobs,
            CrewJobRules.DeclineReasons.Select(c => new CrewChoiceData(c, CrewJobRules.DeclineReasonTitle(c))).ToList(),
            CrewJobRules.Questions.Select(c => new CrewChoiceData(c, CrewJobRules.QuestionTitle(c))).ToList(),
            Assignable(ctx).Select(w => new CrewAssignableWorkerData(w.Id, w.GivenName, w.RoleName)).ToList(),
            CrewJobRules.MaxNoteLength, note);
    }

    private static string Title(string code)
    {
        var t = VendorRules.CategoryTitle(code);
        if (!string.Equals(t, code, StringComparison.Ordinal)) return t;
        var words = code.Replace('_', ' ').ToLowerInvariant();
        return words.Length == 0 ? code : char.ToUpperInvariant(words[0]) + words[1..];
    }
}
