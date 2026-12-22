using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A supporter's own access in force. The keys stay inside the data layer and the service; none is returned to a client.</summary>
public sealed class SupporterContext
{
    public long RelationshipKey { get; set; }
    public long ResidentProfileKey { get; set; }
    public long PropertyKey { get; set; }
    public string? PropertyName { get; set; }
    public DateTime? EndUtc { get; set; }
    /// <summary>Comma-separated topic codes granted and active.</summary>
    public string? Topics { get; set; }
}

public sealed record SupporterProgressRows(IReadOnlyDictionary<string, string> Checklist, DateOnly? BookedDate, int? BookedMinute);

public sealed class SupporterTaskRow
{
    public Guid PublicId { get; set; }
    public string TaskCode { get; set; } = "";
    public DateTime DueDate { get; set; }
    public string StatusCode { get; set; } = "";
    public DateTime? AcknowledgedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

public sealed class SupporterPreferenceRow
{
    public string CategoryCode { get; set; } = "";
    public bool IsEnabled { get; set; }
    public string? ChannelCode { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public sealed class SupporterCaseRow
{
    public string ReferenceCode { get; set; } = "";
    public string TopicCode { get; set; } = "";
    public string MessageText { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string? AnswerText { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? AnsweredAtUtc { get; set; }
}

/// <summary>Every method but the first takes the key that the first returned for the signed-in person, so no caller can name another relationship.</summary>
public interface IFamilySupporterStore
{
    /// <summary>The person's own SUPPORTER relationship in force (the one named, or the oldest). Null when there is none.</summary>
    Task<SupporterContext?> ContextAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records that a shared topic was opened, at most once in five minutes.</summary>
    Task LogAsync(long relationshipKey, string whatCode, DateTime nowUtc, CancellationToken ct);
    Task<SupporterProgressRows> ProgressAsync(long residentProfileKey, DateOnly today, CancellationToken ct);
    Task<IReadOnlyList<FamilyNoticeRow>> NoticesAsync(long propertyKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>The tasks assigned to this relationship and not withdrawn, open first.</summary>
    Task<IReadOnlyList<SupporterTaskRow>> TasksAsync(long relationshipKey, CancellationToken ct);
    /// <summary>False when the task is not this relationship's or is no longer open.</summary>
    Task<bool> AcknowledgeAsync(long relationshipKey, Guid taskId, DateTime nowUtc, CancellationToken ct);
    Task<bool> CompleteAsync(long relationshipKey, Guid taskId, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<SupporterPreferenceRow>> PreferencesAsync(long relationshipKey, CancellationToken ct);
    Task SetPreferenceAsync(long relationshipKey, string category, bool enabled, string channel, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<SupporterCaseRow>> CasesAsync(long relationshipKey, CancellationToken ct);
    /// <summary>False when the person already has <paramref name="maxOpen"/> questions waiting.</summary>
    Task<bool> AddCaseAsync(long relationshipKey, string reference, string topicCode, string message, int maxOpen, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperFamilySupporterStore(IDbConnectionFactory db) : IFamilySupporterStore
{
    public async Task<SupporterContext?> ContextAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<SupporterContext>(new CommandDefinition("""
            SELECT TOP (1) r.RelationshipKey, r.ResidentProfileKey, ra.PropertyKey, p.PropertyName, r.EndUtc,
                   (SELECT STRING_AGG(g.TopicCode, N',') FROM app.ConsentGrant g WHERE g.RelationshipKey = r.RelationshipKey AND g.StatusCode = N'ACTIVE') AS Topics
            FROM app.Relationship r
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
            JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.RelationshipCode = N'SUPPORTER' AND r.StatusCode = N'ACTIVE'
              AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc) AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
    }

    public async Task LogAsync(long relationshipKey, string whatCode, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.FamilyAccessLog(RelationshipKey, WhatCode, OccurredAtUtc)
            SELECT @relationshipKey, @whatCode, @nowUtc
            WHERE NOT EXISTS(SELECT 1 FROM app.FamilyAccessLog WHERE RelationshipKey = @relationshipKey AND WhatCode = @whatCode AND OccurredAtUtc > DATEADD(MINUTE, -5, @nowUtc))
            """, new { relationshipKey, whatCode, nowUtc }, cancellationToken: ct));
    }

    public async Task<SupporterProgressRows> ProgressAsync(long residentProfileKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var checklist = (await c.QueryAsync<(string ItemCode, string StatusCode)>(new CommandDefinition(
            "SELECT ItemCode, StatusCode FROM app.ResidentChecklist WHERE ResidentProfileKey = @residentProfileKey", new { residentProfileKey }, cancellationToken: ct)))
            .ToDictionary(r => r.ItemCode, r => r.StatusCode);
        var booked = await c.QuerySingleOrDefaultAsync<(DateTime SlotDate, int StartMinute)?>(new CommandDefinition("""
            SELECT CAST(COALESCE(s.SlotDate, DATEADD(DAY, s.OffsetDays, @day)) AS DATETIME2(3)) AS SlotDate, s.StartMinute
            FROM app.MoveInBooking b JOIN app.MoveInSlot s ON s.MoveInSlotKey = b.MoveInSlotKey
            WHERE b.ResidentProfileKey = @residentProfileKey
            """, new { residentProfileKey, day = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return new SupporterProgressRows(checklist, booked is { } b ? DateOnly.FromDateTime(b.SlotDate) : null, booked?.StartMinute);
    }

    public async Task<IReadOnlyList<FamilyNoticeRow>> NoticesAsync(long propertyKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<FamilyNoticeRow>(new CommandDefinition("""
            SELECT PublicId, KindCode, Title, Body, PostedUtc, EndsUtc FROM app.FamilyPropertyNotice
            WHERE PropertyKey = @propertyKey AND PostedUtc <= @nowUtc AND (EndsUtc IS NULL OR EndsUtc > @nowUtc)
            ORDER BY CASE KindCode WHEN N'EMERGENCY' THEN 0 ELSE 1 END, PostedUtc DESC, FamilyPropertyNoticeKey
            """, new { propertyKey, nowUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<SupporterTaskRow>> TasksAsync(long relationshipKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SupporterTaskRow>(new CommandDefinition("""
            SELECT TOP (50) PublicId, TaskCode, DueDate, StatusCode, AcknowledgedAtUtc, CompletedAtUtc FROM app.FamilyShareTask
            WHERE RelationshipKey = @relationshipKey AND StatusCode <> N'WITHDRAWN'
            ORDER BY CASE StatusCode WHEN N'OPEN' THEN 0 ELSE 1 END, DueDate, FamilyShareTaskKey
            """, new { relationshipKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> AcknowledgeAsync(long relationshipKey, Guid taskId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.FamilyShareTask SET AcknowledgedAtUtc = COALESCE(AcknowledgedAtUtc, @nowUtc)
            WHERE RelationshipKey = @relationshipKey AND PublicId = @taskId AND StatusCode = N'OPEN'
            """, new { relationshipKey, taskId, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> CompleteAsync(long relationshipKey, Guid taskId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.FamilyShareTask SET StatusCode = N'DONE', CompletedAtUtc = @nowUtc, AcknowledgedAtUtc = COALESCE(AcknowledgedAtUtc, @nowUtc)
            WHERE RelationshipKey = @relationshipKey AND PublicId = @taskId AND StatusCode = N'OPEN'
            """, new { relationshipKey, taskId, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<SupporterPreferenceRow>> PreferencesAsync(long relationshipKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SupporterPreferenceRow>(new CommandDefinition(
            "SELECT CategoryCode, IsEnabled, ChannelCode, UpdatedAtUtc FROM app.FamilyNotificationPref WHERE RelationshipKey = @relationshipKey",
            new { relationshipKey }, cancellationToken: ct))).ToList();
    }

    public async Task SetPreferenceAsync(long relationshipKey, string category, bool enabled, string channel, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.FamilyNotificationPref SET IsEnabled = @enabled, ChannelCode = @channel, UpdatedAtUtc = @nowUtc WHERE RelationshipKey = @relationshipKey AND CategoryCode = @category;
            IF @@ROWCOUNT = 0 INSERT INTO app.FamilyNotificationPref(RelationshipKey, CategoryCode, IsEnabled, ChannelCode, UpdatedAtUtc) VALUES(@relationshipKey, @category, @enabled, @channel, @nowUtc);
            """, new { relationshipKey, category, enabled, channel, nowUtc }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<SupporterCaseRow>> CasesAsync(long relationshipKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SupporterCaseRow>(new CommandDefinition("""
            SELECT TOP (20) ReferenceCode, TopicCode, MessageText, StatusCode, AnswerText, CreatedAtUtc, AnsweredAtUtc FROM app.FamilySupportCase
            WHERE RelationshipKey = @relationshipKey ORDER BY CreatedAtUtc DESC, FamilySupportCaseKey DESC
            """, new { relationshipKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> AddCaseAsync(long relationshipKey, string reference, string topicCode, string message, int maxOpen, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var waiting = await c.QuerySingleAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.FamilySupportCase WITH (UPDLOCK, HOLDLOCK) WHERE RelationshipKey = @relationshipKey AND StatusCode = N'OPEN'",
            new { relationshipKey }, tx, cancellationToken: ct));
        if (waiting >= maxOpen) return false;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.FamilySupportCase(RelationshipKey, ReferenceCode, TopicCode, MessageText, CreatedAtUtc) VALUES(@relationshipKey, @reference, @topicCode, @message, @nowUtc)
            """, new { relationshipKey, reference, topicCode, message, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }
}
