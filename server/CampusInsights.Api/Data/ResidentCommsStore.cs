using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>One open request or acknowledgement as the staff page lists it. Residents are an account code and a unit code, never a name.</summary>
public sealed class CommsOpenRow
{
    public Guid TouchpointId { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string AccountCode { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string TemplateCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string TitleText { get; set; } = "";
    public DateOnly IssuedOn { get; set; }
    public DateOnly? DueOn { get; set; }
}

public sealed record CommsStatusRow(string StatusCode, int Count);

/// <summary>A resident in a property, read for audience selection. The profile key stays inside the server; nothing serializes it.</summary>
public sealed class CommsResident
{
    public long ProfileKey { get; set; }
    public string AccountCode { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public bool IsDemo { get; set; }
    public DateOnly LeaseStart { get; set; }
    public DateOnly LeaseEnd { get; set; }
    public DateOnly MoveIn { get; set; }
    public IReadOnlyList<(string Code, DateOnly Date)> Milestones { get; set; } = [];
}

public sealed class BroadcastRow
{
    public Guid BroadcastId { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string TemplateCode { get; set; } = "";
    public string AudienceKind { get; set; } = "";
    public string? AudienceCode { get; set; }
    public DateOnly? OnDate { get; set; }
    public int AudienceSize { get; set; }
    public string StatusCode { get; set; } = "";
    public long RequestedByKey { get; set; }
    public string RequestedByName { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; }
    public int? SentCount { get; set; }
}

/// <summary>What is written for each resident of a send: the template's own fields and the fixed words.</summary>
public sealed record DeliveryRequest(string TemplateCode, string Kind, string Category, string Title, string Body, string? AckCode, string? AckVersion, int? DueDays);

public enum WithdrawResult { NotFound, NotOpen, Done }

/// <summary>
/// Reads for the Resident communications page and the staff writes. Everything is scoped by <c>app.fnAllowedProperty</c> in the SQL itself, so a manager sees and reaches only the
/// residents of properties they may see. The API writes <c>app</c> tables only.
/// </summary>
public interface IResidentCommsStore
{
    Task<IReadOnlyList<CommsAggregate>> AggregatesAsync(long userKey, DateTime nowUtc, DateOnly today, Guid? propertyId, CancellationToken ct);
    Task<IReadOnlyList<CommsStatusRow>> StatusCountsAsync(long userKey, DateTime nowUtc, Guid? propertyId, CancellationToken ct);
    Task<IReadOnlyList<CommsOpenRow>> OldestOpenAsync(long userKey, DateTime nowUtc, DateOnly today, Guid? propertyId, int limit, CancellationToken ct);
    /// <summary>The residents of one property, or null when the property is not in the caller's scope (indistinguishable from unknown).</summary>
    Task<IReadOnlyList<CommsResident>?> ResidentsAsync(long userKey, DateTime nowUtc, DateOnly today, Guid propertyId, CancellationToken ct);
    Task<IReadOnlyList<BroadcastRow>> BroadcastsAsync(long userKey, DateTime nowUtc, Guid? propertyId, int limit, CancellationToken ct);
    Task<BroadcastRow?> BroadcastAsync(long userKey, DateTime nowUtc, Guid broadcastId, CancellationToken ct);
    /// <summary>Records a send (SENT, or PENDING for a second person) and returns its public id, or null when the property is not in scope.</summary>
    Task<Guid?> CreateBroadcastAsync(long userKey, DateTime nowUtc, Guid propertyId, string templateCode, string audienceKind, string? audienceCode, DateOnly? onDate, int audienceSize,
        string statusCode, int? sentCount, CancellationToken ct);
    /// <summary>Moves a PENDING send to APPROVED or REJECTED, only for someone other than its requester. False when it is no longer pending or is not theirs to decide.</summary>
    Task<bool> DecideBroadcastAsync(long userKey, DateTime nowUtc, Guid broadcastId, string statusCode, CancellationToken ct);
    Task SetSentCountAsync(Guid broadcastId, int sentCount, CancellationToken ct);
    /// <summary>Writes one touchpoint and its CREATED and DELIVERED events for each receiver, in one transaction. A receiver outside the caller's scope is skipped. Returns how many were written.</summary>
    Task<int> DeliverAsync(long userKey, DateTime nowUtc, DateOnly today, DeliveryRequest request, IReadOnlyList<(long ProfileKey, string Stage)> receivers, CancellationToken ct);
    Task<WithdrawResult> WithdrawAsync(long userKey, DateTime nowUtc, Guid touchpointId, CancellationToken ct);
}

public sealed class DapperResidentCommsStore(IDbConnectionFactory db) : IResidentCommsStore
{
    // Every touchpoint joined to the resident's property, limited to the caller's scope. Dates of a demonstration resident are today plus the stored offsets.
    private const string Scoped = """
        FROM app.ResidentTouchpoint t
        JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = t.ResidentProfileKey
        JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
        JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        JOIN dw.DimUnit un ON un.UnitKey = a.UnitKey
        JOIN app.fnAllowedProperty(@userKey, @nowUtc) ap ON ap.PropertyKey = p.PropertyKey
        """;

    private sealed class AggRow
    {
        public Guid PropertyId { get; set; }
        public string PropertyName { get; set; } = "";
        public string StageCode { get; set; } = "";
        public int Issued { get; set; }
        public int Open { get; set; }
        public int Overdue { get; set; }
        public int Disputed { get; set; }
        public int AckIssued { get; set; }
        public int AckAcknowledged { get; set; }
        public int Answered { get; set; }
        public decimal AnswerDays { get; set; }
    }

    public async Task<IReadOnlyList<CommsAggregate>> AggregatesAsync(long userKey, DateTime nowUtc, DateOnly today, Guid? propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<AggRow>(new CommandDefinition($"""
            SELECT x.PropertyId, x.PropertyName, x.StageCode,
                   COUNT(*) AS Issued,
                   SUM(CASE WHEN x.StatusCode IN (N'CREATED', N'DELIVERED', N'SEEN', N'DISPUTED') THEN 1 ELSE 0 END) AS [Open],
                   SUM(CASE WHEN x.KindCode IN (N'REQUEST', N'ACKNOWLEDGEMENT') AND x.StatusCode IN (N'CREATED', N'DELIVERED', N'SEEN') AND x.DueOn < @today THEN 1 ELSE 0 END) AS Overdue,
                   SUM(CASE WHEN x.StatusCode = N'DISPUTED' THEN 1 ELSE 0 END) AS Disputed,
                   SUM(CASE WHEN x.KindCode = N'ACKNOWLEDGEMENT' THEN 1 ELSE 0 END) AS AckIssued,
                   SUM(CASE WHEN x.KindCode = N'ACKNOWLEDGEMENT' AND x.StatusCode = N'ACKNOWLEDGED' THEN 1 ELSE 0 END) AS AckAcknowledged,
                   SUM(CASE WHEN x.DeliveredAt IS NOT NULL AND x.AnsweredAt IS NOT NULL THEN 1 ELSE 0 END) AS Answered,
                   CAST(SUM(CASE WHEN x.DeliveredAt IS NOT NULL AND x.AnsweredAt IS NOT NULL THEN
                                 CASE WHEN x.AnsweredAt > x.DeliveredAt THEN DATEDIFF(MINUTE, x.DeliveredAt, x.AnsweredAt) ELSE 0 END ELSE 0 END) / 1440.0 AS DECIMAL(19,4)) AS AnswerDays
            FROM (
                SELECT p.PublicId AS PropertyId, p.PropertyName, t.StageCode, t.KindCode, t.StatusCode,
                       COALESCE(t.DueDate, DATEADD(DAY, t.DueOffsetDays, @today)) AS DueOn,
                       (SELECT MIN(e.OccurredAtUtc) FROM app.ResidentTouchpointEvent e WHERE e.ResidentTouchpointKey = t.ResidentTouchpointKey AND e.EventCode = N'DELIVERED') AS DeliveredAt,
                       (SELECT MIN(e.OccurredAtUtc) FROM app.ResidentTouchpointEvent e WHERE e.ResidentTouchpointKey = t.ResidentTouchpointKey AND e.ActorKindCode = N'RESIDENT'
                                AND e.EventCode IN (N'ACTIONED', N'ACKNOWLEDGED', N'DISPUTED', N'DECLINED', N'ANSWERED')) AS AnsweredAt
                {Scoped}
                WHERE (@propertyId IS NULL OR p.PublicId = @propertyId)
            ) x
            GROUP BY x.PropertyId, x.PropertyName, x.StageCode
            """, new { userKey, nowUtc, today = today.ToDateTime(TimeOnly.MinValue), propertyId }, cancellationToken: ct));
        return rows.Select(r => new CommsAggregate(r.PropertyId, r.PropertyName, r.StageCode, r.Issued, r.Open, r.Overdue, r.Disputed, r.AckIssued, r.AckAcknowledged, r.Answered, r.AnswerDays)).ToList();
    }

    public async Task<IReadOnlyList<CommsStatusRow>> StatusCountsAsync(long userKey, DateTime nowUtc, Guid? propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CommsStatusRow>(new CommandDefinition($"""
            SELECT t.StatusCode, COUNT(*) AS [Count]
            {Scoped}
            WHERE (@propertyId IS NULL OR p.PublicId = @propertyId)
            GROUP BY t.StatusCode
            """, new { userKey, nowUtc, propertyId }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<CommsOpenRow>> OldestOpenAsync(long userKey, DateTime nowUtc, DateOnly today, Guid? propertyId, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CommsOpenRow>(new CommandDefinition($"""
            SELECT TOP (@limit) t.PublicId AS TouchpointId, p.PublicId AS PropertyId, p.PropertyName, a.AccountCode, un.UnitCode, t.TemplateCode, t.KindCode, t.CategoryCode, t.StatusCode, t.TitleText,
                   COALESCE(t.IssuedDate, DATEADD(DAY, t.IssuedOffsetDays, @today)) AS IssuedOn,
                   COALESCE(t.DueDate, DATEADD(DAY, t.DueOffsetDays, @today)) AS DueOn
            {Scoped}
            WHERE t.KindCode IN (N'REQUEST', N'ACKNOWLEDGEMENT') AND t.StatusCode IN (N'CREATED', N'DELIVERED', N'SEEN', N'DISPUTED')
              AND (@propertyId IS NULL OR p.PublicId = @propertyId)
            ORDER BY COALESCE(t.IssuedDate, DATEADD(DAY, t.IssuedOffsetDays, @today)), t.ResidentTouchpointKey
            """, new { userKey, nowUtc, today = today.ToDateTime(TimeOnly.MinValue), propertyId, limit }, cancellationToken: ct))).ToList();
    }

    private sealed class ResidentDb
    {
        public long ProfileKey { get; set; }
        public string AccountCode { get; set; } = "";
        public string UnitCode { get; set; } = "";
        public string BuildingCode { get; set; } = "";
        public bool IsDemo { get; set; }
        public DateOnly? LeaseStartDate { get; set; }
        public DateOnly? LeaseEndDate { get; set; }
        public DateOnly? MoveInDate { get; set; }
        public int? LeaseStartOffsetDays { get; set; }
        public int? LeaseEndOffsetDays { get; set; }
        public int? MoveInOffsetDays { get; set; }
    }

    private sealed record MilestoneDb(long ProfileKey, string MilestoneCode, DateOnly? MilestoneDate, int? OffsetDays);

    public async Task<IReadOnlyList<CommsResident>?> ResidentsAsync(long userKey, DateTime nowUtc, DateOnly today, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var inScope = await c.QuerySingleOrDefaultAsync<int?>(new CommandDefinition("""
            SELECT 1 FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @nowUtc) ap ON ap.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId
            """, new { userKey, nowUtc, propertyId }, cancellationToken: ct));
        if (inScope is null) return null;
        var rows = (await c.QueryAsync<ResidentDb>(new CommandDefinition("""
            SELECT rp.ResidentProfileKey AS ProfileKey, a.AccountCode, un.UnitCode, b.BuildingCode, rp.IsDemo,
                   rp.LeaseStartDate, rp.LeaseEndDate, rp.MoveInDate, rp.LeaseStartOffsetDays, rp.LeaseEndOffsetDays, rp.MoveInOffsetDays
            FROM app.ResidentProfile rp
            JOIN app.AppUser u ON u.AppUserKey = rp.AppUserKey AND u.AccessDomainCode = N'RESIDENT' AND u.UserStatusCode = N'ACTIVE'
            JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey AND p.PublicId = @propertyId
            JOIN dw.DimUnit un ON un.UnitKey = a.UnitKey
            JOIN dw.DimBuilding b ON b.BuildingKey = un.BuildingKey
            ORDER BY a.AccountCode
            """, new { propertyId }, cancellationToken: ct))).ToList();
        var keys = rows.Select(r => r.ProfileKey).ToArray();
        var milestones = keys.Length == 0 ? [] : (await c.QueryAsync<MilestoneDb>(new CommandDefinition(
            "SELECT ResidentProfileKey AS ProfileKey, MilestoneCode, MilestoneDate, OffsetDays FROM app.ResidentMilestone WHERE ResidentProfileKey IN @keys",
            new { keys }, cancellationToken: ct))).ToList();
        return rows.Select(r => new CommsResident
        {
            ProfileKey = r.ProfileKey, AccountCode = r.AccountCode, UnitCode = r.UnitCode, BuildingCode = r.BuildingCode, IsDemo = r.IsDemo,
            LeaseStart = r.LeaseStartDate ?? today.AddDays(r.LeaseStartOffsetDays ?? 0),
            LeaseEnd = r.LeaseEndDate ?? today.AddDays(r.LeaseEndOffsetDays ?? 0),
            MoveIn = r.MoveInDate ?? today.AddDays(r.MoveInOffsetDays ?? 0),
            Milestones = milestones.Where(m => m.ProfileKey == r.ProfileKey).Select(m => (m.MilestoneCode, m.MilestoneDate ?? today.AddDays(m.OffsetDays ?? 0))).ToList(),
        }).ToList();
    }

    private const string BroadcastSelect = """
        SELECT b.PublicId AS BroadcastId, p.PublicId AS PropertyId, p.PropertyName, b.TemplateCode, b.AudienceKind, b.AudienceCode, b.OnDate, b.AudienceSize, b.StatusCode,
               b.RequestedByUserKey AS RequestedByKey, u.DisplayName AS RequestedByName, b.RequestedAtUtc, b.SentCount
        FROM app.ResidentBroadcast b
        JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
        JOIN app.fnAllowedProperty(@userKey, @nowUtc) ap ON ap.PropertyKey = p.PropertyKey
        JOIN app.AppUser u ON u.AppUserKey = b.RequestedByUserKey
        """;

    public async Task<IReadOnlyList<BroadcastRow>> BroadcastsAsync(long userKey, DateTime nowUtc, Guid? propertyId, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<BroadcastRow>(new CommandDefinition($"""
            SELECT TOP (@limit) * FROM ({BroadcastSelect} WHERE (@propertyId IS NULL OR p.PublicId = @propertyId)) q
            ORDER BY CASE WHEN q.StatusCode = N'PENDING' THEN 0 ELSE 1 END, q.RequestedAtUtc DESC
            """, new { userKey, nowUtc, propertyId, limit }, cancellationToken: ct))).ToList();
        foreach (var r in rows) r.RequestedAtUtc = DateTime.SpecifyKind(r.RequestedAtUtc, DateTimeKind.Utc);
        return rows;
    }

    public async Task<BroadcastRow?> BroadcastAsync(long userKey, DateTime nowUtc, Guid broadcastId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<BroadcastRow>(new CommandDefinition($"{BroadcastSelect} WHERE b.PublicId = @broadcastId", new { userKey, nowUtc, broadcastId }, cancellationToken: ct));
        if (row is not null) row.RequestedAtUtc = DateTime.SpecifyKind(row.RequestedAtUtc, DateTimeKind.Utc);
        return row;
    }

    public async Task<Guid?> CreateBroadcastAsync(long userKey, DateTime nowUtc, Guid propertyId, string templateCode, string audienceKind, string? audienceCode, DateOnly? onDate, int audienceSize,
        string statusCode, int? sentCount, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            INSERT INTO app.ResidentBroadcast(PropertyKey, TemplateCode, AudienceKind, AudienceCode, OnDate, AudienceSize, StatusCode, SentCount, RequestedByUserKey, RequestedAtUtc)
            OUTPUT inserted.PublicId
            SELECT p.PropertyKey, @templateCode, @audienceKind, @audienceCode, @onDate, @audienceSize, @statusCode, @sentCount, @userKey, @nowUtc
            FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @nowUtc) ap ON ap.PropertyKey = p.PropertyKey
            WHERE p.PublicId = @propertyId
            """, new { userKey, nowUtc, propertyId, templateCode, audienceKind, audienceCode, onDate = onDate?.ToDateTime(TimeOnly.MinValue), audienceSize, statusCode, sentCount }, cancellationToken: ct));
    }

    public async Task<bool> DecideBroadcastAsync(long userKey, DateTime nowUtc, Guid broadcastId, string statusCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE b SET StatusCode = @statusCode, DecidedByUserKey = @userKey, DecidedAtUtc = @nowUtc
            FROM app.ResidentBroadcast b
            JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) ap ON ap.PropertyKey = p.PropertyKey
            WHERE b.PublicId = @broadcastId AND b.StatusCode = N'PENDING' AND b.RequestedByUserKey <> @userKey
            """, new { userKey, nowUtc, broadcastId, statusCode }, cancellationToken: ct));
        return rows == 1;
    }

    public async Task SetSentCountAsync(Guid broadcastId, int sentCount, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.ResidentBroadcast SET SentCount = @sentCount WHERE PublicId = @broadcastId", new { broadcastId, sentCount }, cancellationToken: ct));
    }

    public async Task<int> DeliverAsync(long userKey, DateTime nowUtc, DateOnly today, DeliveryRequest request, IReadOnlyList<(long ProfileKey, string Stage)> receivers, CancellationToken ct)
    {
        if (receivers.Count == 0) return 0;
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var written = 0;
        foreach (var (profileKey, stage) in receivers)
        {
            // A demonstration resident keeps day offsets (so the story stays current, like the seed); a real resident gets dates. The scope check is repeated here, in the insert itself.
            var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
                INSERT INTO app.ResidentTouchpoint(ResidentProfileKey, TemplateCode, KindCode, CategoryCode, StageCode, TitleText, BodyText, AckCode, AckVersion, StatusCode,
                                                   IssuedDate, IssuedOffsetDays, DueDate, DueOffsetDays, UpdatedAtUtc)
                OUTPUT inserted.ResidentTouchpointKey
                SELECT rp.ResidentProfileKey, @templateCode, @kind, @category, @stage, @title, @body, @ackCode, @ackVersion, N'DELIVERED',
                       CASE WHEN rp.IsDemo = 1 THEN NULL ELSE @today END, CASE WHEN rp.IsDemo = 1 THEN 0 END,
                       CASE WHEN rp.IsDemo = 0 AND @dueDays IS NOT NULL THEN DATEADD(DAY, @dueDays, @today) END, CASE WHEN rp.IsDemo = 1 THEN @dueDays END, @nowUtc
                FROM app.ResidentProfile rp
                JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
                JOIN app.fnAllowedProperty(@userKey, @nowUtc) ap ON ap.PropertyKey = a.PropertyKey
                WHERE rp.ResidentProfileKey = @profileKey
                """, new
            {
                userKey, nowUtc, today = today.ToDateTime(TimeOnly.MinValue), profileKey, stage, templateCode = request.TemplateCode, kind = request.Kind, category = request.Category,
                title = request.Title, body = request.Body, ackCode = request.AckCode, ackVersion = request.AckVersion, dueDays = request.DueDays,
            }, tx, cancellationToken: ct));
            if (key is null) continue;
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT INTO app.ResidentTouchpointEvent(ResidentTouchpointKey, EventCode, ChannelCode, ActorKindCode, OccurredAtUtc)
                VALUES(@key, N'CREATED', N'IN_APP', N'STAFF', @nowUtc), (@key, N'DELIVERED', N'IN_APP', N'STAFF', @nowUtc)
                """, new { key, nowUtc }, tx, cancellationToken: ct));
            written++;
        }
        await tx.CommitAsync(ct);
        return written;
    }

    private sealed class OpenKeyRow
    {
        public long Key { get; set; }
        public string Status { get; set; } = "";
    }

    public async Task<WithdrawResult> WithdrawAsync(long userKey, DateTime nowUtc, Guid touchpointId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var found = await c.QuerySingleOrDefaultAsync<OpenKeyRow>(new CommandDefinition($"""
            SELECT t.ResidentTouchpointKey AS [Key], t.StatusCode AS [Status]
            {Scoped}
            WHERE t.PublicId = @touchpointId
            """, new { userKey, nowUtc, touchpointId }, tx, cancellationToken: ct));
        if (found is null) return WithdrawResult.NotFound;
        if (TouchpointLifecycle.Next("", found.Status, TouchpointActions.Withdraw) is null) return WithdrawResult.NotOpen;
        var changed = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.ResidentTouchpoint SET StatusCode = N'WITHDRAWN', UpdatedAtUtc = @nowUtc WHERE ResidentTouchpointKey = @key AND StatusCode = @status",
            new { key = found.Key, status = found.Status, nowUtc }, tx, cancellationToken: ct));
        if (changed != 1) return WithdrawResult.NotOpen;
        await c.ExecuteAsync(new CommandDefinition(
            "INSERT INTO app.ResidentTouchpointEvent(ResidentTouchpointKey, EventCode, ChannelCode, ActorKindCode, OccurredAtUtc) VALUES(@key, N'WITHDRAWN', N'IN_APP', N'STAFF', @nowUtc)",
            new { key = found.Key, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return WithdrawResult.Done;
    }
}
