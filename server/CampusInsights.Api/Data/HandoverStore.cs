using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A handover as the data layer holds it. Keys stay here and in the service.</summary>
public sealed class HandoverRow
{
    public long HandoverKey { get; set; }
    public Guid Id { get; set; }
    public long PropertyKey { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string? DutyCode { get; set; }
    public long FromUserKey { get; set; }
    public Guid FromId { get; set; }
    public string FromName { get; set; } = "";
    public long ToUserKey { get; set; }
    public Guid ToId { get; set; }
    public string ToName { get; set; } = "";
    public long CreatedByUserKey { get; set; }
    public string StatusCode { get; set; } = "";
    public string? NoteText { get; set; }
    public string? ReasonText { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? AnsweredAtUtc { get; set; }
    public int MovedDutyCount { get; set; }
    public int MovedExceptionCount { get; set; }
    public int MovedCaseCount { get; set; }
    public int MovedChannelCount { get; set; }
    public int MovedNoteCount { get; set; }
}

public enum HandoverWrite { Ok, NoPerson, NothingToMove, AlreadyOffered, NotOpen }

public interface IHandoverStore
{
    /// <summary>The properties the person sees, each with the staff who see it and can change work there.</summary>
    Task<IReadOnlyList<HandoverProperty>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>Offers the person is part of; with `all`, every offer at a property they see.</summary>
    Task<IReadOnlyList<HandoverRow>> ListAsync(long userKey, DateTime now, bool all, CancellationToken ct);
    Task<HandoverRow?> FindAsync(long userKey, DateTime now, Guid id, bool all, CancellationToken ct);
    /// <summary>What `fromId` holds at the property now, or null when the property or the person is out of reach.</summary>
    Task<IReadOnlyList<HandoverItem>?> ItemsAsync(long userKey, DateTime now, Guid propertyId, string? dutyCode, Guid fromId, CancellationToken ct);
    Task<(HandoverWrite Result, Guid Id)> OfferAsync(long userKey, DateTime now, HandoverCreateRequest request, Guid fromId, CancellationToken ct);
    Task<HandoverWrite> AcceptAsync(long userKey, DateTime now, HandoverRow row, CancellationToken ct);
    Task<HandoverWrite> CloseAsync(long userKey, DateTime now, HandoverRow row, string status, string? reason, CancellationToken ct);
}

public sealed class DapperHandoverStore(IDbConnectionFactory db, ICommHub hub) : IHandoverStore
{
    private const string Route = "/work/handovers";

    private const string Select = """
        SELECT h.HandoverPackKey AS HandoverKey, h.PublicId AS Id, h.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, h.DutyCode,
          h.FromUserKey, f.PublicId AS FromId, f.DisplayName AS FromName, h.ToUserKey, t.PublicId AS ToId, t.DisplayName AS ToName,
          h.CreatedByUserKey, h.StatusCode, h.NoteText, h.ReasonText, h.CreatedAtUtc, h.AnsweredAtUtc,
          h.MovedDutyCount, h.MovedExceptionCount, h.MovedCaseCount, h.MovedChannelCount, h.MovedNoteCount
        FROM app.HandoverPack h
        JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = h.PropertyKey
        JOIN dw.DimProperty p ON p.PropertyKey = h.PropertyKey
        JOIN app.AppUser f ON f.AppUserKey = h.FromUserKey JOIN app.AppUser t ON t.AppUserKey = h.ToUserKey
        WHERE (@all = 1 OR h.FromUserKey = @userKey OR h.ToUserKey = @userKey OR h.CreatedByUserKey = @userKey)
        """;

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    private static HandoverRow Fix(HandoverRow r)
    {
        r.CreatedAtUtc = Utc(r.CreatedAtUtc);
        if (r.AnsweredAtUtc is { } at) r.AnsweredAtUtc = Utc(at);
        return r;
    }

    public async Task<IReadOnlyList<HandoverProperty>> PropertiesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<(Guid PropertyId, string PropertyName, Guid UserId, string DisplayName)>(new CommandDefinition("""
            SELECT p.PublicId, p.PropertyName, u.PublicId, u.DisplayName
            FROM app.fnAllowedProperty(@userKey, @now) a
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            JOIN app.AppUser u ON u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = N'EMPLOYEE'
            WHERE EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey = rp.PermissionKey AND pm.PermissionCode = N'ACTIONS.WRITE'
                    WHERE ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now))
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = a.PropertyKey)
            ORDER BY p.PropertyName, u.DisplayName
            """, new { userKey, now }, cancellationToken: ct));
        return rows.GroupBy(r => (r.PropertyId, r.PropertyName))
            .Select(g => new HandoverProperty(g.Key.PropertyId, g.Key.PropertyName, g.Select(r => new HandoverPerson(r.UserId, r.DisplayName)).ToList()))
            .ToList();
    }

    public async Task<IReadOnlyList<HandoverRow>> ListAsync(long userKey, DateTime now, bool all, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<HandoverRow>(new CommandDefinition(
            Select + " ORDER BY CASE WHEN h.StatusCode = N'OFFERED' THEN 0 ELSE 1 END, h.CreatedAtUtc DESC, h.HandoverPackKey DESC",
            new { userKey, now, all }, cancellationToken: ct))).Select(Fix).ToList();
    }

    public async Task<HandoverRow?> FindAsync(long userKey, DateTime now, Guid id, bool all, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<HandoverRow>(new CommandDefinition(Select + " AND h.PublicId = @id", new { userKey, now, all, id }, cancellationToken: ct));
        return row is null ? null : Fix(row);
    }

    public async Task<IReadOnlyList<HandoverItem>?> ItemsAsync(long userKey, DateTime now, Guid propertyId, string? dutyCode, Guid fromId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var keys = await KeysAsync(c, null, userKey, now, propertyId, fromId, ct);
        if (keys is not { } k) return null;
        return await ReadItemsAsync(c, null, k.PropertyKey, dutyCode, k.PersonKey, now, ct);
    }

    private sealed class Place
    {
        public long PropertyKey { get; set; }
        public long PersonKey { get; set; }
    }

    private static Task<Place?> KeysAsync(DbConnection c, DbTransaction? tx, long userKey, DateTime now, Guid propertyId, Guid personId, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<Place>(new CommandDefinition("""
            SELECT p.PropertyKey, u.AppUserKey AS PersonKey
            FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey
            JOIN app.AppUser u ON u.PublicId = @personId AND u.AccessDomainCode = N'EMPLOYEE'
            WHERE p.PublicId = @propertyId
            """, new { userKey, now, propertyId, personId }, tx, cancellationToken: ct));

    private sealed class DutyRow
    {
        public string DutyCode { get; set; } = "";
        public string ScopeTypeCode { get; set; } = "";
        public long PrimaryUserKey { get; set; }
        public long? BackupUserKey { get; set; }
    }

    /// <summary>For each duty, the row that applies at the property: its own, else its region's, else the organization's.</summary>
    private static async Task<IReadOnlyList<DutyRow>> DutiesAsync(DbConnection c, DbTransaction? tx, long propertyKey, string? dutyCode, DateTime now, CancellationToken ct) =>
        (await c.QueryAsync<DutyRow>(new CommandDefinition("""
            SELECT DutyCode, ScopeTypeCode, PrimaryUserKey, BackupUserKey FROM(
              SELECT r.DutyCode, r.ScopeTypeCode, r.PrimaryUserKey, r.BackupUserKey,
                ROW_NUMBER() OVER(PARTITION BY r.DutyCode ORDER BY CASE r.ScopeTypeCode WHEN N'PROPERTY' THEN 0 WHEN N'REGION' THEN 1 ELSE 2 END) AS Nearest
              FROM dw.DimProperty p
              JOIN dw.DimRegion g ON g.RegionKey = p.RegionKey /* the organization row applies to every property */
              JOIN app.Responsibility r ON r.EffectiveStartUtc <= @now AND (r.EffectiveEndUtc IS NULL OR r.EffectiveEndUtc > @now)
                AND (r.PropertyKey = p.PropertyKey OR r.RegionKey = g.RegionKey OR r.OrganizationKey IS NOT NULL)
              WHERE p.PropertyKey = @propertyKey AND (@dutyCode IS NULL OR r.DutyCode = @dutyCode)) x
            WHERE x.Nearest = 1 ORDER BY x.DutyCode
            """, new { propertyKey, dutyCode, now }, tx, cancellationToken: ct))).ToList();

    private sealed class Held
    {
        public string Kind { get; set; } = "";
        public Guid Id { get; set; }
        public string Label { get; set; } = "";
    }

    private const string HeldSql = """
        SELECT N'EXCEPTION' AS Kind, e.PublicId AS Id, e.Title AS Label
        FROM app.ExceptionAssignment x JOIN app.Exception e ON e.ExceptionKey = x.ExceptionKey
        WHERE x.EndedAtUtc IS NULL AND x.OwnerUserKey = @person AND e.PropertyKey = @propertyKey AND e.StatusCode IN(N'OPEN', N'IN_PROGRESS') AND (@dutyCode IS NULL OR x.DutyCode = @dutyCode)
        UNION ALL
        SELECT N'CASE', k.PublicId, k.Title FROM app.CaseFile k WHERE @dutyCode IS NULL AND k.PropertyKey = @propertyKey AND k.LeadUserKey = @person AND k.StageCode <> N'CLOSED'
        UNION ALL
        SELECT N'ACTION', i.PublicId, i.Title FROM app.ActionItem i
        WHERE @dutyCode IS NULL AND i.PropertyKey = @propertyKey AND i.AssignedToUserKey = @person AND i.StatusCode IN(N'OPEN', N'IN_PROGRESS', N'BLOCKED')
        UNION ALL
        SELECT N'CHANNEL', b.PublicId, N'#' + b.ChannelName FROM comm.SlackChannelBinding b
        WHERE b.PropertyKey = @propertyKey AND b.StatusCode = N'ACTIVE' AND (b.OwnerUserKey = @person OR b.BackupUserKey = @person) AND (@dutyCode IS NULL OR b.DutyCode = @dutyCode)
        UNION ALL
        SELECT N'ANSWER', n.PublicId, n.Title FROM app.KnowledgeNote n
        WHERE n.PropertyKey = @propertyKey AND n.StatusCode = N'CURRENT' AND n.OwnerUserKey = @person AND (@dutyCode IS NULL OR n.DutyCode = @dutyCode)
        """;

    private static async Task<IReadOnlyList<HandoverItem>> ReadItemsAsync(DbConnection c, DbTransaction? tx, long propertyKey, string? dutyCode, long person, DateTime now, CancellationToken ct)
    {
        var duties = (await DutiesAsync(c, tx, propertyKey, dutyCode, now, ct))
            .Where(d => d.PrimaryUserKey == person || d.BackupUserKey == person)
            .Select(d => new HandoverItem("DUTY", null, ResponsibilityRules.Label(d.DutyCode) + (d.PrimaryUserKey == person ? "" : " (backup)"), "/me/responsibilities", true));
        var held = (await c.QueryAsync<Held>(new CommandDefinition(HeldSql, new { propertyKey, dutyCode, person }, tx, cancellationToken: ct)))
            .Select(h => new HandoverItem(h.Kind, h.Id, h.Label, h.Kind switch
            {
                "EXCEPTION" => $"/work/exceptions/{h.Id:D}",
                "CASE" => $"/work/cases/{h.Id:D}",
                "ACTION" => $"/work/actions/{h.Id:D}",
                "ANSWER" => $"/work/answers?note={h.Id:D}",
                _ => null,
            }, h.Kind != "ACTION"));
        return duties.Concat(held).ToList();
    }

    public async Task<(HandoverWrite Result, Guid Id)> OfferAsync(long userKey, DateTime now, HandoverCreateRequest r, Guid fromId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var from = await KeysAsync(c, tx, userKey, now, r.PropertyId, fromId, ct);
        if (from is null) return (HandoverWrite.NoPerson, default);
        var to = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            $"SELECT u.AppUserKey FROM app.AppUser u WHERE u.PublicId = @userId AND {DapperCaseStore.Staff}",
            new { propertyKey = from.PropertyKey, now, permission = Auth.PermissionCodes.ActionsWrite, userId = r.ToUserId }, tx, cancellationToken: ct));
        if (to is not { } toKey || toKey == from.PersonKey) return (HandoverWrite.NoPerson, default);
        var args = new { propertyKey = from.PropertyKey, fromKey = from.PersonKey, toKey, dutyCode = r.DutyCode, note = r.Note?.Trim() is { Length: > 0 } n ? n : null, userKey, now };
        if (await c.ExecuteScalarAsync<int>(new CommandDefinition("""
                SELECT COUNT(*) FROM app.HandoverPack WITH (UPDLOCK, HOLDLOCK)
                WHERE PropertyKey = @propertyKey AND FromUserKey = @fromKey AND StatusCode = N'OFFERED' AND (DutyCode IS NULL OR @dutyCode IS NULL OR DutyCode = @dutyCode)
                """, args, tx, cancellationToken: ct)) > 0)
            return (HandoverWrite.AlreadyOffered, default);
        if ((await ReadItemsAsync(c, tx, from.PropertyKey, r.DutyCode, from.PersonKey, now, ct)).All(i => !i.Moves)) return (HandoverWrite.NothingToMove, default);
        var id = await c.ExecuteScalarAsync<Guid>(new CommandDefinition("""
            INSERT app.HandoverPack(PropertyKey, DutyCode, FromUserKey, ToUserKey, NoteText, StatusCode, CreatedByUserKey, CreatedAtUtc)
            OUTPUT inserted.PublicId VALUES(@propertyKey, @dutyCode, @fromKey, @toKey, @note, N'OFFERED', @userKey, @now)
            """, args, tx, cancellationToken: ct));
        await NotifyAsync(c, tx, "HANDOVER_OFFERED", [toKey], userKey, id, from.PropertyKey, "Work is being handed over to you", now, ct);
        await tx.CommitAsync(ct);
        return (HandoverWrite.Ok, id);
    }

    public async Task<HandoverWrite> AcceptAsync(long userKey, DateTime now, HandoverRow row, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var args = new { row.HandoverKey, row.PropertyKey, dutyCode = row.DutyCode, from = row.FromUserKey, to = row.ToUserKey, userKey, now };
        if (await c.ExecuteAsync(new CommandDefinition(
                "UPDATE app.HandoverPack SET StatusCode = N'ACCEPTED', AnsweredAtUtc = @now WHERE HandoverPackKey = @HandoverKey AND StatusCode = N'OFFERED'", args, tx, cancellationToken: ct)) != 1)
            return HandoverWrite.NotOpen;

        // Duties: the row that applies here is replaced by one for this property, so a regional row stays as it is for the other properties.
        var duties = 0;
        foreach (var d in await DutiesAsync(c, tx, row.PropertyKey, row.DutyCode, now, ct))
        {
            if (HandoverRules.Replace(new DutyHolders(d.PrimaryUserKey, d.BackupUserKey), row.FromUserKey, row.ToUserKey) is not { } next) continue;
            var values = new { d.DutyCode, row.PropertyKey, primary = next.PrimaryUserKey, backup = next.BackupUserKey, userKey, now };
            await c.ExecuteAsync(new CommandDefinition(
                "UPDATE app.Responsibility SET EffectiveEndUtc = @now, ChangedByUserKey = @userKey WHERE PropertyKey = @PropertyKey AND DutyCode = @DutyCode AND EffectiveEndUtc IS NULL", values, tx, cancellationToken: ct));
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT app.Responsibility(DutyCode, ScopeTypeCode, PropertyKey, PrimaryUserKey, BackupUserKey, EffectiveStartUtc, ChangedByUserKey)
                VALUES(@DutyCode, N'PROPERTY', @PropertyKey, @primary, @backup, @now, @userKey)
                """, values, tx, cancellationToken: ct));
            duties++;
        }

        var exceptions = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            DECLARE @moved TABLE(ExceptionKey BIGINT, DutyCode NVARCHAR(20));
            UPDATE x SET EndedAtUtc = @now, EndCode = N'REASSIGNED'
            OUTPUT inserted.ExceptionKey, inserted.DutyCode INTO @moved
            FROM app.ExceptionAssignment x JOIN app.Exception e ON e.ExceptionKey = x.ExceptionKey
            WHERE x.EndedAtUtc IS NULL AND x.OwnerUserKey = @from AND e.PropertyKey = @PropertyKey AND e.StatusCode IN(N'OPEN', N'IN_PROGRESS') AND (@dutyCode IS NULL OR x.DutyCode = @dutyCode);
            INSERT app.ExceptionAssignment(ExceptionKey, OwnerUserKey, DutyCode, SourceCode, ReasonText, AssignedByUserKey, AssignedAtUtc)
            SELECT ExceptionKey, @to, DutyCode, N'REASSIGNED', N'Handed over', @userKey, @now FROM @moved;
            SELECT COUNT(*) FROM @moved;
            """, args, tx, cancellationToken: ct));

        var cases = row.DutyCode is null ? await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            DECLARE @cases TABLE(CaseFileKey BIGINT);
            UPDATE app.CaseFile SET LeadUserKey = @to, OfferedUserKey = NULL OUTPUT inserted.CaseFileKey INTO @cases
            WHERE PropertyKey = @PropertyKey AND LeadUserKey = @from AND StageCode <> N'CLOSED';
            INSERT app.CaseEvent(CaseFileKey, KindCode, DetailText, ByUserKey, AtUtc)
            SELECT CaseFileKey, N'LEAD', (SELECT DisplayName FROM app.AppUser WHERE AppUserKey = @to) + N' took the lead by handover', @userKey, @now FROM @cases;
            SELECT COUNT(*) FROM @cases;
            """, args, tx, cancellationToken: ct)) : 0;

        var channels = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE comm.SlackChannelBinding
            SET OwnerUserKey = CASE WHEN OwnerUserKey = @from THEN @to ELSE OwnerUserKey END,
                BackupUserKey = CASE WHEN OwnerUserKey = @from AND BackupUserKey = @to THEN NULL
                                     WHEN BackupUserKey = @from AND OwnerUserKey = @to THEN NULL
                                     WHEN BackupUserKey = @from THEN @to ELSE BackupUserKey END,
                UpdatedAtUtc = @now
            WHERE PropertyKey = @PropertyKey AND StatusCode = N'ACTIVE' AND (OwnerUserKey = @from OR BackupUserKey = @from) AND (@dutyCode IS NULL OR DutyCode = @dutyCode)
            """, args, tx, cancellationToken: ct));

        var notes = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.KnowledgeNote SET OwnerUserKey = @to, UpdatedAtUtc = @now
            WHERE PropertyKey = @PropertyKey AND StatusCode = N'CURRENT' AND OwnerUserKey = @from AND (@dutyCode IS NULL OR DutyCode = @dutyCode)
            """, args, tx, cancellationToken: ct));

        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.HandoverPack SET MovedDutyCount = @duties, MovedExceptionCount = @exceptions, MovedCaseCount = @cases, MovedChannelCount = @channels, MovedNoteCount = @notes
            WHERE HandoverPackKey = @HandoverKey
            """, new { row.HandoverKey, duties, exceptions, cases, channels, notes }, tx, cancellationToken: ct));
        await NotifyAsync(c, tx, "HANDOVER_ANSWERED", [row.FromUserKey, row.CreatedByUserKey], userKey, row.Id, row.PropertyKey, $"{row.ToName} accepted a handover", now, ct);
        await tx.CommitAsync(ct);
        return HandoverWrite.Ok;
    }

    public async Task<HandoverWrite> CloseAsync(long userKey, DateTime now, HandoverRow row, string status, string? reason, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        if (await c.ExecuteAsync(new CommandDefinition(
                "UPDATE app.HandoverPack SET StatusCode = @status, ReasonText = @reason, AnsweredAtUtc = @now WHERE HandoverPackKey = @HandoverKey AND StatusCode = N'OFFERED'",
                new { row.HandoverKey, status, reason, now }, tx, cancellationToken: ct)) != 1)
            return HandoverWrite.NotOpen;
        if (status == HandoverRules.Returned)
            await NotifyAsync(c, tx, "HANDOVER_ANSWERED", [row.FromUserKey, row.CreatedByUserKey], userKey, row.Id, row.PropertyKey, $"{row.ToName} returned a handover", now, ct);
        await tx.CommitAsync(ct);
        return HandoverWrite.Ok;
    }

    private Task NotifyAsync(DbConnection c, DbTransaction tx, string code, IReadOnlyCollection<long> to, long actor, Guid id, long propertyKey, string title, DateTime now, CancellationToken ct)
    {
        var others = to.Where(k => k != actor).Distinct().ToList();
        return others.Count == 0 ? Task.CompletedTask : hub.PublishAsync(c, tx, new CommMessage(code, others, title, "Open Handovers to see what is in it.", now)
        {
            SubjectId = id, PropertyKey = propertyKey, Route = Route, ActorUserKey = actor,
        }, ct);
    }
}
