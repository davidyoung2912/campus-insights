using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>One case, for callers that must not be able to change anything.</summary>
public interface ICaseReader
{
    Task<CaseDetail> GetAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CancellationToken ct);
    Task<IReadOnlyList<CaseSummary>> ListAsync(UserRecord user, bool closed, Guid? propertyId, string? subjectType, Guid? subjectId, CancellationToken ct);
}

public interface ICaseService : ICaseReader
{
    Task<CaseOptions> OptionsAsync(UserRecord user, CancellationToken ct);
    Task<IReadOnlyList<CaseLinkData>> LinkableAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CancellationToken ct);
    Task<CaseDetail> CreateAsync(UserRecord user, IReadOnlySet<string> have, CaseCreateRequest request, CancellationToken ct);
    Task<CaseDetail> UpdateAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseUpdateRequest request, CancellationToken ct);
    Task<CaseDetail> StageAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseStageRequest request, CancellationToken ct);
    Task<CaseDetail> OfferLeadAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseLeadRequest request, CancellationToken ct);
    Task<CaseDetail> AnswerLeadAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, bool accept, string? reason, CancellationToken ct);
    Task<CaseDetail> LinkAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseLinkRequest request, CancellationToken ct);
    Task<CaseDetail> UnlinkAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, string subjectType, Guid subjectId, CancellationToken ct);
    Task<CaseDetail> AddParticipantAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseParticipantRequest request, CancellationToken ct);
    Task<CaseDetail> RemoveParticipantAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, Guid userId, CancellationToken ct);
}

/// <summary>Cases (collaboration C3b, CAS-01..08). A case grants nothing: every link is asked of the record's own rule, and what a reader may not see is only counted (CAS-06).</summary>
public sealed class CaseService(ICaseStore store, IThreadStore records, IClock clock, IAuditLog audit) : ICaseService
{
    public async Task<CaseOptions> OptionsAsync(UserRecord user, CancellationToken ct) => new(
        await store.PropertiesAsync(user.Id, clock.UtcNow, ct),
        CaseRules.Templates.Select(t => new CaseTemplateData(t.Code, t.Label, t.Title, t.Duties)).ToList(),
        ResponsibilityRules.Duties.Select(d => new CaseDuty(d.Code, d.Label)).ToList());

    public async Task<IReadOnlyList<CaseSummary>> ListAsync(UserRecord user, bool closed, Guid? propertyId, string? subjectType, Guid? subjectId, CancellationToken ct)
    {
        var containing = subjectType is not null && subjectId is { } id ? new CaseLinkRef(subjectType, id) : null;
        var rows = await store.ListAsync(user.Id, clock.UtcNow, closed, propertyId, containing, ct);
        return rows.Select(r => new CaseSummary(r.CaseId, r.Title, r.PropertyId, r.PropertyName, r.StageCode, r.LeadName, r.StandsText, r.TurnName, r.NextDate,
            r.LeadUserKey == user.Id, r.OfferedUserKey == user.Id, r.OpenBlockers, r.OpenedAtUtc, r.ClosedAtUtc)).ToList();
    }

    public async Task<CaseDetail> GetAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CancellationToken ct)
    {
        var row = await RowAsync(user, caseId, ct);
        var links = await store.LinksAsync(row.CaseKey, ct);
        var shown = new List<CaseLinkData>();
        foreach (var link in links)
        {
            if (await RecordAsync(user, have, link, ct) is not { } record) continue;
            shown.Add(new CaseLinkData(link.SubjectType, link.SubjectId, record.Title, await store.StatusAsync(link, ct), RouteTo(link, record)));
        }
        var visible = shown.Select(x => new CaseLinkRef(x.SubjectType, x.SubjectId)).ToList();
        var participants = await store.ParticipantsAsync(row.CaseKey, ct);
        var canEdit = have.Contains(PermissionCodes.ActionsWrite);
        var people = canEdit ? await store.PeopleAsync(row.PropertyKey, clock.UtcNow, PermissionCodes.PortfolioRead, ct) : [];
        return new CaseDetail(row.CaseId, row.Title, row.PropertyId, row.PropertyName, row.StageCode, row.LeadId, row.LeadName, row.LeadUserKey == user.Id, row.OfferedName, row.OfferedUserKey == user.Id,
            row.StandsText, row.TurnUserId, row.TurnName, row.NextDate, row.CauseText, row.IsCauseUnknown, row.OutcomeCode, row.OutcomeText, row.StakeAmount, row.StakeBasisText, row.CurrencyCode,
            row.OpenedAtUtc, row.ClosedAtUtc, canEdit, shown, links.Count - shown.Count, participants, await store.TimelineAsync(row.CaseKey, visible, ct), people);
    }

    public async Task<IReadOnlyList<CaseLinkData>> LinkableAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CancellationToken ct)
    {
        var row = await RowAsync(user, caseId, ct);
        var rows = await store.CandidatesAsync(user.Id, row.PropertyKey, row.CaseKey, ct);
        return rows.Where(x => x.SubjectType switch
            {
                ThreadSubjects.Review => ReviewCatalog.All.FirstOrDefault(r => r.Code == x.ReviewCode) is { } review && have.Contains(review.ReadPermission),
                ThreadSubjects.Finding => have.Contains(PermissionCodes.MycroftRead),
                _ => true,
            })
            .Select(x => new CaseLinkData(x.SubjectType, x.SubjectId, x.Title, null, "")).ToList();
    }

    public async Task<CaseDetail> CreateAsync(UserRecord user, IReadOnlySet<string> have, CaseCreateRequest r, CancellationToken ct)
    {
        var template = r.TemplateCode is null ? null : CaseRules.Templates.FirstOrDefault(t => t.Code == r.TemplateCode) ?? throw Invalid("templateCode", "Choose a template from the list.");
        var sourceType = r.SourceType ?? "SCRATCH";
        if (!CaseRules.Sources.Contains(sourceType)) throw Invalid("sourceType", "Choose where this came from.");
        var duties = r.DutyCodes?.Distinct().ToList() ?? [];
        if (duties.Any(d => !ResponsibilityRules.IsDuty(d))) throw Invalid("dutyCodes", "Choose teams from the list.");

        // A case opened from a record takes its property from that record and links it.
        CaseLinkRef? source = null;
        ThreadSubject? record = null;
        var propertyId = r.PropertyId;
        if (sourceType is not ("SCRATCH" or "FIGURE"))
        {
            if (r.SourceId is not { } sourceId) throw Invalid("sourceId", "Choose the record to start from.");
            source = new CaseLinkRef(sourceType, sourceId);
            record = await RecordAsync(user, have, source, ct) ?? throw ApiException.NotFound();
            propertyId = record.PropertyId ?? throw Invalid("sourceId", "That record belongs to no property, so a case cannot start from it.");
        }
        if (propertyId is not { } property) throw Invalid("propertyId", "Choose a property.");
        var key = await store.PropertyKeyAsync(user.Id, clock.UtcNow, property, ct) ?? throw Invalid("propertyId", "Choose one of your properties.");
        var title = CaseRules.Text(r.Title, CaseRules.MaxTitle) ?? throw Invalid("title", $"Give a title of up to {CaseRules.MaxTitle} characters.");

        var id = await store.CreateAsync(user.Id, clock.UtcNow, new NewCase(key, title, template?.Code, sourceType, source, duties), ct);
        await audit.WriteAsync(user.ExternalSubject, "CASE_OPENED", "CASE", id, AuditOutcome.Success, new { sourceType, template = template?.Code }, ct);
        return await GetAsync(user, have, id, ct);
    }

    public async Task<CaseDetail> UpdateAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseUpdateRequest r, CancellationToken ct)
    {
        var row = await OpenAsync(user, caseId, ct);
        var title = CaseRules.Text(r.Title, CaseRules.MaxTitle) ?? throw Invalid("title", $"Give a title of up to {CaseRules.MaxTitle} characters.");
        var stands = string.IsNullOrWhiteSpace(r.Stands) ? null : CaseRules.Text(r.Stands, CaseRules.MaxStands) ?? throw Invalid("stands", $"Keep it to {CaseRules.MaxStands} characters.");
        if (r.NextDate is { } next && next != row.NextDate && next < clock.Today) throw Invalid("nextDate", "That date has passed.");
        if (CaseRules.StakeProblem(r.StakeAmount, r.StakeBasis) is { } problem) throw Invalid("stakeAmount", problem);
        long? turn = null;
        if (r.TurnUserId is { } turnId)
            turn = await store.PersonKeyAsync(row.PropertyKey, clock.UtcNow, PermissionCodes.PortfolioRead, turnId, ct) ?? throw Invalid("turnUserId", "Choose someone who can see this property.");
        await store.UpdateAsync(user.Id, clock.UtcNow, row, r with { Title = title, Stands = stands, StakeBasis = r.StakeAmount is null ? null : r.StakeBasis!.Trim() }, turn, ct);
        return await DoneAsync(user, have, caseId, "CASE_UPDATED", null, ct);
    }

    public async Task<CaseDetail> StageAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseStageRequest r, CancellationToken ct)
    {
        var row = await RowAsync(user, caseId, ct);
        var cause = string.IsNullOrWhiteSpace(r.Cause) ? row.CauseText : CaseRules.Text(r.Cause, CaseRules.MaxCause) ?? throw Invalid("cause", $"Keep the cause to {CaseRules.MaxCause} characters.");
        var unknown = string.IsNullOrWhiteSpace(r.Cause) && (r.CauseUnknown || row.IsCauseUnknown);
        if (CaseRules.StageProblem(row.StageCode, r.Stage, cause is not null, unknown, r.Outcome) is { } problem) throw Invalid("stage", problem);
        var closing = r.Stage == CaseRules.Closed;
        var outcomeText = !closing || string.IsNullOrWhiteSpace(r.OutcomeText) ? null : CaseRules.Text(r.OutcomeText, CaseRules.MaxCause) ?? throw Invalid("outcomeText", $"Keep it to {CaseRules.MaxCause} characters.");
        await store.StageAsync(user.Id, clock.UtcNow, row, new CaseStageChange(r.Stage!, unknown ? null : cause, unknown, closing ? r.Outcome : null, outcomeText), ct);
        return await DoneAsync(user, have, caseId, "CASE_STAGE", new { from = row.StageCode, to = r.Stage }, ct);
    }

    public async Task<CaseDetail> OfferLeadAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseLeadRequest r, CancellationToken ct)
    {
        var row = await OpenAsync(user, caseId, ct);
        if (await store.OfferAsync(user.Id, clock.UtcNow, row, r.UserId, ct) != CaseWrite.Ok) throw Invalid("userId", "Choose someone else who can work on this property.");
        return await DoneAsync(user, have, caseId, "CASE_LEAD_OFFERED", new { userId = r.UserId }, ct);
    }

    public async Task<CaseDetail> AnswerLeadAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, bool accept, string? reason, CancellationToken ct)
    {
        var row = await OpenAsync(user, caseId, ct);
        if (row.OfferedUserKey != user.Id) throw ApiException.Conflict("This case is not being handed to you.");
        var why = accept ? null : ResponsibilityRules.Reason(reason) ?? throw Invalid("reason", $"Say why, in {ResponsibilityRules.MinReasonLength} to {ResponsibilityRules.MaxReasonLength} characters.");
        await store.AnswerOfferAsync(user.Id, clock.UtcNow, row, accept, why, ct);
        return await DoneAsync(user, have, caseId, accept ? "CASE_LEAD_ACCEPTED" : "CASE_LEAD_RETURNED", null, ct);
    }

    public async Task<CaseDetail> LinkAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseLinkRequest r, CancellationToken ct)
    {
        var row = await OpenAsync(user, caseId, ct);
        if (r.SubjectType is null || !CaseRules.LinkTypes.Contains(r.SubjectType)) throw Invalid("subjectType", "That kind of record cannot be added to a case.");
        var link = new CaseLinkRef(r.SubjectType, r.SubjectId);
        var record = await RecordAsync(user, have, link, ct) ?? throw ApiException.NotFound();
        if (record.PropertyId != row.PropertyId) throw Invalid("subjectId", "That record belongs to another property.");
        var result = await store.LinkAsync(user.Id, clock.UtcNow, row, link, ct);
        if (result == CaseWrite.Exists) throw ApiException.Conflict("That is already on the case.");
        if (result == CaseWrite.Full) throw ApiException.Conflict($"A case holds at most {CaseRules.MaxLinks} records.");
        return await DoneAsync(user, have, caseId, "CASE_LINKED", new { r.SubjectType, r.SubjectId }, ct);
    }

    public async Task<CaseDetail> UnlinkAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, string subjectType, Guid subjectId, CancellationToken ct)
    {
        var row = await OpenAsync(user, caseId, ct);
        var link = new CaseLinkRef(subjectType, subjectId);
        // A record the person cannot see cannot be taken off by them either.
        if (await RecordAsync(user, have, link, ct) is null || !await store.UnlinkAsync(user.Id, clock.UtcNow, row, link, ct)) throw ApiException.NotFound();
        return await DoneAsync(user, have, caseId, "CASE_UNLINKED", new { subjectType, subjectId }, ct);
    }

    public async Task<CaseDetail> AddParticipantAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, CaseParticipantRequest r, CancellationToken ct)
    {
        var row = await OpenAsync(user, caseId, ct);
        if (!ResponsibilityRules.IsDuty(r.DutyCode)) throw Invalid("dutyCode", "Choose a team from the list.");
        var result = await store.AddParticipantAsync(user.Id, clock.UtcNow, row, r.UserId, r.DutyCode!, ct);
        if (result == CaseWrite.NoPerson) throw Invalid("userId", "Choose someone who can see this property.");
        if (result == CaseWrite.Exists) throw ApiException.Conflict("That person is already on the case.");
        if (result == CaseWrite.Full) throw ApiException.Conflict($"A case holds at most {CaseRules.MaxParticipants} people.");
        return await DoneAsync(user, have, caseId, "CASE_PERSON_ADDED", new { userId = r.UserId }, ct);
    }

    public async Task<CaseDetail> RemoveParticipantAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, Guid userId, CancellationToken ct)
    {
        var row = await OpenAsync(user, caseId, ct);
        if (!await store.RemoveParticipantAsync(user.Id, clock.UtcNow, row, userId, ct)) throw ApiException.NotFound();
        return await DoneAsync(user, have, caseId, "CASE_PERSON_REMOVED", new { userId }, ct);
    }

    private async Task<CaseDetail> DoneAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, string code, object? detail, CancellationToken ct)
    {
        // Titles, causes and reasons are not copied into the audit event.
        await audit.WriteAsync(user.ExternalSubject, code, "CASE", caseId, AuditOutcome.Success, detail, ct);
        return await GetAsync(user, have, caseId, ct);
    }

    private async Task<CaseFileRow> RowAsync(UserRecord user, Guid caseId, CancellationToken ct) =>
        await store.FindAsync(user.Id, clock.UtcNow, caseId, ct) ?? throw ApiException.NotFound();

    /// <summary>A closed case is changed only by reopening it.</summary>
    private async Task<CaseFileRow> OpenAsync(UserRecord user, Guid caseId, CancellationToken ct)
    {
        var row = await RowAsync(user, caseId, ct);
        return row.StageCode == CaseRules.Closed ? throw ApiException.Conflict("A closed case cannot be changed. Reopen it first.") : row;
    }

    private async Task<ThreadSubject?> RecordAsync(UserRecord user, IReadOnlySet<string> have, CaseLinkRef link, CancellationToken ct)
    {
        if (!CaseRules.LinkTypes.Contains(link.SubjectType)) return null;
        var record = await records.SubjectAsync(user.Id, clock.UtcNow, link.SubjectType, link.SubjectId, ct);
        return record is not null && have.Contains(record.Permission) ? record : null;
    }

    private static string RouteTo(CaseLinkRef link, ThreadSubject record) => link.SubjectType switch
    {
        ThreadSubjects.Exception => $"/work/exceptions/{link.SubjectId:D}",
        ThreadSubjects.Finding => $"/findings/{link.SubjectId:D}",
        ThreadSubjects.Action => $"/work/actions/{link.SubjectId:D}",
        ThreadSubjects.Review => $"/reviews/{record.ReviewCode}",
        ThreadSubjects.Note => $"/me/team?propertyId={record.PropertyId:D}&note={link.SubjectId:D}",
        _ => "/crew-review",
    };

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
