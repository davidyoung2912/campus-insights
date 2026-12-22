using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record NewFigureQuestion(long PropertyKey, Guid PropertyId, string AnchorKind, string AnchorCode, string RowRef, Guid? AcademicYearId, string? TermType,
    string Text, IReadOnlyList<Guid> UserIds, string? DutyCode, DateOnly RespondBy, string Permission);
public sealed class FigureQuestionRef
{
    public long Key { get; set; }
    public Guid PropertyId { get; set; }
    public long PropertyKey { get; set; }
    public string AnchorKind { get; set; } = "";
    public string AnchorCode { get; set; } = "";
    public long AskedByKey { get; set; }
    public bool Asked { get; set; }
    public bool Answered { get; set; }
}

public interface IFigureQuestionStore
{
    Task<IReadOnlyList<FigureQuestionData>> ListAsync(long userKey, long propertyKey, string anchorKind, string anchorCode, CancellationToken ct);
    /// <summary>The new question's id, or null when nobody asked can see the figure.</summary>
    Task<Guid?> AskAsync(long userKey, DateTime now, NewFigureQuestion question, CancellationToken ct);
    Task<FigureQuestionRef?> FindAsync(long userKey, DateTime now, Guid questionId, CancellationToken ct);
    Task<bool> AnswerAsync(long userKey, DateTime now, Guid questionId, FigureQuestionRef question, string text, CancellationToken ct);
}

public sealed class DapperFigureQuestionStore(IDbConnectionFactory db, ICommHub hub) : IFigureQuestionStore
{
    private sealed class Row
    {
        public long Key { get; set; }
        public Guid Id { get; set; }
        public string AnchorKind { get; set; } = "";
        public string AnchorCode { get; set; } = "";
        public string RowRef { get; set; } = "";
        public Guid? AcademicYearId { get; set; }
        public string? TermType { get; set; }
        public string Text { get; set; } = "";
        public string AskedByName { get; set; } = "";
        public DateTime AskedAtUtc { get; set; }
        public DateOnly RespondBy { get; set; }
        public string? Answer { get; set; }
        public string? AnsweredByName { get; set; }
        public DateTime? AnsweredAtUtc { get; set; }
    }

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    /// <summary>Where the figure is read.</summary>
    private static string Route(string kind, string code, Guid propertyId) =>
        kind == FigureQuestionRules.Review ? $"/reviews/{code}?propertyId={propertyId:D}" : $"/performance/properties/{propertyId:D}";

    public async Task<IReadOnlyList<FigureQuestionData>> ListAsync(long userKey, long propertyKey, string anchorKind, string anchorCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<Row>(new CommandDefinition("""
            SELECT TOP (50) q.FigureQuestionKey AS [Key], q.PublicId AS Id, q.AnchorKindCode AS AnchorKind, q.AnchorCode, q.RowRefText AS RowRef, q.AcademicYearPublicId AS AcademicYearId,
              q.TermTypeCode AS TermType, q.QuestionText AS [Text], a.DisplayName AS AskedByName, q.AskedAtUtc, q.RespondByDate AS RespondBy, q.AnswerText AS Answer, n.DisplayName AS AnsweredByName, q.AnsweredAtUtc
            FROM app.FigureQuestion q JOIN app.AppUser a ON a.AppUserKey = q.AskedByUserKey LEFT JOIN app.AppUser n ON n.AppUserKey = q.AnsweredByUserKey
            WHERE q.PropertyKey = @propertyKey AND q.AnchorKindCode = @anchorKind AND q.AnchorCode = @anchorCode ORDER BY q.FigureQuestionKey DESC
            """, new { propertyKey, anchorKind, anchorCode }, cancellationToken: ct))).ToList();
        if (rows.Count == 0) return [];
        var targets = (await c.QueryAsync<(long Key, string Name, long UserKey)>(new CommandDefinition("""
            SELECT t.FigureQuestionKey, u.DisplayName, t.AppUserKey FROM app.FigureQuestionTarget t JOIN app.AppUser u ON u.AppUserKey = t.AppUserKey
            WHERE t.FigureQuestionKey IN @keys ORDER BY u.DisplayName
            """, new { keys = rows.Select(r => r.Key).ToArray() }, cancellationToken: ct))).ToLookup(t => t.Key);
        return rows.Select(r => new FigureQuestionData(r.Id, r.AnchorKind, r.AnchorCode, r.RowRef, r.AcademicYearId, r.TermType, r.Text, r.AskedByName, Utc(r.AskedAtUtc), r.RespondBy,
            targets[r.Key].Select(t => new FigureTargetData(t.Name, t.UserKey == userKey)).ToList(), r.Answer, r.AnsweredByName, r.AnsweredAtUtc is { } at ? Utc(at) : null,
            r.Answer is null && targets[r.Key].Any(t => t.UserKey == userKey))).ToList();
    }

    public async Task<Guid?> AskAsync(long userKey, DateTime now, NewFigureQuestion q, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var scope = new { propertyKey = q.PropertyKey, now, permission = q.Permission, userKey };
        var people = new List<long>();
        if (q.UserIds.Count > 0)
        {
            var p = new DynamicParameters(scope);
            p.Add("ids", q.UserIds.ToArray());
            var found = (await c.QueryAsync<long>(new CommandDefinition(
                $"SELECT u.AppUserKey FROM app.AppUser u WHERE u.PublicId IN @ids AND u.AppUserKey <> @userKey AND {DapperCaseStore.Staff}", p, tx, cancellationToken: ct))).ToList();
            // Everyone named must be able to see it: nobody is quietly dropped.
            if (found.Count != q.UserIds.Count) return null;
            people.AddRange(found);
        }
        if (q.DutyCode is { } duty)
        {
            var p = new DynamicParameters(scope);
            p.Add("duty", duty);
            var first = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
                $"SELECT TOP (1) u.AppUserKey FROM app.fnDutyCandidates(@propertyKey, @duty, @now) d JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey WHERE u.AppUserKey <> @userKey AND {DapperCaseStore.Staff} ORDER BY d.CandidateRank",
                p, tx, cancellationToken: ct));
            if (first is null) return null;
            if (!people.Contains(first.Value)) people.Add(first.Value);
        }
        if (people.Count == 0) return null;

        var (key, id) = await c.QuerySingleAsync<(long, Guid)>(new CommandDefinition("""
            INSERT app.FigureQuestion(PropertyKey, AnchorKindCode, AnchorCode, RowRefText, AcademicYearPublicId, TermTypeCode, QuestionText, AskedByUserKey, AskedAtUtc, RespondByDate)
            OUTPUT inserted.FigureQuestionKey, inserted.PublicId
            VALUES(@PropertyKey, @AnchorKind, @AnchorCode, @RowRef, @AcademicYearId, @TermType, @Text, @userKey, @now, @RespondBy)
            """, new { q.PropertyKey, q.AnchorKind, q.AnchorCode, q.RowRef, q.AcademicYearId, q.TermType, q.Text, userKey, now, q.RespondBy }, tx, cancellationToken: ct));
        foreach (var person in people)
            await c.ExecuteAsync(new CommandDefinition("INSERT app.FigureQuestionTarget(FigureQuestionKey, AppUserKey) VALUES(@key, @person)", new { key, person }, tx, cancellationToken: ct));
        var from = await c.ExecuteScalarAsync<string>(new CommandDefinition("SELECT DisplayName FROM app.AppUser WHERE AppUserKey = @userKey", new { userKey }, tx, cancellationToken: ct));
        await hub.PublishAsync(c, tx, new CommMessage("FIGURE_QUESTION", people, $"{from} asked you about a figure", q.Text, now)
        {
            SubjectId = id, PropertyKey = q.PropertyKey, Route = Route(q.AnchorKind, q.AnchorCode, q.PropertyId), ActorUserKey = userKey,
        }, ct);
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<FigureQuestionRef?> FindAsync(long userKey, DateTime now, Guid questionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<FigureQuestionRef>(new CommandDefinition("""
            SELECT q.FigureQuestionKey AS [Key], p.PublicId AS PropertyId, q.PropertyKey, q.AnchorKindCode AS AnchorKind, q.AnchorCode, q.AskedByUserKey AS AskedByKey,
              CAST(CASE WHEN EXISTS(SELECT 1 FROM app.FigureQuestionTarget t WHERE t.FigureQuestionKey = q.FigureQuestionKey AND t.AppUserKey = @userKey) THEN 1 ELSE 0 END AS BIT) AS Asked,
              CAST(CASE WHEN q.AnsweredAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Answered
            FROM app.FigureQuestion q JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = q.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = q.PropertyKey
            WHERE q.PublicId = @questionId
            """, new { userKey, now, questionId }, cancellationToken: ct));
    }

    public async Task<bool> AnswerAsync(long userKey, DateTime now, Guid questionId, FigureQuestionRef q, string text, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var n = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.FigureQuestion SET AnswerText = @text, AnsweredByUserKey = @userKey, AnsweredAtUtc = @now WHERE FigureQuestionKey = @Key AND AnsweredAtUtc IS NULL",
            new { text, userKey, now, q.Key }, tx, cancellationToken: ct));
        if (n != 1) return false;
        var from = await c.ExecuteScalarAsync<string>(new CommandDefinition("SELECT DisplayName FROM app.AppUser WHERE AppUserKey = @userKey", new { userKey }, tx, cancellationToken: ct));
        await hub.PublishAsync(c, tx, new CommMessage("FIGURE_ANSWERED", [q.AskedByKey], $"{from} answered your question", text, now)
        {
            SubjectId = questionId, PropertyKey = q.PropertyKey, Route = Route(q.AnchorKind, q.AnchorCode, q.PropertyId), ActorUserKey = userKey,
        }, ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
