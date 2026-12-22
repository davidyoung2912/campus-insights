using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public enum HandoffSend { Ok, NoProperty, NoOne }
public enum HandoffStep { Ok, NotFound, NotOpen }

public interface IDutyHandoffStore
{
    /// <summary>The caller's own properties.</summary>
    Task<IReadOnlyList<HandoffPropertyData>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct);
    Task<(HandoffSend Result, Guid Id)> SendAsync(long userKey, DateTime now, string sourceApp, Guid propertyId, string dutyCode, string text, CancellationToken ct);
    /// <summary>Only the person it was passed to, while they still see the property.</summary>
    Task<HandoffStep> RespondAsync(long userKey, DateTime now, Guid handoffId, string action, string? reply, CancellationToken ct);
}

public sealed class DapperDutyHandoffStore(IDbConnectionFactory db, ICommHub hub) : IDutyHandoffStore
{
    private sealed class Row
    {
        public long Key { get; set; }
        public long PropertyKey { get; set; }
        public long FromUserKey { get; set; }
        public string StatusCode { get; set; } = "";
        public string SourceAppCode { get; set; } = "";
        public string BodyText { get; set; } = "";
        public string ToName { get; set; } = "";
    }

    public async Task<IReadOnlyList<HandoffPropertyData>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(Guid Id, string Name)>(new CommandDefinition(
            "SELECT p.PublicId, p.PropertyName FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey ORDER BY p.PropertyName",
            new { userKey, now }, cancellationToken: ct))).Select(p => new HandoffPropertyData(p.Id, p.Name)).ToList();
    }

    public async Task<(HandoffSend Result, Guid Id)> SendAsync(long userKey, DateTime now, string sourceApp, Guid propertyId, string dutyCode, string text, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var propertyKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            "SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId",
            new { userKey, now, propertyId }, tx, cancellationToken: ct));
        if (propertyKey is null) return (HandoffSend.NoProperty, default);
        var to = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            "SELECT TOP (1) AppUserKey FROM app.fnDutyCandidates(@propertyKey, @dutyCode, @now) WHERE AppUserKey <> @userKey ORDER BY CandidateRank",
            new { propertyKey, dutyCode, now, userKey }, tx, cancellationToken: ct));
        if (to is null) return (HandoffSend.NoOne, default);
        var id = await c.ExecuteScalarAsync<Guid>(new CommandDefinition("""
            INSERT app.DutyHandoff(PropertyKey, DutyCode, SourceAppCode, BodyText, FromUserKey, ToUserKey, CreatedAtUtc, UpdatedAtUtc)
            OUTPUT inserted.PublicId
            VALUES(@propertyKey, @dutyCode, @sourceApp, @text, @userKey, @to, @now, @now)
            """, new { propertyKey, dutyCode, sourceApp, text, userKey, to, now }, tx, cancellationToken: ct));
        var from = await c.ExecuteScalarAsync<string>(new CommandDefinition("SELECT DisplayName FROM app.AppUser WHERE AppUserKey = @userKey", new { userKey }, tx, cancellationToken: ct));
        await hub.PublishAsync(c, tx, new CommMessage("DUTY_HANDOFF", [to.Value], $"{from} passed something to {ResponsibilityRules.Label(dutyCode)}", text, now)
        {
            SubjectId = id, PropertyKey = propertyKey, Route = "/work", ActorUserKey = userKey,
        }, ct);
        await tx.CommitAsync(ct);
        return (HandoffSend.Ok, id);
    }

    public async Task<HandoffStep> RespondAsync(long userKey, DateTime now, Guid handoffId, string action, string? reply, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<Row>(new CommandDefinition("""
            SELECT h.DutyHandoffKey AS [Key], h.PropertyKey, h.FromUserKey, h.StatusCode, h.SourceAppCode, h.BodyText, u.DisplayName AS ToName
            FROM app.DutyHandoff h WITH (UPDLOCK, HOLDLOCK) JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = h.PropertyKey
            JOIN app.AppUser u ON u.AppUserKey = h.ToUserKey
            WHERE h.PublicId = @handoffId AND h.ToUserKey = @userKey
            """, new { userKey, now, handoffId }, tx, cancellationToken: ct));
        if (row is null) return HandoffStep.NotFound;
        if (DutyHandoffRules.Next(row.StatusCode, action) is not { } status) return HandoffStep.NotOpen;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.DutyHandoff SET StatusCode = @status, ReplyText = @reply, UpdatedAtUtc = @now WHERE DutyHandoffKey = @Key",
            new { status, reply, now, row.Key }, tx, cancellationToken: ct));
        var what = status switch { DutyHandoffRules.Accepted => "accepted", DutyHandoffRules.Done => "finished", _ => "returned" };
        await hub.PublishAsync(c, tx, new CommMessage("DUTY_HANDOFF_UPDATE", [row.FromUserKey], $"{row.ToName} {what} what you passed on", row.BodyText, now)
        {
            SubjectId = handoffId, PropertyKey = row.PropertyKey, Route = DutyHandoffRules.SenderRoute(row.SourceAppCode), ActorUserKey = userKey,
        }, ct);
        await tx.CommitAsync(ct);
        return HandoffStep.Ok;
    }
}
