using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class KnowledgeNoteRow
{
    public long NoteKey { get; set; }
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string QuestionText { get; set; } = "";
    public string AnswerText { get; set; } = "";
    public Guid? PropertyId { get; set; }
    public string? PropertyName { get; set; }
    public string? DutyCode { get; set; }
    public string? PlaybookCode { get; set; }
    public string SourceTypeCode { get; set; } = "";
    public Guid? SourcePublicId { get; set; }
    public long OwnerUserKey { get; set; }
    public Guid OwnerId { get; set; }
    public string OwnerName { get; set; } = "";
    public DateOnly ReviewDate { get; set; }
    public string StatusCode { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed record NewKnowledgeNote(string Title, string Question, string Answer, long? PropertyKey, string? DutyCode, string? PlaybookCode, string SourceType, Guid? SourceId, DateOnly ReviewDate);

public sealed class ClosedCaseRow
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string? TemplateCode { get; set; }
    public string? OutcomeCode { get; set; }
    public string? CauseText { get; set; }
    public string? OutcomeText { get; set; }
    public DateTime ClosedAtUtc { get; set; }
    public bool SharesLinkType { get; set; }
}

public sealed class CaseShape
{
    public long CaseKey { get; set; }
    public Guid PropertyId { get; set; }
    public string Title { get; set; } = "";
    public string? TemplateCode { get; set; }
}

public sealed class SavedTemplateRow
{
    public long TemplateKey { get; set; }
    public Guid Id { get; set; }
    public string Label { get; set; } = "";
    public string TitleText { get; set; } = "";
    public string DutyCodesText { get; set; } = "";
    public string StateCode { get; set; } = "";
    public Guid CaseId { get; set; }
    public long ProposedByUserKey { get; set; }
    public string ProposedByName { get; set; } = "";
    public string? ReasonText { get; set; }
}

public interface IKnowledgeStore
{
    /// <summary>Company-wide answers and those at properties the person sees. Retired ones only for their owner or with `all`.</summary>
    Task<IReadOnlyList<KnowledgeNoteRow>> NotesAsync(long userKey, DateTime now, Guid? propertyId, string? dutyCode, string? playbookCode, Guid? noteId, bool all, CancellationToken ct);
    /// <summary>Current answers holding any of the words, newest first.</summary>
    Task<IReadOnlyList<KnowledgeNoteRow>> MatchingAsync(long userKey, DateTime now, IReadOnlyList<string> patterns, int take, CancellationToken ct);
    Task<long?> PropertyKeyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct);
    Task<bool> PlaybookExistsAsync(string code, CancellationToken ct);
    /// <summary>The answered question is at a property the person sees.</summary>
    Task<bool> AnsweredQuestionAsync(long userKey, DateTime now, Guid questionId, CancellationToken ct);
    Task<Guid> AddAsync(long userKey, DateTime now, NewKnowledgeNote note, CancellationToken ct);
    Task UpdateAsync(long noteKey, DateTime now, NewKnowledgeNote note, CancellationToken ct);
    Task RetireAsync(long noteKey, DateTime now, CancellationToken ct);
    /// <summary>Tells the owner of each answer past its review date, once for that date.</summary>
    Task<int> SweepReviewsAsync(DateTime now, DateOnly today, CancellationToken ct);

    Task<CaseShape?> CaseShapeAsync(Guid caseId, CancellationToken ct);
    /// <summary>Closed cases, other than this one, at properties the person sees.</summary>
    Task<IReadOnlyList<ClosedCaseRow>> ClosedCasesAsync(long userKey, DateTime now, long caseKey, CancellationToken ct);

    Task<IReadOnlyList<SavedTemplateRow>> TemplatesAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>False when the case already has a template proposed or approved.</summary>
    Task<bool> ProposeTemplateAsync(long userKey, DateTime now, long caseKey, string label, CancellationToken ct);
    Task<bool> DecideTemplateAsync(long userKey, DateTime now, long templateKey, bool approve, string? reason, CancellationToken ct);
}

public sealed class DapperKnowledgeStore(IDbConnectionFactory db, ICommHub hub) : IKnowledgeStore
{
    private const string Columns = """
        SELECT n.KnowledgeNoteKey AS NoteKey, n.PublicId AS Id, n.Title, n.QuestionText, n.AnswerText, p.PublicId AS PropertyId, p.PropertyName, n.DutyCode, n.PlaybookCode,
          n.SourceTypeCode, n.SourcePublicId, n.OwnerUserKey, o.PublicId AS OwnerId, o.DisplayName AS OwnerName, n.ReviewDate, n.StatusCode, n.UpdatedAtUtc
        FROM app.KnowledgeNote n
        JOIN app.AppUser o ON o.AppUserKey = n.OwnerUserKey
        LEFT JOIN dw.DimProperty p ON p.PropertyKey = n.PropertyKey
        WHERE (n.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) a WHERE a.PropertyKey = n.PropertyKey))
        """;

    private static KnowledgeNoteRow Fix(KnowledgeNoteRow r)
    {
        r.UpdatedAtUtc = DateTime.SpecifyKind(r.UpdatedAtUtc, DateTimeKind.Utc);
        return r;
    }

    public async Task<IReadOnlyList<KnowledgeNoteRow>> NotesAsync(long userKey, DateTime now, Guid? propertyId, string? dutyCode, string? playbookCode, Guid? noteId, bool all, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var sql = "SELECT TOP (200) x.* FROM (" + Columns + """
              AND (@all = 1 OR n.StatusCode = N'CURRENT' OR n.OwnerUserKey = @userKey)
              AND (@propertyId IS NULL OR p.PublicId = @propertyId OR n.PropertyKey IS NULL)
              AND (@dutyCode IS NULL OR n.DutyCode = @dutyCode)
              AND (@playbookCode IS NULL OR n.PlaybookCode = @playbookCode)
              AND (@noteId IS NULL OR n.PublicId = @noteId)) x
            ORDER BY x.UpdatedAtUtc DESC, x.NoteKey DESC
            """;
        return (await c.QueryAsync<KnowledgeNoteRow>(new CommandDefinition(sql, new { userKey, now, propertyId, dutyCode, playbookCode, noteId, all }, cancellationToken: ct))).Select(Fix).ToList();
    }

    public async Task<IReadOnlyList<KnowledgeNoteRow>> MatchingAsync(long userKey, DateTime now, IReadOnlyList<string> patterns, int take, CancellationToken ct)
    {
        if (patterns.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        var args = new DynamicParameters(new { userKey, now, take });
        var any = string.Join(" OR ", patterns.Select((pattern, i) =>
        {
            args.Add("w" + i, pattern);
            return $"x.Title LIKE @w{i} ESCAPE N'\\' OR x.QuestionText LIKE @w{i} ESCAPE N'\\' OR x.AnswerText LIKE @w{i} ESCAPE N'\\'";
        }));
        var sql = $"SELECT TOP (@take) x.* FROM ({Columns} AND n.StatusCode = N'CURRENT') x WHERE {any} ORDER BY x.UpdatedAtUtc DESC, x.NoteKey DESC";
        return (await c.QueryAsync<KnowledgeNoteRow>(new CommandDefinition(sql, args, cancellationToken: ct))).Select(Fix).ToList();
    }

    public async Task<long?> PropertyKeyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            "SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId",
            new { userKey, now, propertyId }, cancellationToken: ct));
    }

    public async Task<bool> PlaybookExistsAsync(string code, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.Playbook WHERE PlaybookCode = @code AND IsActive = 1", new { code }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> AnsweredQuestionAsync(long userKey, DateTime now, Guid questionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.FigureQuestion q JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = q.PropertyKey
            WHERE q.PublicId = @questionId AND q.AnsweredAtUtc IS NOT NULL
            """, new { userKey, now, questionId }, cancellationToken: ct)) > 0;
    }

    public async Task<Guid> AddAsync(long userKey, DateTime now, NewKnowledgeNote n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<Guid>(new CommandDefinition("""
            INSERT app.KnowledgeNote(Title, QuestionText, AnswerText, PropertyKey, DutyCode, PlaybookCode, SourceTypeCode, SourcePublicId, OwnerUserKey, ReviewDate, StatusCode, CreatedByUserKey, CreatedAtUtc, UpdatedAtUtc)
            OUTPUT inserted.PublicId
            VALUES(@Title, @Question, @Answer, @PropertyKey, @DutyCode, @PlaybookCode, @SourceType, @SourceId, @userKey, @ReviewDate, N'CURRENT', @userKey, @now, @now)
            """, new { n.Title, n.Question, n.Answer, n.PropertyKey, n.DutyCode, n.PlaybookCode, n.SourceType, n.SourceId, n.ReviewDate, userKey, now }, cancellationToken: ct));
    }

    public async Task UpdateAsync(long noteKey, DateTime now, NewKnowledgeNote n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.KnowledgeNote SET Title = @Title, QuestionText = @Question, AnswerText = @Answer, PropertyKey = @PropertyKey, DutyCode = @DutyCode, PlaybookCode = @PlaybookCode,
              ReviewDate = @ReviewDate, UpdatedAtUtc = @now
            WHERE KnowledgeNoteKey = @noteKey
            """, new { n.Title, n.Question, n.Answer, n.PropertyKey, n.DutyCode, n.PlaybookCode, n.ReviewDate, noteKey, now }, cancellationToken: ct));
    }

    public async Task RetireAsync(long noteKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.KnowledgeNote SET StatusCode = N'RETIRED', UpdatedAtUtc = @now WHERE KnowledgeNoteKey = @noteKey", new { noteKey, now }, cancellationToken: ct));
    }

    public async Task<int> SweepReviewsAsync(DateTime now, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var due = (await c.QueryAsync<(long OwnerKey, Guid Id, long? PropertyKey, string Title)>(new CommandDefinition("""
            UPDATE app.KnowledgeNote SET ReviewAskedDate = ReviewDate
            OUTPUT inserted.OwnerUserKey, inserted.PublicId, inserted.PropertyKey, inserted.Title
            WHERE StatusCode = N'CURRENT' AND ReviewDate <= @today AND (ReviewAskedDate IS NULL OR ReviewAskedDate <> ReviewDate)
            """, new { today }, tx, cancellationToken: ct))).ToList();
        foreach (var n in due)
            await hub.PublishAsync(c, tx, new CommMessage("KNOWLEDGE_REVIEW_DUE", [n.OwnerKey], "A saved answer of yours is due for review", n.Title, now)
            {
                SubjectId = n.Id, PropertyKey = n.PropertyKey, Route = $"/work/answers?note={n.Id:D}",
            }, ct);
        await tx.CommitAsync(ct);
        return due.Count;
    }

    public async Task<CaseShape?> CaseShapeAsync(Guid caseId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<CaseShape>(new CommandDefinition("""
            SELECT k.CaseFileKey AS CaseKey, p.PublicId AS PropertyId, k.Title, k.TemplateCode
            FROM app.CaseFile k JOIN dw.DimProperty p ON p.PropertyKey = k.PropertyKey WHERE k.PublicId = @caseId
            """, new { caseId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<ClosedCaseRow>> ClosedCasesAsync(long userKey, DateTime now, long caseKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ClosedCaseRow>(new CommandDefinition("""
            SELECT TOP (200) k.PublicId AS Id, k.Title, p.PublicId AS PropertyId, p.PropertyName, k.TemplateCode, k.OutcomeCode, k.CauseText, k.OutcomeText, k.ClosedAtUtc,
              CAST(CASE WHEN EXISTS(SELECT 1 FROM app.CaseLink x JOIN app.CaseLink y ON y.SubjectTypeCode = x.SubjectTypeCode
                    WHERE x.CaseFileKey = k.CaseFileKey AND x.RemovedAtUtc IS NULL AND y.CaseFileKey = @caseKey AND y.RemovedAtUtc IS NULL) THEN 1 ELSE 0 END AS BIT) AS SharesLinkType
            FROM app.CaseFile k
            JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = k.PropertyKey
            JOIN dw.DimProperty p ON p.PropertyKey = k.PropertyKey
            WHERE k.StageCode = N'CLOSED' AND k.CaseFileKey <> @caseKey AND k.ClosedAtUtc IS NOT NULL
            ORDER BY k.ClosedAtUtc DESC
            """, new { userKey, now, caseKey }, cancellationToken: ct))).Select(r => { r.ClosedAtUtc = DateTime.SpecifyKind(r.ClosedAtUtc, DateTimeKind.Utc); return r; }).ToList();
    }

    public async Task<IReadOnlyList<SavedTemplateRow>> TemplatesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // A template from a case the person cannot see is shown only once approved: it carries a title and teams, not the case.
        return (await c.QueryAsync<SavedTemplateRow>(new CommandDefinition("""
            SELECT t.CaseTemplateSavedKey AS TemplateKey, t.PublicId AS Id, t.Label, t.TitleText, t.DutyCodesText, t.StateCode, k.PublicId AS CaseId,
              t.ProposedByUserKey, u.DisplayName AS ProposedByName, t.ReasonText
            FROM app.CaseTemplateSaved t
            JOIN app.CaseFile k ON k.CaseFileKey = t.CaseFileKey
            JOIN app.AppUser u ON u.AppUserKey = t.ProposedByUserKey
            WHERE t.StateCode = N'APPROVED' OR t.ProposedByUserKey = @userKey
              OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) a WHERE a.PropertyKey = k.PropertyKey)
            ORDER BY t.Label, t.CaseTemplateSavedKey
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> ProposeTemplateAsync(long userKey, DateTime now, long caseKey, string label, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT app.CaseTemplateSaved(CaseFileKey, Label, TitleText, DutyCodesText, StateCode, ProposedByUserKey, ProposedAtUtc)
            SELECT k.CaseFileKey, @label, k.Title,
              ISNULL((SELECT STRING_AGG(x.DutyCode, N',') FROM (SELECT DISTINCT p.DutyCode FROM app.CaseParticipant p WHERE p.CaseFileKey = k.CaseFileKey AND p.RemovedAtUtc IS NULL) x), N''),
              N'PROPOSED', @userKey, @now
            FROM app.CaseFile k
            WHERE k.CaseFileKey = @caseKey AND NOT EXISTS(SELECT 1 FROM app.CaseTemplateSaved t WITH (UPDLOCK, HOLDLOCK) WHERE t.CaseFileKey = @caseKey AND t.StateCode IN(N'PROPOSED', N'APPROVED'))
            """, new { userKey, now, caseKey, label }, cancellationToken: ct)) == 1;
    }

    public async Task<bool> DecideTemplateAsync(long userKey, DateTime now, long templateKey, bool approve, string? reason, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.CaseTemplateSaved SET StateCode = @state, ReasonText = @reason, DecidedByUserKey = @userKey, DecidedAtUtc = @now
            WHERE CaseTemplateSavedKey = @templateKey AND StateCode = N'PROPOSED' AND ProposedByUserKey <> @userKey
            """, new { state = approve ? "APPROVED" : "RETURNED", reason, userKey, now, templateKey }, cancellationToken: ct)) == 1;
    }
}
