using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Saved answers, read only.</summary>
public interface IKnowledgeReader
{
    Task<KnowledgeList> ListAsync(UserRecord user, IReadOnlySet<string> have, Guid? propertyId, string? dutyCode, string? playbookCode, Guid? noteId, CancellationToken ct);
}

public interface IKnowledgeService : IKnowledgeReader
{
    Task<KnowledgeNoteData> SaveAsync(UserRecord user, IReadOnlySet<string> have, Guid? noteId, KnowledgeSaveRequest request, CancellationToken ct);
    Task<KnowledgeNoteData> RetireAsync(UserRecord user, IReadOnlySet<string> have, Guid noteId, CancellationToken ct);
    Task<IReadOnlyList<KnowledgeHit>> EarlierAsync(UserRecord user, IReadOnlySet<string> have, string? question, CancellationToken ct);
    Task<IReadOnlyList<KnowledgeHit>> SearchAsync(UserRecord user, IReadOnlySet<string> have, string? query, CancellationToken ct);
    Task<IReadOnlyList<SeenBeforeCase>> SeenBeforeAsync(UserRecord user, Guid caseId, CancellationToken ct);
    Task<IReadOnlyList<SavedCaseTemplate>> TemplatesAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct);
    Task<IReadOnlyList<SavedCaseTemplate>> ProposeTemplateAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, SaveCaseTemplateRequest request, CancellationToken ct);
    Task<IReadOnlyList<SavedCaseTemplate>> DecideTemplateAsync(UserRecord user, IReadOnlySet<string> have, Guid templateId, DecideCaseTemplateRequest request, CancellationToken ct);
    Task<int> SweepAsync(CancellationToken ct);
}

/// <summary>
/// Saved answers, search and earlier cases (collaboration C10, KNW-01..04, MEM-02, MEM-03). Nothing is shown that the person could not open on its own screen: conversations are asked of the
/// thread store record by record, decisions and announcements of their own stores. No text goes into the audit log.
/// </summary>
public sealed class KnowledgeService(IKnowledgeStore store, ICaseStore cases, IThreadStore threads, IDecisionAskStore decisions, IAnnouncementStore announcements, IAuditLog audit, IClock clock) : IKnowledgeService
{
    private const int MaxTemplateLabel = 80;
    private const int MaxConversationCandidates = 100;

    private static bool ManagesCompany(IReadOnlySet<string> have) => have.Contains(PermissionCodes.ResponsibilityManage);

    public async Task<KnowledgeList> ListAsync(UserRecord user, IReadOnlySet<string> have, Guid? propertyId, string? dutyCode, string? playbookCode, Guid? noteId, CancellationToken ct)
    {
        var rows = await store.NotesAsync(user.Id, clock.UtcNow, propertyId, dutyCode, playbookCode, noteId, ManagesCompany(have), ct);
        var properties = await cases.PropertiesAsync(user.Id, clock.UtcNow, ct);
        return new KnowledgeList(rows.Select(r => Data(user, have, r)).ToList(), properties.Select(p => new KnowledgeProperty(p.PropertyId, p.Name)).ToList(),
            have.Contains(PermissionCodes.ActionsWrite), ManagesCompany(have));
    }

    public async Task<KnowledgeNoteData> SaveAsync(UserRecord user, IReadOnlySet<string> have, Guid? noteId, KnowledgeSaveRequest r, CancellationToken ct)
    {
        var existing = noteId is { } id ? await ChangeableAsync(user, have, id, ct) : null;
        var review = r.ReviewDate ?? clock.Today.AddDays(KnowledgeRules.DefaultReviewDays);
        if (KnowledgeRules.Problem(r.Title, r.Question, r.Answer, r.DutyCode, review, clock.Today) is { } problem) throw Invalid("title", problem);

        long? propertyKey = null;
        if (r.PropertyId is { } property)
            propertyKey = await store.PropertyKeyAsync(user.Id, clock.UtcNow, property, ct) ?? throw Invalid("propertyId", "Choose one of your properties.");
        else if (!ManagesCompany(have)) throw ApiException.Forbidden("Only someone who manages responsibility can write an answer for the whole company.");

        var playbook = string.IsNullOrWhiteSpace(r.PlaybookCode) ? null : r.PlaybookCode.Trim();
        if (playbook is not null)
        {
            if (propertyKey is not null) throw Invalid("playbookCode", "A page on a playbook step is for the whole company.");
            if (!await store.PlaybookExistsAsync(playbook, ct)) throw Invalid("playbookCode", "Choose a playbook step from the list.");
        }

        // Where it came from is set once, when it is first saved.
        var source = existing?.SourceTypeCode ?? r.SourceType ?? KnowledgeRules.FromScratch;
        var sourceId = existing is null ? r.SourceId : existing.SourcePublicId;
        if (existing is null) await CheckSourceAsync(user, source, sourceId, ct);

        var note = new NewKnowledgeNote(r.Title!.Trim(), r.Question!.Trim(), r.Answer!.Trim(), propertyKey, r.DutyCode, playbook, source, source == KnowledgeRules.FromScratch ? null : sourceId, review);
        Guid saved;
        if (existing is null) saved = await store.AddAsync(user.Id, clock.UtcNow, note, ct);
        else
        {
            await store.UpdateAsync(existing.NoteKey, clock.UtcNow, note, ct);
            saved = existing.Id;
        }
        await audit.WriteAsync(user.ExternalSubject, existing is null ? "ANSWER_SAVED" : "ANSWER_CHANGED", "KNOWLEDGE", saved, AuditOutcome.Success, new { source }, ct);
        return await OneAsync(user, have, saved, ct);
    }

    public async Task<KnowledgeNoteData> RetireAsync(UserRecord user, IReadOnlySet<string> have, Guid noteId, CancellationToken ct)
    {
        var row = await ChangeableAsync(user, have, noteId, ct);
        await store.RetireAsync(row.NoteKey, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "ANSWER_RETIRED", "KNOWLEDGE", noteId, AuditOutcome.Success, null, ct);
        return await OneAsync(user, have, noteId, ct);
    }

    public async Task<IReadOnlyList<KnowledgeHit>> EarlierAsync(UserRecord user, IReadOnlySet<string> have, string? question, CancellationToken ct)
    {
        var words = KnowledgeRules.Words(question);
        if (words.Count == 0) return [];
        var rows = await store.MatchingAsync(user.Id, clock.UtcNow, words.Select(KnowledgeRules.Like).ToList(), KnowledgeRules.MaxHits, ct);
        return rows.OrderByDescending(r => KnowledgeRules.Score(words, r.Title + " " + r.QuestionText + " " + r.AnswerText))
            .Take(KnowledgeRules.MaxEarlier).Select(r => NoteHit(words, r)).ToList();
    }

    public async Task<IReadOnlyList<KnowledgeHit>> SearchAsync(UserRecord user, IReadOnlySet<string> have, string? query, CancellationToken ct)
    {
        var text = query?.Trim() ?? "";
        if (text.Length is < KnowledgeRules.MinQueryLength or > KnowledgeRules.MaxQueryLength)
            throw Invalid("q", $"Search for {KnowledgeRules.MinQueryLength} to {KnowledgeRules.MaxQueryLength} characters.");
        var words = KnowledgeRules.Words(text);
        if (words.Count == 0) return [];
        var patterns = words.Select(KnowledgeRules.Like).ToList();
        var now = clock.UtcNow;

        var hits = (await store.MatchingAsync(user.Id, now, patterns, KnowledgeRules.MaxHits, ct)).Select(r => NoteHit(words, r)).ToList();

        var seen = new HashSet<(string, Guid)>();
        foreach (var message in await threads.SearchAsync(patterns, MaxConversationCandidates, ct))
        {
            if (seen.Count >= KnowledgeRules.MaxHits || !seen.Add((message.SubjectType, message.SubjectId))) continue;
            var subject = await threads.SubjectAsync(user.Id, now, message.SubjectType, message.SubjectId, ct);
            if (subject is null || !have.Contains(subject.Permission)) continue;
            hits.Add(new KnowledgeHit("CONVERSATION", subject.Id, subject.Title, KnowledgeRules.Snippet(words, message.BodyText), DapperThreadStore.RouteTo(subject),
                DateOnly.FromDateTime(message.CreatedAtUtc)));
        }

        hits.AddRange((await decisions.ListAsync(user.Id, now, clock.Today, null, ct))
            .Where(d => KnowledgeRules.Score(words, d.Title + " " + d.QuestionText) > 0)
            .Select(d => new KnowledgeHit("DECISION", d.Id, d.Title, KnowledgeRules.Snippet(words, d.QuestionText), $"/work/decision-requests/{d.Id:D}", d.NeededByDate)));

        if (have.Contains(PermissionCodes.PortfolioRead))
            hits.AddRange((await announcements.ListAsync(user.Id, now, clock.Today, false, ct))
                .Where(a => KnowledgeRules.Score(words, a.Title + " " + a.Body) > 0)
                .Select(a => new KnowledgeHit("ANNOUNCEMENT", a.Id, a.Title, KnowledgeRules.Snippet(words, a.Body), "/work/announcements", a.EffectiveDate)));

        // Best match first, then newest.
        return hits.OrderByDescending(h => KnowledgeRules.Score(words, h.Title + " " + h.Snippet)).ThenByDescending(h => h.Date).Take(KnowledgeRules.MaxHits).ToList();
    }

    public async Task<IReadOnlyList<SeenBeforeCase>> SeenBeforeAsync(UserRecord user, Guid caseId, CancellationToken ct)
    {
        // The case itself must be one the person can open.
        _ = await cases.FindAsync(user.Id, clock.UtcNow, caseId, ct) ?? throw ApiException.NotFound();
        var shape = await store.CaseShapeAsync(caseId, ct) ?? throw ApiException.NotFound();
        var words = KnowledgeRules.Words(shape.Title);
        return (await store.ClosedCasesAsync(user.Id, clock.UtcNow, shape.CaseKey, ct))
            .Select(c => (Case: c, Score: KnowledgeRules.SeenBefore(shape.TemplateCode is not null && c.TemplateCode == shape.TemplateCode, c.SharesLinkType, c.PropertyId == shape.PropertyId,
                KnowledgeRules.Score(words, c.Title))))
            .Where(x => x.Score > 0).OrderByDescending(x => x.Score).ThenByDescending(x => x.Case.ClosedAtUtc).Take(KnowledgeRules.MaxSeenBefore)
            .Select(x => new SeenBeforeCase(x.Case.Id, x.Case.Title, x.Case.PropertyId, x.Case.PropertyName, x.Case.OutcomeCode, x.Case.CauseText, x.Case.OutcomeText, x.Case.ClosedAtUtc))
            .ToList();
    }

    public async Task<IReadOnlyList<SavedCaseTemplate>> TemplatesAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct) =>
        (await store.TemplatesAsync(user.Id, clock.UtcNow, ct)).Select(t => new SavedCaseTemplate(t.Id, t.Label, t.TitleText,
            t.DutyCodesText.Split(',', StringSplitOptions.RemoveEmptyEntries), t.StateCode, t.CaseId, t.ProposedByName, t.ReasonText,
            t.StateCode == "PROPOSED" && t.ProposedByUserKey != user.Id && ManagesCompany(have))).ToList();

    public async Task<IReadOnlyList<SavedCaseTemplate>> ProposeTemplateAsync(UserRecord user, IReadOnlySet<string> have, Guid caseId, SaveCaseTemplateRequest r, CancellationToken ct)
    {
        var row = await cases.FindAsync(user.Id, clock.UtcNow, caseId, ct) ?? throw ApiException.NotFound();
        if (row.StageCode != CaseRules.Closed) throw ApiException.Conflict("Close the case before saving it as a template.");
        var label = CaseRules.Text(r.Label, MaxTemplateLabel) ?? throw Invalid("label", $"Give a name of up to {MaxTemplateLabel} characters.");
        if (!await store.ProposeTemplateAsync(user.Id, clock.UtcNow, row.CaseKey, label, ct)) throw ApiException.Conflict("This case is already saved or waiting for review.");
        await audit.WriteAsync(user.ExternalSubject, "CASE_TEMPLATE_PROPOSED", "CASE", caseId, AuditOutcome.Success, null, ct);
        return await TemplatesAsync(user, have, ct);
    }

    public async Task<IReadOnlyList<SavedCaseTemplate>> DecideTemplateAsync(UserRecord user, IReadOnlySet<string> have, Guid templateId, DecideCaseTemplateRequest r, CancellationToken ct)
    {
        var template = (await store.TemplatesAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(t => t.Id == templateId) ?? throw ApiException.NotFound();
        if (template.ProposedByUserKey == user.Id) throw ApiException.Forbidden("A second person reviews a template.");
        var reason = r.Approve ? null : CaseRules.Text(r.Reason, CaseRules.MaxBasis) ?? throw Invalid("reason", $"Say why, in up to {CaseRules.MaxBasis} characters.");
        if (!await store.DecideTemplateAsync(user.Id, clock.UtcNow, template.TemplateKey, r.Approve, reason, ct)) throw ApiException.Conflict("This template has already been decided.");
        await audit.WriteAsync(user.ExternalSubject, r.Approve ? "CASE_TEMPLATE_APPROVED" : "CASE_TEMPLATE_RETURNED", "CASE_TEMPLATE", templateId, AuditOutcome.Success, null, ct);
        return await TemplatesAsync(user, have, ct);
    }

    public Task<int> SweepAsync(CancellationToken ct) => store.SweepReviewsAsync(clock.UtcNow, clock.Today, ct);

    private async Task CheckSourceAsync(UserRecord user, string source, Guid? sourceId, CancellationToken ct)
    {
        if (!KnowledgeRules.Sources.Contains(source)) throw Invalid("sourceType", "Choose where this came from.");
        if (source == KnowledgeRules.FromScratch) return;
        var id = sourceId ?? throw Invalid("sourceId", "Choose what this came from.");
        var reachable = source == KnowledgeRules.FromCase
            ? await cases.FindAsync(user.Id, clock.UtcNow, id, ct) is not null
            : await store.AnsweredQuestionAsync(user.Id, clock.UtcNow, id, ct);
        if (!reachable) throw ApiException.NotFound();
    }

    private async Task<KnowledgeNoteRow> ChangeableAsync(UserRecord user, IReadOnlySet<string> have, Guid noteId, CancellationToken ct)
    {
        var row = (await store.NotesAsync(user.Id, clock.UtcNow, null, null, null, noteId, ManagesCompany(have), ct)).FirstOrDefault() ?? throw ApiException.NotFound();
        if (row.OwnerUserKey != user.Id && !ManagesCompany(have)) throw ApiException.Forbidden("Only its owner can change this answer.");
        return row.StatusCode == KnowledgeRules.Retired ? throw ApiException.Conflict("A retired answer cannot be changed.") : row;
    }

    private async Task<KnowledgeNoteData> OneAsync(UserRecord user, IReadOnlySet<string> have, Guid noteId, CancellationToken ct) =>
        Data(user, have, (await store.NotesAsync(user.Id, clock.UtcNow, null, null, null, noteId, true, ct)).FirstOrDefault() ?? throw ApiException.NotFound());

    private KnowledgeNoteData Data(UserRecord user, IReadOnlySet<string> have, KnowledgeNoteRow r) =>
        new(r.Id, r.Title, r.QuestionText, r.AnswerText, r.PropertyId, r.PropertyName, r.DutyCode, r.PlaybookCode, r.SourceTypeCode, r.SourcePublicId, r.OwnerId, r.OwnerName, r.ReviewDate,
            r.StatusCode == KnowledgeRules.Current && KnowledgeRules.ReviewDue(r.ReviewDate, clock.Today), r.StatusCode == KnowledgeRules.Retired, r.UpdatedAtUtc,
            r.StatusCode == KnowledgeRules.Current && have.Contains(PermissionCodes.ActionsWrite) && (r.OwnerUserKey == user.Id || ManagesCompany(have)));

    private static KnowledgeHit NoteHit(IReadOnlyList<string> words, KnowledgeNoteRow r) =>
        new("NOTE", r.Id, r.Title, KnowledgeRules.Snippet(words, r.AnswerText), $"/work/answers?note={r.Id:D}", DateOnly.FromDateTime(r.UpdatedAtUtc));

    private static ApiException Invalid(string field, string problem) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [problem] });
}
