using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class RecipientRow
{
    public Guid RecipientId { get; set; }
    public Guid ReportId { get; set; }
    public string ReportName { get; set; } = "";
    public Guid RecipientUserId { get; set; }
    public string RecipientName { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string RequestedByName { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; }
    public string? ApprovedByName { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public long RequesterKey { get; set; }
    public long RecipientKey { get; set; }
}
public sealed class DeliveryRow
{
    public string RecipientName { get; set; } = "";
    public string ChannelCode { get; set; } = "";
    public DateTime QueuedAtUtc { get; set; }
    public string JobStatus { get; set; } = "";
    public string? FailureCode { get; set; }
}
public sealed class PackRow
{
    public Guid PackId { get; set; }
    public string Title { get; set; } = "";
    public string CadenceCode { get; set; } = "";
    public DateTime NextMeetingDate { get; set; }
    public bool IsActive { get; set; }
    public bool IsOwner { get; set; } = true;
    public bool CanRun { get; set; } = true;
}
public sealed class AgendaRow
{
    public Guid PackId { get; set; }
    public int Position { get; set; }
    public string Title { get; set; } = "";
    public string? ViewRoute { get; set; }
    public Guid? ReportId { get; set; }
    public DateTime? CoveredOn { get; set; }
}
public sealed class HeldRow
{
    public Guid PackId { get; set; }
    public DateTime HeldOn { get; set; }
    public string HeldByName { get; set; } = "";
    public string? NotesText { get; set; }
}
public sealed record PackSave(string Title, string Cadence, DateOnly Next, bool? IsActive, IReadOnlyList<(string Title, string? Route, Guid? ReportId)> Items);
public enum CollabResult { Ok, NotFound, Conflict, InvalidRecipient, Limit, SelfDecision, InvalidReport }

/// <summary>Recipients, deliveries and meeting packs. A report is reached only by its owner (and, for reading, its approved recipients); a pack by its owner and the people on it (collaboration C8).</summary>
public interface IReportCollabStore
{
    Task<IReadOnlyList<RecipientRow>?> RecipientsAsync(long userKey, bool isAdmin, Guid reportId, CancellationToken ct);
    Task<IReadOnlyList<RecipientRow>> PendingRecipientsAsync(CancellationToken ct);
    /// <summary>Active people in the employee domain other than the caller: who a report can be sent to (public id and name).</summary>
    Task<IReadOnlyList<PersonRow>> CandidatesAsync(long userKey, CancellationToken ct);
    Task<(CollabResult Result, Guid? Id)> AddRecipientAsync(long userKey, DateTime now, Guid reportId, Guid recipientUserId, CancellationToken ct);
    Task<CollabResult> ApproveRecipientAsync(long deciderKey, DateTime now, Guid recipientId, CancellationToken ct);
    Task<CollabResult> RemoveRecipientAsync(long userKey, bool isAdmin, Guid recipientId, CancellationToken ct);
    Task<IReadOnlyList<DeliveryRow>?> DeliveriesAsync(long userKey, Guid reportId, int take, CancellationToken ct);
    /// <summary>Queues a job and a delivery record for each approved, active recipient of a report, under the recipient's own access. Returns how many.</summary>
    Task<int> QueueDeliveriesAsync(Guid reportId, string requestJson, string exportType, DateTime now, CancellationToken ct);

    Task<(IReadOnlyList<PackRow> Packs, IReadOnlyList<AgendaRow> Items, IReadOnlyList<HeldRow> Held)> PacksAsync(long userKey, CancellationToken ct);
    Task<(CollabResult Result, Guid? Id)> CreatePackAsync(long userKey, DateTime now, PackSave p, CancellationToken ct);
    Task<CollabResult> UpdatePackAsync(long userKey, Guid packId, PackSave p, CancellationToken ct);
    Task<CollabResult> RecordHeldAsync(long userKey, DateTime now, Guid packId, DateOnly heldOn, string? notes, CancellationToken ct);
    /// <summary>Marks exactly the listed agenda positions as covered on the day, in the caller's own pack.</summary>
    Task<CollabResult> SetCoveredAsync(long userKey, Guid packId, IReadOnlyList<int> positions, DateOnly day, CancellationToken ct);
}

public sealed class DapperReportCollabStore(IDbConnectionFactory db, ICommHub hub) : IReportCollabStore
{
    private static DateTime Utc(DateTime t) => DateTime.SpecifyKind(t, DateTimeKind.Utc);

    private const string RecipientSelect = """
        SELECT rr.PublicId AS RecipientId, r.PublicId AS ReportId, r.ReportName, ru.PublicId AS RecipientUserId, ru.DisplayName AS RecipientName, rr.StatusCode, rq.DisplayName AS RequestedByName,
               rr.RequestedAtUtc, ap.DisplayName AS ApprovedByName, rr.ApprovedAtUtc, rr.RequestedByUserKey AS RequesterKey, rr.RecipientUserKey AS RecipientKey
        FROM app.ReportRecipient rr
        JOIN app.ReportDefinition r ON r.ReportDefinitionKey = rr.ReportDefinitionKey
        JOIN app.AppUser ru ON ru.AppUserKey = rr.RecipientUserKey
        JOIN app.AppUser rq ON rq.AppUserKey = rr.RequestedByUserKey
        LEFT JOIN app.AppUser ap ON ap.AppUserKey = rr.ApprovedByUserKey
        """;

    private static void Fix(RecipientRow r) { r.RequestedAtUtc = Utc(r.RequestedAtUtc); if (r.ApprovedAtUtc is { } a) r.ApprovedAtUtc = Utc(a); }

    public async Task<IReadOnlyList<RecipientRow>?> RecipientsAsync(long userKey, bool isAdmin, Guid reportId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var owner = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ReportDefinition WHERE PublicId = @reportId AND (AppUserKey = @userKey OR @isAdmin = 1)", new { reportId, userKey, isAdmin = isAdmin ? 1 : 0 }, cancellationToken: ct));
        if (owner == 0) return null;
        var rows = (await c.QueryAsync<RecipientRow>(new CommandDefinition($"{RecipientSelect} WHERE r.PublicId = @reportId AND rr.StatusCode <> N'REMOVED' ORDER BY rr.RequestedAtUtc", new { reportId }, cancellationToken: ct))).ToList();
        foreach (var r in rows) Fix(r);
        return rows;
    }

    public async Task<IReadOnlyList<PersonRow>> CandidatesAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PersonRow>(new CommandDefinition("SELECT PublicId AS UserId, DisplayName FROM app.AppUser WHERE UserStatusCode = N'ACTIVE' AND AccessDomainCode = N'EMPLOYEE' AND AppUserKey <> @userKey ORDER BY DisplayName", new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<RecipientRow>> PendingRecipientsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<RecipientRow>(new CommandDefinition($"{RecipientSelect} WHERE rr.StatusCode = N'REQUESTED' ORDER BY rr.RequestedAtUtc", cancellationToken: ct))).ToList();
        foreach (var r in rows) Fix(r);
        return rows;
    }

    public async Task<(CollabResult Result, Guid? Id)> AddRecipientAsync(long userKey, DateTime now, Guid reportId, Guid recipientUserId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var reportKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ReportDefinitionKey FROM app.ReportDefinition WHERE PublicId = @reportId AND AppUserKey = @userKey", new { reportId, userKey }, tx, cancellationToken: ct));
        if (reportKey is null) return (CollabResult.NotFound, null);
        // A recipient is an active person in the employee domain (internal), not the owner.
        var recipientKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT AppUserKey FROM app.AppUser WHERE PublicId = @recipientUserId AND UserStatusCode = N'ACTIVE' AND AccessDomainCode = N'EMPLOYEE' AND AppUserKey <> @userKey", new { recipientUserId, userKey }, tx, cancellationToken: ct));
        if (recipientKey is null) return (CollabResult.InvalidRecipient, null);
        var count = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ReportRecipient WHERE ReportDefinitionKey = @reportKey AND StatusCode <> N'REMOVED'", new { reportKey }, tx, cancellationToken: ct));
        if (count >= ReportCollaboration.MaxRecipients) return (CollabResult.Limit, null);
        var existing = await c.QuerySingleOrDefaultAsync<(long Key, string Status)?>(new CommandDefinition("SELECT ReportRecipientKey AS [Key], StatusCode AS [Status] FROM app.ReportRecipient WHERE ReportDefinitionKey = @reportKey AND RecipientUserKey = @recipientKey", new { reportKey, recipientKey }, tx, cancellationToken: ct));
        Guid id;
        if (existing is { } e)
        {
            if (e.Status != "REMOVED") return (CollabResult.Conflict, null);
            id = await c.QuerySingleAsync<Guid>(new CommandDefinition("UPDATE app.ReportRecipient SET StatusCode = N'REQUESTED', RequestedByUserKey = @userKey, RequestedAtUtc = @now, ApprovedByUserKey = NULL, ApprovedAtUtc = NULL OUTPUT inserted.PublicId WHERE ReportRecipientKey = @key", new { userKey, now, key = e.Key }, tx, cancellationToken: ct));
        }
        else
            id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
                DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
                INSERT INTO app.ReportRecipient(ReportDefinitionKey, RecipientUserKey, RequestedByUserKey, RequestedAtUtc) OUTPUT inserted.PublicId INTO @out VALUES(@reportKey, @recipientKey, @userKey, @now);
                SELECT PublicId FROM @out;
                """, new { reportKey, recipientKey, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return (CollabResult.Ok, id);
    }

    public async Task<CollabResult> ApproveRecipientAsync(long deciderKey, DateTime now, Guid recipientId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var r = await c.QuerySingleOrDefaultAsync<(long Key, long Requester, long Recipient, string Status, string Name)?>(new CommandDefinition(
            "SELECT rr.ReportRecipientKey AS [Key], rr.RequestedByUserKey AS Requester, rr.RecipientUserKey AS Recipient, rr.StatusCode AS [Status], r.ReportName AS Name FROM app.ReportRecipient rr WITH (UPDLOCK) JOIN app.ReportDefinition r ON r.ReportDefinitionKey = rr.ReportDefinitionKey WHERE rr.PublicId = @recipientId", new { recipientId }, tx, cancellationToken: ct));
        if (r is null) return CollabResult.NotFound;
        if (r.Value.Status != "REQUESTED") return CollabResult.Conflict;
        if (!ReportCollaboration.MayApproveRecipient(deciderKey, r.Value.Requester, r.Value.Recipient)) return CollabResult.SelfDecision;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.ReportRecipient SET StatusCode = N'APPROVED', ApprovedByUserKey = @deciderKey, ApprovedAtUtc = @now WHERE ReportRecipientKey = @key", new { deciderKey, now, key = r.Value.Key }, tx, cancellationToken: ct));
        await hub.PublishAsync(c, tx, new CommMessage("REPORT_SHARED", [r.Value.Recipient], "A scheduled report will be sent to you", $"“{r.Value.Name}” will be delivered to you in the app each time it runs.", now)
        {
            SubjectId = recipientId, Route = "/me/reports", ActorUserKey = deciderKey,
        }, ct);
        await tx.CommitAsync(ct);
        return CollabResult.Ok;
    }

    public async Task<CollabResult> RemoveRecipientAsync(long userKey, bool isAdmin, Guid recipientId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The report's owner or an access administrator removes a recipient; for anyone else the recipient does not exist.
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE rr SET StatusCode = N'REMOVED' FROM app.ReportRecipient rr JOIN app.ReportDefinition r ON r.ReportDefinitionKey = rr.ReportDefinitionKey
            WHERE rr.PublicId = @recipientId AND rr.StatusCode <> N'REMOVED' AND (r.AppUserKey = @userKey OR @isAdmin = 1)
            """, new { recipientId, userKey, isAdmin = isAdmin ? 1 : 0 }, cancellationToken: ct));
        return rows == 1 ? CollabResult.Ok : CollabResult.NotFound;
    }

    public async Task<IReadOnlyList<DeliveryRow>?> DeliveriesAsync(long userKey, Guid reportId, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var owner = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ReportDefinition WHERE PublicId = @reportId AND AppUserKey = @userKey", new { reportId, userKey }, cancellationToken: ct));
        if (owner == 0) return null;
        var rows = (await c.QueryAsync<DeliveryRow>(new CommandDefinition("""
            SELECT TOP (@take) ru.DisplayName AS RecipientName, d.ChannelCode, d.QueuedAtUtc, j.ExportStatusCode AS JobStatus, j.FailureCode
            FROM app.ReportDelivery d JOIN app.ReportDefinition r ON r.ReportDefinitionKey = d.ReportDefinitionKey
            JOIN app.AppUser ru ON ru.AppUserKey = d.RecipientUserKey JOIN app.ExportJob j ON j.ExportJobKey = d.ExportJobKey
            WHERE r.PublicId = @reportId ORDER BY d.QueuedAtUtc DESC, d.ReportDeliveryKey DESC
            """, new { reportId, take }, cancellationToken: ct))).ToList();
        foreach (var r in rows) r.QueuedAtUtc = Utc(r.QueuedAtUtc);
        return rows;
    }

    public async Task<int> QueueDeliveriesAsync(Guid reportId, string requestJson, string exportType, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var recipients = (await c.QueryAsync<(long ReportKey, long UserKey)>(new CommandDefinition("""
            SELECT r.ReportDefinitionKey AS ReportKey, u.AppUserKey AS UserKey FROM app.ReportRecipient rr
            JOIN app.ReportDefinition r ON r.ReportDefinitionKey = rr.ReportDefinitionKey JOIN app.AppUser u ON u.AppUserKey = rr.RecipientUserKey
            WHERE r.PublicId = @reportId AND rr.StatusCode = N'APPROVED' AND u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = N'EMPLOYEE'
            """, new { reportId }, tx, cancellationToken: ct))).ToList();
        foreach (var (reportKey, userKey) in recipients)
        {
            var jobKey = await c.QuerySingleAsync<long>(new CommandDefinition("""
                INSERT INTO app.ExportJob(AppUserKey, ReportDefinitionKey, ExportTypeCode, ExportStatusCode, RequestJson, CreatedAtUtc) OUTPUT inserted.ExportJobKey
                VALUES(@userKey, @reportKey, @exportType, N'QUEUED', @requestJson, @now)
                """, new { userKey, reportKey, exportType, requestJson, now }, tx, cancellationToken: ct));
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ReportDelivery(ReportDefinitionKey, RecipientUserKey, ExportJobKey, QueuedAtUtc) VALUES(@reportKey, @userKey, @jobKey, @now)", new { reportKey, userKey, jobKey, now }, tx, cancellationToken: ct));
        }
        await tx.CommitAsync(ct);
        return recipients.Count;
    }

    public async Task<(IReadOnlyList<PackRow> Packs, IReadOnlyList<AgendaRow> Items, IReadOnlyList<HeldRow> Held)> PacksAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var g = await c.QueryMultipleAsync(new CommandDefinition($"""
            SELECT m.PublicId AS PackId, m.Title, m.CadenceCode, m.NextMeetingDate, m.IsActive, CAST(CASE WHEN m.OwnerUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS IsOwner,
              CAST(CASE WHEN {DapperMeetingStore.Runs} THEN 1 ELSE 0 END AS BIT) AS CanRun
              FROM app.MeetingPack m WHERE {DapperMeetingStore.OnPack} ORDER BY m.IsActive DESC, m.NextMeetingDate, m.MeetingPackKey;
            SELECT mp.PublicId AS PackId, i.Position, i.Title, i.ViewRoute, r.PublicId AS ReportId, i.CoveredOn FROM app.MeetingAgendaItem i JOIN app.MeetingPack mp ON mp.MeetingPackKey = i.MeetingPackKey
              LEFT JOIN app.ReportDefinition r ON r.ReportDefinitionKey = i.ReportDefinitionKey
              WHERE mp.MeetingPackKey IN(SELECT m.MeetingPackKey FROM app.MeetingPack m WHERE {DapperMeetingStore.OnPack}) ORDER BY mp.MeetingPackKey, i.Position;
            SELECT mp.PublicId AS PackId, h.HeldOn, u.DisplayName AS HeldByName, h.NotesText FROM app.MeetingHeld h JOIN app.MeetingPack mp ON mp.MeetingPackKey = h.MeetingPackKey
              JOIN app.AppUser u ON u.AppUserKey = h.HeldByUserKey
              WHERE mp.MeetingPackKey IN(SELECT m.MeetingPackKey FROM app.MeetingPack m WHERE {DapperMeetingStore.OnPack}) ORDER BY h.HeldOn DESC, h.MeetingHeldKey DESC;
            """, new { userKey }, cancellationToken: ct));
        return ((await g.ReadAsync<PackRow>()).ToList(), (await g.ReadAsync<AgendaRow>()).ToList(), (await g.ReadAsync<HeldRow>()).ToList());
    }

    private static async Task<CollabResult> ReplaceItemsAsync(System.Data.Common.DbConnection c, System.Data.Common.DbTransaction tx, long packKey, long userKey, PackSave p, CancellationToken ct)
    {
        await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.MeetingAgendaItem WHERE MeetingPackKey = @packKey", new { packKey }, tx, cancellationToken: ct));
        var pos = 0;
        foreach (var (title, route, reportId) in p.Items)
        {
            long? reportKey = null;
            if (reportId is { } rid)
            {
                reportKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ReportDefinitionKey FROM app.ReportDefinition WHERE PublicId = @rid AND AppUserKey = @userKey", new { rid, userKey }, tx, cancellationToken: ct));
                if (reportKey is null) return CollabResult.InvalidReport;
            }
            pos++;
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.MeetingAgendaItem(MeetingPackKey, Position, Title, ViewRoute, ReportDefinitionKey) VALUES(@packKey, @pos, @title, @route, @reportKey)", new { packKey, pos, title, route, reportKey }, tx, cancellationToken: ct));
        }
        return CollabResult.Ok;
    }

    public async Task<(CollabResult Result, Guid? Id)> CreatePackAsync(long userKey, DateTime now, PackSave p, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var (key, id) = await c.QuerySingleAsync<(long Key, Guid Id)>(new CommandDefinition("""
            INSERT INTO app.MeetingPack(OwnerUserKey, Title, CadenceCode, NextMeetingDate, CreatedAtUtc) OUTPUT inserted.MeetingPackKey AS [Key], inserted.PublicId AS Id
            VALUES(@userKey, @title, @cadence, @next, @now)
            """, new { userKey, title = p.Title, cadence = p.Cadence, next = p.Next.ToDateTime(TimeOnly.MinValue), now }, tx, cancellationToken: ct));
        var r = await ReplaceItemsAsync(c, tx, key, userKey, p, ct);
        if (r != CollabResult.Ok) return (r, null);
        await tx.CommitAsync(ct);
        return (CollabResult.Ok, id);
    }

    public async Task<CollabResult> UpdatePackAsync(long userKey, Guid packId, PackSave p, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT MeetingPackKey FROM app.MeetingPack WHERE PublicId = @packId AND OwnerUserKey = @userKey", new { packId, userKey }, tx, cancellationToken: ct));
        if (key is null) return CollabResult.NotFound;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.MeetingPack SET Title = @title, CadenceCode = @cadence, NextMeetingDate = @next, IsActive = COALESCE(@active, IsActive) WHERE MeetingPackKey = @key",
            new { title = p.Title, cadence = p.Cadence, next = p.Next.ToDateTime(TimeOnly.MinValue), active = p.IsActive, key }, tx, cancellationToken: ct));
        var r = await ReplaceItemsAsync(c, tx, key.Value, userKey, p, ct);
        if (r != CollabResult.Ok) return r;
        await tx.CommitAsync(ct);
        return CollabResult.Ok;
    }

    public async Task<CollabResult> SetCoveredAsync(long userKey, Guid packId, IReadOnlyList<int> positions, DateOnly day, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"SELECT m.MeetingPackKey FROM app.MeetingPack m WHERE m.PublicId = @packId AND {DapperMeetingStore.Runs}", new { packId, userKey }, cancellationToken: ct));
        if (key is null) return CollabResult.NotFound;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.MeetingAgendaItem SET CoveredOn = CASE WHEN Position IN @positions THEN @day ELSE NULL END WHERE MeetingPackKey = @key",
            new { key, positions = positions.Count == 0 ? [-1] : positions.ToArray(), day = day.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return CollabResult.Ok;
    }

    public async Task<CollabResult> RecordHeldAsync(long userKey, DateTime now, Guid packId, DateOnly heldOn, string? notes, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var pack = await c.QuerySingleOrDefaultAsync<(long Key, string Cadence, DateTime Next)?>(new CommandDefinition($"SELECT m.MeetingPackKey AS [Key], m.CadenceCode AS Cadence, m.NextMeetingDate AS [Next] FROM app.MeetingPack m WHERE m.PublicId = @packId AND m.IsActive = 1 AND {DapperMeetingStore.Runs}", new { packId, userKey }, tx, cancellationToken: ct));
        if (pack is null) return CollabResult.NotFound;
        var next = ReportCollaboration.Roll(pack.Value.Cadence, DateOnly.FromDateTime(pack.Value.Next), heldOn);
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.MeetingHeld(MeetingPackKey, HeldOn, HeldByUserKey, NotesText, RecordedAtUtc) VALUES(@key, @held, @userKey, @notes, @now)", new { key = pack.Value.Key, held = heldOn.ToDateTime(TimeOnly.MinValue), userKey, notes, now }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.MeetingPack SET NextMeetingDate = @next WHERE MeetingPackKey = @key", new { next = next.ToDateTime(TimeOnly.MinValue), key = pack.Value.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return CollabResult.Ok;
    }
}
