using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IConnectObligationService
{
    Task<ConnectObligationsData> RegisterAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct);
    Task<ConnectObligationsData> SubmitEvidenceAsync(UserRecord user, Guid agreementId, Guid? relationshipId, string obligationCode, SubmitConnectEvidenceRequest? request, CancellationToken ct);
    Task<ConnectStaffObligationsData> StaffAsync(UserRecord user, CancellationToken ct);
    Task<ConnectStaffObligationsData> AcceptEvidenceAsync(UserRecord user, Guid evidenceId, CancellationToken ct);
    Task<ConnectStaffObligationsData> ReturnEvidenceAsync(UserRecord user, Guid evidenceId, ReturnConnectEvidenceRequest? request, CancellationToken ct);
    Task<ConnectStaffObligationsData> CreateRecordAsync(UserRecord user, CreateConnectRecordRequest? request, CancellationToken ct);
    Task<ConnectStaffObligationsData> CompleteRecordAsync(UserRecord user, Guid recordId, CancellationToken ct);
}

/// <summary>
/// CON4. A partner person reads the register, calendar and shared records of their own organization's agreements while access is in force and the agreement permits obligations for
/// their role, and may submit evidence (a title and a reference code) where it also permits submitting evidence. Campus staff, through the agreement grant, accept or return
/// submissions with a fixed reason and add minutes, decisions and remediation steps owned on either side. The warehouse is never changed. Every change is audited with codes only.
/// </summary>
public sealed class ConnectObligationService(IConnectStore connect, IConnectObligationStore store, IAuditLog audit, IClock clock) : IConnectObligationService
{
    private const string PartnerNote = "Obligations come from the agreement's record. An obligation is complete only when its evidence is complete too. Evidence you submit is reviewed by Campus staff; accepting it does not by itself complete the obligation.";
    private const string StaffNote = "Accepting evidence is a review note shown to the partner. The obligation's own status and evidence come from the agreement record and are not changed here.";

    private static DateOnly Day(DateTime d) => DateOnly.FromDateTime(d);
    private static DateOnly? Day(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    private static string StateOf(ConnectAgreementRow a, DateOnly today) =>
        ConnectRules.State(a.StatusCode, Day(a.EntitlementEndDate), Day(a.AgreementEndDate), DateOnly.FromDateTime(a.NextReviewDate), today);

    private async Task<ConnectAgreementRow> OwnAgreementAsync(UserRecord user, Guid agreementId, Guid? relationshipId, string action, CancellationToken ct)
    {
        var rows = await connect.LoadOwnAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var a = rows.Agreements.FirstOrDefault(x => x.PublicId == agreementId) ?? throw ApiException.NotFound();
        var state = StateOf(a, clock.Today);
        if (!ConnectRules.InForce(state)) throw ApiException.Forbidden(ConnectRules.Reason(state) ?? "Access under this agreement is not in force.");
        if (!ConnectRules.RoleCanSee(rows.RelationshipRoleCode, ConnectRules.Obligations) || !ConnectRules.Permits(state, a.Entitlements, ConnectRules.Obligations, action))
            throw ApiException.Forbidden("This agreement does not permit that for obligations and your role.");
        return a;
    }

    private bool MaySubmit(ConnectAgreementRow a) => ConnectRules.Permits(StateOf(a, clock.Today), a.Entitlements, ConnectRules.Obligations, ConnectRules.SubmitEvidence);

    public static ConnectObligationsData Build(ConnectAgreementRow a, ConnectObligationBundle b, DateOnly today, bool maySubmit)
    {
        var obligations = b.Obligations.Select(o =>
        {
            var complete = ConnectObligationRules.IsComplete(o.Status, o.EvidenceStatus);
            var subs = b.Evidence.Where(e => e.ObligationCode == o.Code).Select(e => new ConnectEvidenceData(
                e.Id, e.Title, e.ReferenceCode, e.Status, ConnectObligationRules.EvidenceLabel(e.Status), Day(e.SubmittedAtUtc), Day(e.ReviewedAtUtc),
                e.Status == ConnectObligationRules.EvidenceReturned ? ConnectObligationRules.ReasonTitle(e.ReturnReason) : null)).ToList();
            var blocked = ConnectObligationRules.SubmitProblem(complete, subs.Any(s => s.Status == ConnectObligationRules.EvidenceSubmitted));
            var timing = ConnectObligationRules.Timing(Day(o.DueDate), complete, today);
            return new ConnectObligationData(o.Code, o.Name, Day(o.DueDate), o.Status, o.EvidenceStatus, complete, timing, ConnectObligationRules.TimingLabel(timing),
                maySubmit && blocked is null, maySubmit ? blocked : null, subs);
        }).ToList();
        var records = b.Records.Select(k =>
        {
            var timing = k.DueDate is { } d ? ConnectObligationRules.Timing(Day(d), k.Status == ConnectObligationRules.RecordDone, today) : (k.Status == ConnectObligationRules.RecordDone ? ConnectObligationRules.Done : ConnectObligationRules.Upcoming);
            return new ConnectRecordData(k.Id, k.Kind, ConnectObligationRules.KindTitle(k.Kind), k.ObligationCode, k.Title, k.OwnerSide, ConnectObligationRules.OwnerTitle(k.OwnerSide),
                Day(k.DueDate), k.Note, k.Status, timing, ConnectObligationRules.TimingLabel(timing), Day(k.CreatedAtUtc), Day(k.DoneAtUtc));
        }).ToList();
        var calendar = obligations.Where(o => !o.IsComplete).Select(o => new ConnectCalendarItemData(o.DueDate, "OBLIGATION", o.Name, o.Code, null, o.Timing, o.TimingLabel))
            .Concat(records.Where(k => k.Status == ConnectObligationRules.RecordOpen && k.DueDate is not null)
                .Select(k => new ConnectCalendarItemData(k.DueDate!.Value, "RECORD", k.Title, k.KindTitle, k.OwnerSide, k.Timing, k.TimingLabel)))
            .OrderBy(i => i.Date).ThenBy(i => i.Title, StringComparer.Ordinal).ToList();
        var counts = new ConnectObligationCountsData(obligations.Count, obligations.Count(o => o.IsComplete), obligations.Count(o => o.Timing == ConnectObligationRules.Overdue),
            obligations.Count(o => o.Timing == ConnectObligationRules.DueSoon), obligations.Sum(o => o.Submissions.Count(s => s.Status == ConnectObligationRules.EvidenceSubmitted)),
            records.Count(k => k.Status == ConnectObligationRules.RecordOpen));
        return new ConnectObligationsData(a.PublicId, a.AgreementCode, today, counts, obligations, records, calendar, PartnerNote);
    }

    public async Task<ConnectObligationsData> RegisterAsync(UserRecord user, Guid agreementId, Guid? relationshipId, CancellationToken ct)
    {
        var a = await OwnAgreementAsync(user, agreementId, relationshipId, ConnectRules.View, ct);
        var bundles = await store.LoadAsync([agreementId], ct);
        return Build(a, bundles[agreementId], clock.Today, MaySubmit(a));
    }

    public async Task<ConnectObligationsData> SubmitEvidenceAsync(UserRecord user, Guid agreementId, Guid? relationshipId, string obligationCode, SubmitConnectEvidenceRequest? request, CancellationToken ct)
    {
        var a = await OwnAgreementAsync(user, agreementId, relationshipId, ConnectRules.SubmitEvidence, ct);
        if (ConnectObligationRules.TitleProblem(request?.Title) is { } tp) throw Bad("title", tp);
        if (ConnectObligationRules.ReferenceProblem(request?.ReferenceCode) is { } rp) throw Bad("referenceCode", rp);
        var result = await store.AddEvidenceAsync(user.Id, clock.UtcNow, agreementId, obligationCode, request!.Title!.Trim(), request.ReferenceCode!.Trim(), ct);
        if (result == PartnerResult.NotFound) throw ApiException.NotFound();
        if (result == PartnerResult.Conflict) throw ApiException.Conflict("This obligation is complete, or evidence for it is already waiting for review.");
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_EVIDENCE_SUBMITTED", "ConnectAgreement", agreementId, AuditOutcome.Success, new { obligation = obligationCode }, ct);
        var bundles = await store.LoadAsync([agreementId], ct);
        return Build(a, bundles[agreementId], clock.Today, MaySubmit(a));
    }

    public async Task<ConnectStaffObligationsData> StaffAsync(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var agreements = await connect.ListScopedAsync(user.Id, clock.UtcNow, ct);
        var bundles = await store.LoadAsync(agreements.Select(a => a.PublicId).ToList(), ct);
        var data = agreements.Select(a =>
        {
            var state = StateOf(a, today);
            var problem = !ConnectRules.InForce(state) ? ConnectRules.Reason(state) ?? "Access under this agreement is not in force."
                : ConnectRules.Permits(state, a.Entitlements, ConnectRules.Obligations, ConnectRules.View) ? null : "This agreement does not permit obligations.";
            return new ConnectStaffObligationAgreementData(a.PublicId, a.OrganizationName, a.AgreementCode, a.PropertyName, state, ConnectRules.StateLabel(state), problem is null, problem,
                Build(a, bundles[a.PublicId], today, false) with { Note = StaffNote });
        }).ToList();
        return new ConnectStaffObligationsData(today, data, StaffNote);
    }

    public async Task<ConnectStaffObligationsData> AcceptEvidenceAsync(UserRecord user, Guid evidenceId, CancellationToken ct) => await ReviewAsync(user, evidenceId, null, "CONNECT_EVIDENCE_ACCEPTED", ct);

    public async Task<ConnectStaffObligationsData> ReturnEvidenceAsync(UserRecord user, Guid evidenceId, ReturnConnectEvidenceRequest? request, CancellationToken ct)
    {
        if (request?.Reason is null || !ConnectObligationRules.ReturnReasons.Contains(request.Reason)) throw Bad("reason", "Choose why it is being sent back.");
        return await ReviewAsync(user, evidenceId, request.Reason, "CONNECT_EVIDENCE_RETURNED", ct);
    }

    private async Task<ConnectStaffObligationsData> ReviewAsync(UserRecord user, Guid evidenceId, string? reason, string auditAction, CancellationToken ct)
    {
        var r = await store.ReviewEvidenceAsync(user.Id, clock.UtcNow, evidenceId, reason, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict("Only evidence waiting for review can be accepted or sent back.");
        await audit.WriteAsync(user.ExternalSubject, auditAction, "ConnectEvidence", evidenceId, AuditOutcome.Success, new { reason }, ct);
        return await StaffAsync(user, ct);
    }

    public async Task<ConnectStaffObligationsData> CreateRecordAsync(UserRecord user, CreateConnectRecordRequest? request, CancellationToken ct)
    {
        if (request?.AgreementId is not { } agreementId) throw Bad("agreementId", "Choose an agreement.");
        if (ConnectObligationRules.RecordProblem(request.Kind, request.OwnerSide) is { } kp) throw Bad("kind", kp);
        if (ConnectObligationRules.TitleProblem(request.Title) is { } tp) throw Bad("title", tp);
        if (ConnectObligationRules.NoteProblem(request.Note) is { } np) throw Bad("note", np);
        var a = (await connect.ListScopedAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(x => x.PublicId == agreementId) ?? throw ApiException.NotFound();
        var state = StateOf(a, clock.Today);
        if (!ConnectRules.InForce(state)) throw ApiException.Conflict(ConnectRules.Reason(state) ?? "Access under this agreement is not in force.");
        if (!ConnectRules.Permits(state, a.Entitlements, ConnectRules.Obligations, ConnectRules.View)) throw ApiException.Conflict("This agreement does not permit obligations.");
        var row = new ConnectRecordRow
        {
            Kind = request.Kind!, OwnerSide = request.OwnerSide!, Title = request.Title!.Trim(), Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            ObligationCode = string.IsNullOrWhiteSpace(request.ObligationCode) ? null : request.ObligationCode.Trim(), DueDate = request.DueDate?.ToDateTime(TimeOnly.MinValue),
        };
        var r = await store.AddRecordAsync(user.Id, clock.UtcNow, agreementId, row, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_RECORD_CREATED", "ConnectAgreement", agreementId, AuditOutcome.Success, new { kind = row.Kind, owner = row.OwnerSide }, ct);
        return await StaffAsync(user, ct);
    }

    public async Task<ConnectStaffObligationsData> CompleteRecordAsync(UserRecord user, Guid recordId, CancellationToken ct)
    {
        var r = await store.CompleteRecordAsync(user.Id, clock.UtcNow, recordId, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict("This record is already done.");
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_RECORD_DONE", "ConnectRecord", recordId, AuditOutcome.Success, new { }, ct);
        return await StaffAsync(user, ct);
    }
}
