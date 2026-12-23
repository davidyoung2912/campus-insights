using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class DecisionRequestRow
{
    public long RequestKey { get; set; }
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string QuestionText { get; set; } = "";
    public string OptionsText { get; set; } = "";
    public int RecommendedOption { get; set; }
    public string? RecommendationText { get; set; }
    public long RequesterKey { get; set; }
    public string RequesterName { get; set; } = "";
    public long DeciderKey { get; set; }
    public string DeciderName { get; set; } = "";
    public long? PropertyKey { get; set; }
    public string? PropertyName { get; set; }
    public Guid? CaseId { get; set; }
    public DateOnly NeededByDate { get; set; }
    public DateOnly? ReviewDate { get; set; }
    public bool IsCommittee { get; set; }
    public string StatusCode { get; set; } = "";
    public int? ChosenOption { get; set; }
    public string? ReasonText { get; set; }
    public string? DecidedByName { get; set; }
    public string? CoveringName { get; set; }
    public string? ReviewOutcomeCode { get; set; }
    public string? ReviewNote { get; set; }
    public string? KindCode { get; set; }
    /// <summary>The reader is standing in for an absent decider.</summary>
    public bool IsCover { get; set; }
}

public sealed class DecisionViewRow
{
    public long RequestKey { get; set; }
    public long UserKey { get; set; }
    public string Name { get; set; } = "";
    public string RoleCode { get; set; } = "";
    public DateOnly RespondByDate { get; set; }
    public string? ResponseCode { get; set; }
    public int? OptionNo { get; set; }
    public string? NoteText { get; set; }
    public DateTime? RespondedAtUtc { get; set; }
}

/// <summary>What a new request needs. The people are public ids, resolved and checked by the store.</summary>
public sealed record DecisionSave(string Title, string Question, IReadOnlyList<string> Options, int Recommended, string? Recommendation, Guid DeciderId,
    IReadOnlyList<Guid> OthersIds, bool IsCommittee, DateOnly NeededBy, DateOnly RespondBy, DateOnly? ReviewDate, Guid? PropertyId, Guid? CaseId, string? Kind = null, IReadOnlyList<FigureDraft>? Figures = null);

public enum DecisionSaveProblem { None, Property, Person, Case }

public interface IDecisionAskStore
{
    Task<IReadOnlyList<DecisionPerson>> PeopleAsync(long userKey, CancellationToken ct);
    Task<IReadOnlyList<DecisionRequestRow>> ListAsync(long userKey, DateTime now, DateOnly today, Guid? requestId, CancellationToken ct);
    Task<IReadOnlyList<DecisionViewRow>> ViewsAsync(IReadOnlyCollection<long> requestKeys, CancellationToken ct);
    Task<IReadOnlyList<DecisionHistoryData>> HistoryAsync(long requestKey, CancellationToken ct);
    Task<(DecisionSaveProblem Problem, Guid Id)> CreateAsync(long userKey, DateTime now, DecisionSave save, CancellationToken ct);
    Task<bool> RespondAsync(DecisionRequestRow row, long userKey, DateTime now, string response, int? option, string? note, CancellationToken ct);
    Task<bool> ReturnAsync(DecisionRequestRow row, long userKey, DateTime now, string question, CancellationToken ct);
    Task<bool> AnswerAsync(DecisionRequestRow row, long userKey, DateTime now, string answer, CancellationToken ct);
    Task<bool> DecideAsync(DecisionRequestRow row, long userKey, DateTime now, DateOnly today, int option, string reason, CancellationToken ct);
    Task<bool> WithdrawAsync(DecisionRequestRow row, long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<DecisionFigureData>> FiguresAsync(long requestKey, CancellationToken ct);
    Task<IReadOnlyList<CalibrationInput>> CalibrationAsync(CancellationToken ct);
    Task<bool> ReviewAsync(DecisionRequestRow row, long userKey, DateTime now, string outcome, string? note, IReadOnlyList<DecisionActualRequest> actuals, CancellationToken ct);
    Task<int> SweepAsync(DateTime now, DateOnly today, CancellationToken ct);
}

public sealed class DapperDecisionAskStore(IDbConnectionFactory db, ICommHub hub) : IDecisionAskStore
{
    private const string Staff = "u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = N'EMPLOYEE'";

    public async Task<IReadOnlyList<DecisionPerson>> PeopleAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DecisionPerson>(new CommandDefinition(
            $"SELECT TOP (300) u.PublicId AS Id, u.DisplayName AS Name FROM app.AppUser u WHERE {Staff} AND u.AppUserKey <> @userKey ORDER BY u.DisplayName", new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<DecisionRequestRow>> ListAsync(long userKey, DateTime now, DateOnly today, Guid? requestId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DecisionRequestRow>(new CommandDefinition("""
            SELECT TOP (200) r.DecisionRequestKey AS RequestKey, r.PublicId AS Id, r.Title, r.QuestionText, r.OptionsText, r.RecommendedOption, r.RecommendationText,
              r.RequestedByUserKey AS RequesterKey, q.DisplayName AS RequesterName, r.DeciderUserKey AS DeciderKey, d.DisplayName AS DeciderName, r.PropertyKey, p.PropertyName,
              k.PublicId AS CaseId, r.NeededByDate, r.ReviewDate, r.IsCommittee, r.StatusCode, r.ChosenOption, r.ReasonText, b.DisplayName AS DecidedByName, v.DisplayName AS CoveringName,
              r.ReviewOutcomeCode, r.ReviewNote, r.KindCode, CAST(CASE WHEN cv.IsCover = 1 THEN 1 ELSE 0 END AS BIT) AS IsCover
            FROM app.DecisionRequest r
            JOIN app.AppUser q ON q.AppUserKey = r.RequestedByUserKey JOIN app.AppUser d ON d.AppUserKey = r.DeciderUserKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey LEFT JOIN app.CaseFile k ON k.CaseFileKey = r.CaseFileKey
            LEFT JOIN app.AppUser b ON b.AppUserKey = r.DecidedByUserKey LEFT JOIN app.AppUser v ON v.AppUserKey = r.CoveringUserKey
            OUTER APPLY(SELECT TOP (1) 1 AS IsCover FROM app.Absence a WHERE a.AppUserKey = r.DeciderUserKey AND a.CoverUserKey = @userKey AND a.CancelledAtUtc IS NULL
              AND a.StartDate <= @today AND a.EndDate >= @today AND r.RequestedByUserKey <> @userKey
              AND (r.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = r.PropertyKey))) cv
            WHERE (@requestId IS NULL OR r.PublicId = @requestId)
              AND (r.RequestedByUserKey = @userKey OR r.DeciderUserKey = @userKey OR cv.IsCover = 1
                OR EXISTS(SELECT 1 FROM app.DecisionView w WHERE w.DecisionRequestKey = r.DecisionRequestKey AND w.AppUserKey = @userKey))
            ORDER BY CASE WHEN r.StatusCode IN(N'OPEN', N'RETURNED') THEN 0 ELSE 1 END, r.NeededByDate, r.DecisionRequestKey DESC
            """, new { userKey, now, today, requestId }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<DecisionViewRow>> ViewsAsync(IReadOnlyCollection<long> requestKeys, CancellationToken ct)
    {
        if (requestKeys.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<DecisionViewRow>(new CommandDefinition("""
            SELECT w.DecisionRequestKey AS RequestKey, w.AppUserKey AS UserKey, u.DisplayName AS Name, w.RoleCode, w.RespondByDate, w.ResponseCode, w.OptionNo, w.NoteText, w.RespondedAtUtc
            FROM app.DecisionView w JOIN app.AppUser u ON u.AppUserKey = w.AppUserKey WHERE w.DecisionRequestKey IN @requestKeys ORDER BY u.DisplayName
            """, new { requestKeys }, cancellationToken: ct))).ToList();
        foreach (var r in rows) if (r.RespondedAtUtc is { } at) r.RespondedAtUtc = DateTime.SpecifyKind(at, DateTimeKind.Utc);
        return rows;
    }

    public async Task<IReadOnlyList<DecisionHistoryData>> HistoryAsync(long requestKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DecisionHistoryData>(new CommandDefinition("""
            SELECT e.AtUtc, u.DisplayName AS ByName, e.KindCode AS Kind, e.NoteText AS Note FROM app.DecisionEvent e JOIN app.AppUser u ON u.AppUserKey = e.AppUserKey
            WHERE e.DecisionRequestKey = @requestKey ORDER BY e.DecisionEventKey
            """, new { requestKey }, cancellationToken: ct))).Select(h => h with { AtUtc = DateTime.SpecifyKind(h.AtUtc, DateTimeKind.Utc) }).ToList();
    }

    private static Task EventAsync(DbConnection c, DbTransaction t, long requestKey, long userKey, string kind, string? note, DateTime now, CancellationToken ct)
        => c.ExecuteAsync(new CommandDefinition("INSERT INTO app.DecisionEvent(DecisionRequestKey, AppUserKey, KindCode, NoteText, AtUtc) VALUES(@requestKey, @userKey, @kind, @note, @now)",
            new { requestKey, userKey, kind, note, now }, t, cancellationToken: ct));

    private Task TellAsync(DbConnection c, DbTransaction t, string code, IReadOnlyCollection<long> to, string title, string summary, Guid id, long? propertyKey, long? actor, DateTime now, string? dedup, CancellationToken ct)
        => hub.PublishAsync(c, t, new CommMessage(code, to, title, summary, now)
        {
            SubjectId = id, PropertyKey = propertyKey, Route = $"/work/decision-requests/{id:D}", ActorUserKey = actor, DedupText = dedup,
        }, ct);

    public async Task<(DecisionSaveProblem Problem, Guid Id)> CreateAsync(long userKey, DateTime now, DecisionSave save, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        long? property = null, caseKey = null;
        if (save.PropertyId is { } pid && (property = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
                "SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @pid",
                new { userKey, now, pid }, t, cancellationToken: ct))) is null)
            return (DecisionSaveProblem.Property, Guid.Empty);
        if (save.CaseId is { } cid)
        {
            var found = await c.QuerySingleOrDefaultAsync<(long Key, long PropertyKey)?>(new CommandDefinition(
                "SELECT k.CaseFileKey, k.PropertyKey FROM app.CaseFile k JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = k.PropertyKey WHERE k.PublicId = @cid",
                new { userKey, now, cid }, t, cancellationToken: ct));
            if (found is null) return (DecisionSaveProblem.Case, Guid.Empty);
            caseKey = found.Value.Key;
            property ??= found.Value.PropertyKey;
        }
        var ids = save.OthersIds.Append(save.DeciderId).ToArray();
        var people = (await c.QueryAsync<(long Key, Guid Id)>(new CommandDefinition(
            $"SELECT u.AppUserKey, u.PublicId FROM app.AppUser u WHERE u.PublicId IN @ids AND {Staff} AND (@property IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @property))",
            new { ids, property, now }, t, cancellationToken: ct))).ToDictionary(p => p.Id, p => p.Key);
        if (ids.Any(i => !people.ContainsKey(i))) return (DecisionSaveProblem.Person, Guid.Empty);

        var (key, id) = await c.QuerySingleAsync<(long Key, Guid Id)>(new CommandDefinition("""
            INSERT INTO app.DecisionRequest(Title, QuestionText, OptionsText, RecommendedOption, RecommendationText, RequestedByUserKey, DeciderUserKey, PropertyKey, CaseFileKey,
              NeededByDate, ReviewDate, IsCommittee, StatusCode, RequestedAtUtc, KindCode)
            OUTPUT inserted.DecisionRequestKey AS [Key], inserted.PublicId AS Id
            VALUES(@Title, @Question, @options, @Recommended, @Recommendation, @userKey, @decider, @property, @caseKey, @NeededBy, @ReviewDate, @IsCommittee, N'OPEN', @now, @Kind)
            """, new
        {
            save.Title, save.Question, options = string.Join('\n', save.Options), save.Recommended, save.Recommendation, userKey, decider = people[save.DeciderId],
            property, caseKey, save.NeededBy, save.ReviewDate, save.IsCommittee, now, save.Kind,
        }, t, cancellationToken: ct));
        foreach (var group in (save.Figures ?? []).GroupBy(f => f.Option))
            foreach (var (figure, index) in group.Select((f, i) => (f, i)))
                await c.ExecuteAsync(new CommandDefinition("""
                    INSERT INTO app.DecisionFigure(DecisionRequestKey, OptionNo, FigureNo, FigureLabel, UnitCode, ProjectedValue, BasisText)
                    VALUES(@key, @option, @no, @label, @unit, @projected, @basis)
                    """, new { key, option = figure.Option, no = index + 1, label = figure.Label!.Trim(), unit = figure.Unit, projected = figure.Projected, basis = figure.Basis!.Trim() }, t, cancellationToken: ct));
        var others = save.OthersIds.Select(i => people[i]).ToList();
        foreach (var other in others)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.DecisionView(DecisionRequestKey, AppUserKey, RoleCode, RespondByDate) VALUES(@key, @other, @role, @by)",
                new { key, other, role = save.IsCommittee ? DecisionAskRules.Voter : DecisionAskRules.Consulted, by = save.RespondBy }, t, cancellationToken: ct));
        await EventAsync(c, t, key, userKey, "ASKED", null, now, ct);
        var due = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{save.Title}. Needed by {save.NeededBy:d MMM yyyy}.");
        await TellAsync(c, t, "DECISION_ASKED", [people[save.DeciderId]], "A decision is asked of you", due, id, property, userKey, now, null, ct);
        if (others.Count > 0)
            await TellAsync(c, t, "DECISION_CONSULT", others, save.IsCommittee ? "Your vote is asked" : "Your view is asked",
                string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{save.Title}. Answer by {save.RespondBy:d MMM yyyy}."), id, property, userKey, now, null, ct);
        await t.CommitAsync(ct);
        return (DecisionSaveProblem.None, id);
    }

    public async Task<bool> RespondAsync(DecisionRequestRow row, long userKey, DateTime now, string response, int? option, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE w SET ResponseCode = @response, OptionNo = @option, NoteText = @note, RespondedAtUtc = @now
            FROM app.DecisionView w JOIN app.DecisionRequest r ON r.DecisionRequestKey = w.DecisionRequestKey
            WHERE w.DecisionRequestKey = @RequestKey AND w.AppUserKey = @userKey AND r.StatusCode IN(N'OPEN', N'RETURNED')
            """, new { row.RequestKey, userKey, response, option, note, now }, cancellationToken: ct)) > 0;
    }

    /// <summary>Moves the request on only from the status expected, so two people cannot both act.</summary>
    private static async Task<bool> MoveAsync(DbConnection c, DbTransaction t, long requestKey, string from, string to, CancellationToken ct)
        => await c.ExecuteAsync(new CommandDefinition("UPDATE app.DecisionRequest SET StatusCode = @to WHERE DecisionRequestKey = @requestKey AND StatusCode = @from",
            new { requestKey, from, to }, t, cancellationToken: ct)) > 0;

    public async Task<bool> ReturnAsync(DecisionRequestRow row, long userKey, DateTime now, string question, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        if (!await MoveAsync(c, t, row.RequestKey, DecisionAskRules.Open, DecisionAskRules.Returned, ct)) return false;
        await EventAsync(c, t, row.RequestKey, userKey, "RETURNED", question, now, ct);
        await TellAsync(c, t, "DECISION_RETURNED", [row.RequesterKey], "Returned with a question", $"{row.Title}: {question}", row.Id, row.PropertyKey, userKey, now, null, ct);
        await t.CommitAsync(ct);
        return true;
    }

    public async Task<bool> AnswerAsync(DecisionRequestRow row, long userKey, DateTime now, string answer, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        if (!await MoveAsync(c, t, row.RequestKey, DecisionAskRules.Returned, DecisionAskRules.Open, ct)) return false;
        await EventAsync(c, t, row.RequestKey, userKey, "ANSWERED", answer, now, ct);
        await TellAsync(c, t, "DECISION_ANSWERED", [row.DeciderKey], "Your question was answered", $"{row.Title}: {answer}", row.Id, row.PropertyKey, userKey, now, null, ct);
        await t.CommitAsync(ct);
        return true;
    }

    public async Task<bool> DecideAsync(DecisionRequestRow row, long userKey, DateTime now, DateOnly today, int option, string reason, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        if (!await MoveAsync(c, t, row.RequestKey, DecisionAskRules.Open, DecisionAskRules.Decided, ct)) return false;
        var chosen = row.OptionsText.Split('\n')[option - 1];
        // The register keeps the choice and the reason; the request keeps the options and the views.
        var decision = await c.QuerySingleAsync<long>(new CommandDefinition("""
            INSERT INTO app.Decision(DecidedByUserKey, PropertyKey, Title, Detail, DecidedDate) OUTPUT inserted.DecisionKey
            VALUES(@userKey, @PropertyKey, @Title, LEFT(@detail, 1000), @today)
            """, new { userKey, row.PropertyKey, row.Title, detail = $"{chosen}. {reason}", today }, t, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.DecisionRequest SET ChosenOption = @option, ReasonText = @reason, DecidedByUserKey = @userKey, CoveringUserKey = @covering, DecidedAtUtc = @now, DecisionKey = @decision
            WHERE DecisionRequestKey = @RequestKey
            """, new { option, reason, userKey, covering = userKey == row.DeciderKey ? (long?)null : row.DeciderKey, now, decision, row.RequestKey }, t, cancellationToken: ct));
        await EventAsync(c, t, row.RequestKey, userKey, "DECIDED", $"{chosen}. {reason}".Length > DecisionAskRules.MaxReason ? reason : $"{chosen}. {reason}", now, ct);
        var tell = (await c.QueryAsync<long>(new CommandDefinition("SELECT AppUserKey FROM app.DecisionView WHERE DecisionRequestKey = @RequestKey", new { row.RequestKey }, t, cancellationToken: ct)))
            .Append(row.RequesterKey).Append(row.DeciderKey).Where(k => k != userKey).Distinct().ToList();
        await TellAsync(c, t, "DECISION_MADE", tell, "A decision was made", $"{row.Title}: {chosen}", row.Id, row.PropertyKey, userKey, now, null, ct);
        await t.CommitAsync(ct);
        return true;
    }

    public async Task<bool> WithdrawAsync(DecisionRequestRow row, long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        if (!await MoveAsync(c, t, row.RequestKey, row.StatusCode, DecisionAskRules.Withdrawn, ct)) return false;
        await EventAsync(c, t, row.RequestKey, userKey, "WITHDRAWN", null, now, ct);
        await TellAsync(c, t, "DECISION_WITHDRAWN", [row.DeciderKey], "A decision request was withdrawn", row.Title, row.Id, row.PropertyKey, userKey, now, null, ct);
        await t.CommitAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<DecisionFigureData>> FiguresAsync(long requestKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DecisionFigureData>(new CommandDefinition("""
            SELECT OptionNo AS [Option], FigureNo, FigureLabel AS Label, UnitCode AS Unit, ProjectedValue AS Projected, BasisText AS Basis, ActualValue AS Actual
            FROM app.DecisionFigure WHERE DecisionRequestKey = @requestKey ORDER BY OptionNo, FigureNo
            """, new { requestKey }, cancellationToken: ct))).AsList();
    }

    public async Task<IReadOnlyList<CalibrationInput>> CalibrationAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // Every reviewed figure of a chosen option, with no person selected: calibration is by kind.
        return (await c.QueryAsync<CalibrationInput>(new CommandDefinition("""
            SELECT r.KindCode AS Kind, f.ProjectedValue AS Projected, f.ActualValue AS Actual
            FROM app.DecisionFigure f JOIN app.DecisionRequest r ON r.DecisionRequestKey = f.DecisionRequestKey AND r.ChosenOption = f.OptionNo
            WHERE r.KindCode IS NOT NULL AND f.ActualValue IS NOT NULL
            """, cancellationToken: ct))).AsList();
    }

    public async Task<bool> ReviewAsync(DecisionRequestRow row, long userKey, DateTime now, string outcome, string? note, IReadOnlyList<DecisionActualRequest> actuals, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var done = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.DecisionRequest SET ReviewOutcomeCode = @outcome, ReviewNote = @note, ReviewedByUserKey = @userKey, ReviewedAtUtc = @now
            WHERE DecisionRequestKey = @RequestKey AND StatusCode = N'DECIDED'
            """, new { outcome, note, userKey, now, row.RequestKey }, t, cancellationToken: ct)) > 0;
        if (!done) return false;
        foreach (var a in actuals)
            await c.ExecuteAsync(new CommandDefinition(
                "UPDATE app.DecisionFigure SET ActualValue = @Actual WHERE DecisionRequestKey = @RequestKey AND OptionNo = @ChosenOption AND FigureNo = @FigureNo",
                new { a.Actual, a.FigureNo, row.RequestKey, row.ChosenOption }, t, cancellationToken: ct));
        await EventAsync(c, t, row.RequestKey, userKey, "REVIEWED", note, now, ct);
        await t.CommitAsync(ct);
        return true;
    }

    /// <summary>Tells the decider once when a date has passed, and the requester and decider once when a review is due.</summary>
    public async Task<int> SweepAsync(DateTime now, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var due = (await c.QueryAsync<(Guid Id, string Title, long RequesterKey, long DeciderKey, long? PropertyKey, string StatusCode)>(new CommandDefinition("""
            SELECT PublicId, Title, RequestedByUserKey, DeciderUserKey, PropertyKey, StatusCode FROM app.DecisionRequest
            WHERE (StatusCode = N'OPEN' AND NeededByDate < @today) OR (StatusCode = N'DECIDED' AND ReviewDate <= @today AND ReviewOutcomeCode IS NULL)
            """, new { today }, cancellationToken: ct))).ToList();
        foreach (var r in due)
        {
            await using var t = await c.BeginTransactionAsync(ct);
            if (r.StatusCode == DecisionAskRules.Open)
                await TellAsync(c, t, "DECISION_LATE", [r.DeciderKey], "A decision is past its date", r.Title, r.Id, r.PropertyKey, null, now, $"DECISION_LATE:{r.Id:D}", ct);
            else
                await TellAsync(c, t, "DECISION_REVIEW_DUE", [r.RequesterKey, r.DeciderKey], "Did it do what was expected?", r.Title, r.Id, r.PropertyKey, null, now, $"DECISION_REVIEW_DUE:{r.Id:D}", ct);
            await t.CommitAsync(ct);
        }
        return due.Count;
    }
}
