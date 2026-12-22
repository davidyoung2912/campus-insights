using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A touchpoint as the data layer reads it: no internal key leaves this layer, only the public id.</summary>
public class TouchpointRow
{
    public Guid PublicId { get; set; }
    public string TemplateCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    public string StageCode { get; set; } = "";
    public string TitleText { get; set; } = "";
    public string BodyText { get; set; } = "";
    public string? AckCode { get; set; }
    public string? AckVersion { get; set; }
    public string StatusCode { get; set; } = "";
    public DateOnly IssuedOn { get; set; }
    public DateOnly? DueOn { get; set; }
    public int ExtensionCount { get; set; }
    public string? ResponseText { get; set; }
    public int? ResponseRating { get; set; }
    public string? IssuerText { get; set; }
    public DateOnly? RelevantUntil { get; set; }
    public Guid? ReplacedById { get; set; }
    public string? ReplacedByTitle { get; set; }
}

public sealed record TouchpointEventRow(string EventCode, DateTime OccurredAtUtc, string ChannelCode, string ActorKindCode);

public sealed record TouchpointDetailRow(TouchpointRow Row, IReadOnlyList<TouchpointEventRow> Events);

/// <summary>One change to a touchpoint: it is applied only while the item is still in <see cref="FromStatus"/>, so two taps cannot both win.</summary>
public sealed record TouchpointChange(string FromStatus, string ToStatus, string EventCode, string Channel, string Actor, string? ResponseText, int? Rating, int ExtendDays);

public sealed record NotificationPrefsRow(IReadOnlyList<NotificationPref> Prefs, QuietHours? Quiet);

public interface ITouchpointStore
{
    /// <summary>Every touchpoint of the signed-in resident. Dates for a demonstration resident are <paramref name="today"/> plus the stored offsets.</summary>
    Task<IReadOnlyList<TouchpointRow>> ListAsync(long userKey, DateOnly today, CancellationToken ct);

    /// <summary>One touchpoint with its events, or null when it is not this resident's (another resident's id answers exactly as an unknown one).</summary>
    Task<TouchpointDetailRow?> GetAsync(long userKey, Guid id, DateOnly today, CancellationToken ct);

    /// <summary>Applies one change and writes its event in one transaction. False when the item is not this resident's or is no longer in the expected status.</summary>
    Task<bool> ApplyAsync(long userKey, Guid id, TouchpointChange change, DateTime nowUtc, CancellationToken ct);

    Task<NotificationPrefsRow> PrefsAsync(long userKey, CancellationToken ct);

    Task<bool> SavePrefsAsync(long userKey, IReadOnlyList<NotificationPref> prefs, QuietHours quiet, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperTouchpointStore(IDbConnectionFactory db) : ITouchpointStore
{
    // The only way to a resident's touchpoints: app.fnResidentSelf resolves the signed-in user to their own profile, so another resident's id is simply not found.
    private const string Select = """
        SELECT t.PublicId, t.TemplateCode, t.KindCode, t.CategoryCode, t.StageCode, t.TitleText, t.BodyText, t.AckCode, t.AckVersion, t.StatusCode,
               COALESCE(t.IssuedDate, DATEADD(DAY, t.IssuedOffsetDays, @today)) AS IssuedOn,
               COALESCE(t.DueDate, DATEADD(DAY, t.DueOffsetDays, @today)) AS DueOn,
               t.ExtensionCount, t.ResponseText, CAST(t.ResponseRating AS INT) AS ResponseRating,
               t.IssuerText, COALESCE(t.RelevantUntilDate, DATEADD(DAY, t.RelevantUntilOffsetDays, @today)) AS RelevantUntil, n.PublicId AS ReplacedById, n.TitleText AS ReplacedByTitle
        FROM app.fnResidentSelf(@userKey) s
        JOIN app.ResidentTouchpoint t ON t.ResidentProfileKey = s.ResidentProfileKey
        LEFT JOIN app.ResidentTouchpoint n ON n.ResidentTouchpointKey = t.ReplacedByTouchpointKey AND n.ResidentProfileKey = t.ResidentProfileKey
        """;

    private sealed class DetailRow : TouchpointRow
    {
        public long TouchpointKey { get; set; }
    }

    private sealed class PrefDb
    {
        public string Category { get; set; } = "";
        public string Channel { get; set; } = "";
        public bool IsOn { get; set; }
    }

    private sealed class QuietDb
    {
        public int QuietStartMinute { get; set; }
        public int QuietEndMinute { get; set; }
    }

    public async Task<IReadOnlyList<TouchpointRow>> ListAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<TouchpointRow>(new CommandDefinition(Select + " ORDER BY t.ResidentTouchpointKey", new { userKey, today }, cancellationToken: ct))).ToList();
    }

    public async Task<TouchpointDetailRow?> GetAsync(long userKey, Guid id, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<DetailRow>(new CommandDefinition(
            Select.Replace("SELECT t.PublicId,", "SELECT t.ResidentTouchpointKey AS TouchpointKey, t.PublicId,") + " WHERE t.PublicId = @id", new { userKey, today, id }, cancellationToken: ct));
        if (row is null) return null;
        var events = (await c.QueryAsync<TouchpointEventRow>(new CommandDefinition("""
            SELECT e.EventCode, e.OccurredAtUtc, e.ChannelCode, e.ActorKindCode
            FROM app.ResidentTouchpointEvent e WHERE e.ResidentTouchpointKey = @key ORDER BY e.OccurredAtUtc, e.ResidentTouchpointEventKey
            """, new { key = row.TouchpointKey }, cancellationToken: ct))).ToList();
        return new TouchpointDetailRow(row, events);
    }

    public async Task<bool> ApplyAsync(long userKey, Guid id, TouchpointChange change, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            UPDATE t SET StatusCode = @toStatus, ResponseText = COALESCE(@responseText, t.ResponseText), ResponseRating = COALESCE(@rating, t.ResponseRating),
                   DueDate = CASE WHEN @extendDays > 0 THEN DATEADD(DAY, @extendDays, t.DueDate) ELSE t.DueDate END,
                   DueOffsetDays = CASE WHEN @extendDays > 0 THEN t.DueOffsetDays + @extendDays ELSE t.DueOffsetDays END,
                   ExtensionCount = t.ExtensionCount + CASE WHEN @extendDays > 0 THEN 1 ELSE 0 END, UpdatedAtUtc = @nowUtc
            OUTPUT inserted.ResidentTouchpointKey
            FROM app.ResidentTouchpoint t
            JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = t.ResidentProfileKey
            WHERE t.PublicId = @id AND t.StatusCode = @fromStatus
              AND (@extendDays = 0 OR (t.ExtensionCount < @maxExtensions AND (t.DueDate IS NOT NULL OR t.DueOffsetDays IS NOT NULL)))
            """, new
        {
            userKey, id, fromStatus = change.FromStatus, toStatus = change.ToStatus, responseText = change.ResponseText, rating = change.Rating, extendDays = change.ExtendDays,
            maxExtensions = TouchpointParameters.MaxExtensions, nowUtc,
        }, tx, cancellationToken: ct));
        if (key is null) return false;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ResidentTouchpointEvent(ResidentTouchpointKey, EventCode, ChannelCode, ActorKindCode, OccurredAtUtc)
            VALUES(@key, @eventCode, @channel, @actor, @nowUtc)
            """, new { key, eventCode = change.EventCode, channel = change.Channel, actor = change.Actor, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<NotificationPrefsRow> PrefsAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var prefs = (await c.QueryAsync<PrefDb>(new CommandDefinition("""
            SELECT p.CategoryCode AS Category, p.ChannelCode AS Channel, p.IsOn
            FROM app.fnResidentSelf(@userKey) s JOIN app.ResidentNotificationPref p ON p.ResidentProfileKey = s.ResidentProfileKey
            """, new { userKey }, cancellationToken: ct))).Select(p => new NotificationPref(p.Category, p.Channel, p.IsOn)).ToList();
        var quiet = await c.QuerySingleOrDefaultAsync<QuietDb>(new CommandDefinition("""
            SELECT CAST(q.QuietStartMinute AS INT) AS QuietStartMinute, CAST(q.QuietEndMinute AS INT) AS QuietEndMinute
            FROM app.fnResidentSelf(@userKey) s JOIN app.ResidentNotificationSetting q ON q.ResidentProfileKey = s.ResidentProfileKey
            """, new { userKey }, cancellationToken: ct));
        return new NotificationPrefsRow(prefs, quiet is null ? null : new QuietHours(quiet.QuietStartMinute, quiet.QuietEndMinute));
    }

    public async Task<bool> SavePrefsAsync(long userKey, IReadOnlyList<NotificationPref> prefs, QuietHours quiet, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT s.ResidentProfileKey FROM app.fnResidentSelf(@userKey) s", new { userKey }, tx, cancellationToken: ct));
        if (key is null) return false;
        await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.ResidentNotificationPref WHERE ResidentProfileKey = @key", new { key }, tx, cancellationToken: ct));
        foreach (var p in prefs)
            await c.ExecuteAsync(new CommandDefinition(
                "INSERT INTO app.ResidentNotificationPref(ResidentProfileKey, CategoryCode, ChannelCode, IsOn) VALUES(@key, @category, @channel, @isOn)",
                new { key, category = p.Category, channel = p.Channel, isOn = p.On }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ResidentNotificationSetting SET QuietStartMinute = @quietStart, QuietEndMinute = @quietEnd, UpdatedAtUtc = @nowUtc WHERE ResidentProfileKey = @key;
            IF @@ROWCOUNT = 0 INSERT INTO app.ResidentNotificationSetting(ResidentProfileKey, QuietStartMinute, QuietEndMinute, UpdatedAtUtc) VALUES(@key, @quietStart, @quietEnd, @nowUtc);
            """, new { key, quietStart = quiet.StartMinute, quietEnd = quiet.EndMinute, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }
}
