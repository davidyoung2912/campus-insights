using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record NewOutcomeTarget(string MetricCode, string? PlaybookCode, decimal BaselineValue, string BaselineUnit, DateOnly BaselineDate, int WindowDays, DateOnly ObserveOnDate);

/// <summary>A check that is due. <c>CreatorKey</c> is the internal key of the person whose scope the check runs under; it never leaves the service.</summary>
public sealed record DueOutcome(long TargetKey, Guid ActionId, Guid PropertyId, long CreatorKey, string CreatorSubject, string MetricCode, decimal BaselineValue, DateOnly ObserveOnDate);

public enum OutcomeWrite { Ok, NotFound, Exists, NoVerdict, AlreadyAnswered }

public interface IOutcomeStore
{
    Task<ActionOutcome?> GetAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct);
    Task<OutcomeWrite> CreateAsync(long userKey, DateTime now, Guid actionId, NewOutcomeTarget t, CancellationToken ct);
    Task<IReadOnlyList<DueOutcome>> DueAsync(DateOnly today, int take, CancellationToken ct);
    /// <summary>Records a verdict once; a second call changes nothing.</summary>
    Task<bool> RecordVerdictAsync(long targetKey, string verdict, decimal? value, DateOnly date, DateTime now, CancellationToken ct);
    Task<OutcomeWrite> SetFeedbackAsync(long userKey, DateTime now, Guid actionId, string reasonCode, CancellationToken ct);
}

/// <summary>Reads join <c>app.fnAllowedProperty</c>, so a watch on an action outside the caller's scope does not exist for them. Public ids are resolved here and nowhere else.</summary>
public sealed class DapperOutcomeStore(IDbConnectionFactory db) : IOutcomeStore
{
    private sealed class OutcomeRow
    {
        public Guid ActionId { get; set; }
        public string MetricCode { get; set; } = "";
        public string? PlaybookCode { get; set; }
        public decimal BaselineValue { get; set; }
        public string BaselineUnit { get; set; } = "";
        public DateTime BaselineDate { get; set; }
        public int WindowDays { get; set; }
        public DateTime ObserveOnDate { get; set; }
        public string? VerdictCode { get; set; }
        public decimal? VerdictValue { get; set; }
        public DateTime? VerdictDate { get; set; }
        public string? FeedbackReasonCode { get; set; }
    }

    public async Task<ActionOutcome?> GetAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var r = await c.QuerySingleOrDefaultAsync<OutcomeRow>(new CommandDefinition("""
            SELECT a.PublicId AS ActionId, t.MetricCode, t.PlaybookCode, t.BaselineValue, t.BaselineUnit, t.BaselineDate, t.WindowDays, t.ObserveOnDate, t.VerdictCode, t.VerdictValue, t.VerdictDate, t.FeedbackReasonCode
              FROM app.ActionTarget t
              JOIN app.ActionItem a ON a.ActionItemKey = t.ActionItemKey
              JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey
             WHERE a.PublicId = @actionId
            """, new { userKey, now, actionId }, cancellationToken: ct));
        if (r is null) return null;
        var text = r.VerdictCode is { } v ? OutcomeRules.Describe(v, r.BaselineValue, r.VerdictValue ?? r.BaselineValue) : null;
        return new ActionOutcome(r.ActionId, r.MetricCode, r.PlaybookCode, r.BaselineValue, r.BaselineUnit, DateOnly.FromDateTime(r.BaselineDate), r.WindowDays, DateOnly.FromDateTime(r.ObserveOnDate),
            r.VerdictCode, r.VerdictValue, r.VerdictDate is { } d ? DateOnly.FromDateTime(d) : null, text, r.FeedbackReasonCode);
    }

    public async Task<OutcomeWrite> CreateAsync(long userKey, DateTime now, Guid actionId, NewOutcomeTarget t, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT a.ActionItemKey FROM app.ActionItem a JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey WHERE a.PublicId = @actionId
            """, new { userKey, now, actionId }, cancellationToken: ct));
        if (key is null) return OutcomeWrite.NotFound;
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ActionTarget(ActionItemKey, MetricCode, PlaybookCode, BaselineValue, BaselineUnit, BaselineDate, WindowDays, ObserveOnDate, CreatedAtUtc)
            SELECT @key, @MetricCode, @PlaybookCode, @BaselineValue, @BaselineUnit, @BaselineDate, @WindowDays, @ObserveOnDate, @now
             WHERE NOT EXISTS(SELECT 1 FROM app.ActionTarget x WHERE x.ActionItemKey = @key)
            """, new { key, t.MetricCode, t.PlaybookCode, t.BaselineValue, t.BaselineUnit, BaselineDate = t.BaselineDate.ToDateTime(TimeOnly.MinValue), t.WindowDays,
                ObserveOnDate = t.ObserveOnDate.ToDateTime(TimeOnly.MinValue), now }, cancellationToken: ct));
        return rows == 0 ? OutcomeWrite.Exists : OutcomeWrite.Ok;
    }

    public async Task<IReadOnlyList<DueOutcome>> DueAsync(DateOnly today, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<(long TargetKey, Guid ActionId, Guid PropertyId, long CreatorKey, string CreatorSubject, string MetricCode, decimal BaselineValue, DateTime ObserveOnDate)>(new CommandDefinition("""
            SELECT TOP(@take) t.ActionTargetKey AS TargetKey, a.PublicId AS ActionId, p.PublicId AS PropertyId, a.CreatedByUserKey AS CreatorKey, u.ExternalSubject AS CreatorSubject,
                   t.MetricCode, t.BaselineValue, t.ObserveOnDate
              FROM app.ActionTarget t
              JOIN app.ActionItem a ON a.ActionItemKey = t.ActionItemKey
              JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
              JOIN app.AppUser u ON u.AppUserKey = a.CreatedByUserKey
             WHERE t.VerdictCode IS NULL AND t.ObserveOnDate <= @today
             ORDER BY t.ObserveOnDate, t.ActionTargetKey
            """, new { today = today.ToDateTime(TimeOnly.MinValue), take }, cancellationToken: ct));
        return rows.Select(r => new DueOutcome(r.TargetKey, r.ActionId, r.PropertyId, r.CreatorKey, r.CreatorSubject, r.MetricCode, r.BaselineValue, DateOnly.FromDateTime(r.ObserveOnDate))).ToList();
    }

    public async Task<bool> RecordVerdictAsync(long targetKey, string verdict, decimal? value, DateOnly date, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ActionTarget SET VerdictCode = @verdict, VerdictValue = @value, VerdictDate = @date, VerdictAtUtc = @now WHERE ActionTargetKey = @targetKey AND VerdictCode IS NULL
            """, new { targetKey, verdict, value, date = date.ToDateTime(TimeOnly.MinValue), now }, cancellationToken: ct));
        return rows > 0;
    }

    public async Task<OutcomeWrite> SetFeedbackAsync(long userKey, DateTime now, Guid actionId, string reasonCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var t = await c.QuerySingleOrDefaultAsync<(long TargetKey, string? Verdict, string? Reason)?>(new CommandDefinition("""
            SELECT t.ActionTargetKey AS TargetKey, t.VerdictCode AS Verdict, t.FeedbackReasonCode AS Reason
              FROM app.ActionTarget t JOIN app.ActionItem a ON a.ActionItemKey = t.ActionItemKey
              JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey
             WHERE a.PublicId = @actionId
            """, new { userKey, now, actionId }, cancellationToken: ct));
        if (t is null) return OutcomeWrite.NotFound;
        if (t.Value.Verdict is null) return OutcomeWrite.NoVerdict;
        if (t.Value.Reason is not null) return OutcomeWrite.AlreadyAnswered;
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ActionTarget SET FeedbackReasonCode = @reasonCode, FeedbackAtUtc = @now, FeedbackUserKey = @userKey WHERE ActionTargetKey = @key AND FeedbackReasonCode IS NULL
            """, new { reasonCode, now, userKey, key = t.Value.TargetKey }, cancellationToken: ct));
        return rows > 0 ? OutcomeWrite.Ok : OutcomeWrite.AlreadyAnswered;
    }
}
