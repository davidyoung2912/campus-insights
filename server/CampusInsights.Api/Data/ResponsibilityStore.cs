using System.Data.Common;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ScopeRow
{
    public string ScopeTypeCode { get; set; } = "";
    public Guid ScopeId { get; set; }
    public string ScopeName { get; set; } = "";
    /// <summary>The caller sees every property the scope holds.</summary>
    public bool SeesAll { get; set; }
}

public sealed class PlaceRow
{
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public Guid RegionId { get; set; }
    public Guid OrganizationId { get; set; }
}

public sealed class EntryRow
{
    public string DutyCode { get; set; } = "";
    public string ScopeTypeCode { get; set; } = "";
    public Guid ScopeId { get; set; }
    public Guid PrimaryUserId { get; set; }
    public string PrimaryName { get; set; } = "";
    public Guid? BackupUserId { get; set; }
    public string? BackupName { get; set; }
}

public sealed class WhoRow
{
    public string DutyCode { get; set; } = "";
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public string ScopeTypeCode { get; set; } = "";
    public bool IsBackup { get; set; }
    public int CandidateRank { get; set; }
}

public sealed class OwnershipRow
{
    public string DutyCode { get; set; } = "";
    public Guid? OwnerUserId { get; set; }
    public string? OwnerName { get; set; }
    public bool IsMine { get; set; }
    public string? SourceCode { get; set; }
    public DateTime? AssignedAtUtc { get; set; }
    public DateTime? AcknowledgedAtUtc { get; set; }
    public int NotMineCount { get; set; }
}

public sealed class AssignmentHistoryRow
{
    public string OwnerName { get; set; } = "";
    public string SourceCode { get; set; } = "";
    public string? EndCode { get; set; }
    public string? ReasonText { get; set; }
    public DateTime AssignedAtUtc { get; set; }
}

public enum OwnershipResult { Ok, NotFound, NotYours, InvalidPerson, Closed }

/// <summary>Who answers for what (collaboration C0). Scope is applied in SQL; internal keys stay in here.</summary>
public interface IResponsibilityStore
{
    /// <summary>Gives every open exception that has no owner to the next person in line, and tells them. Returns who got which.</summary>
    Task<IReadOnlyDictionary<Guid, long>> RouteUnownedAsync(DateTime now, CancellationToken ct);
    /// <summary>Passes on every open, unacknowledged exception whose response time has passed (RSP-05). Returns how many were past it.</summary>
    Task<int> SweepMissedAsync(DateTime now, CancellationToken ct);
    Task<OwnershipRow?> OwnershipAsync(long userKey, DateTime now, Guid exceptionId, CancellationToken ct);
    Task<IReadOnlyList<AssignmentHistoryRow>> HistoryAsync(Guid exceptionId, CancellationToken ct);
    Task<OwnershipResult> AcknowledgeAsync(long userKey, DateTime now, Guid exceptionId, CancellationToken ct);
    /// <summary><paramref name="isManager"/> lets someone other than the owner move it; an unowned exception may be assigned by anyone who can see it and write actions.</summary>
    Task<OwnershipResult> AssignAsync(long userKey, DateTime now, Guid exceptionId, Guid toUserId, string? reason, bool isManager, CancellationToken ct);
    Task<OwnershipResult> NotMineAsync(long userKey, DateTime now, Guid exceptionId, string reason, CancellationToken ct);

    Task<IReadOnlyList<ScopeRow>> ScopesAsync(long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<PlaceRow>> PlacesAsync(long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<EntryRow>> EntriesAsync(IReadOnlyCollection<Guid> scopeIds, DateTime now, CancellationToken ct);
    /// <summary>The people in line for every duty at a property; null when the property is out of the caller's scope.</summary>
    Task<IReadOnlyList<WhoRow>?> WhoAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct);
    /// <summary>Staff who can see the whole scope.</summary>
    Task<IReadOnlyList<AssigneeRow>> PeopleAsync(DateTime now, string scopeType, Guid scopeId, int take, CancellationToken ct);
    /// <summary>Ends the current row for the duty at the scope and, with a primary, starts a new one. False when a named person cannot see the whole scope. The caller has checked the scope is theirs.</summary>
    Task<bool> SetAsync(long userKey, DateTime now, string scopeType, Guid scopeId, string dutyCode, Guid? primaryUserId, Guid? backupUserId, CancellationToken ct);
}

public sealed class DapperResponsibilityStore(IDbConnectionFactory db, ICommHub hub) : IResponsibilityStore
{
    private sealed class Unowned
    {
        public long ExceptionKey { get; set; }
        public long PropertyKey { get; set; }
        public Guid ExceptionId { get; set; }
        public string ExceptionTypeCode { get; set; } = "";
        public string? RuleKindCode { get; set; }
        public string Title { get; set; } = "";
    }

    private sealed class Current
    {
        public long ExceptionKey { get; set; }
        public long PropertyKey { get; set; }
        public string ExceptionTypeCode { get; set; } = "";
        public string? RuleKindCode { get; set; }
        public string StatusCode { get; set; } = "";
        public string Title { get; set; } = "";
        public long? AssignmentKey { get; set; }
        public long? OwnerKey { get; set; }
        public string? DutyCode { get; set; }
    }

    // The properties a scope holds, as internal keys, for "can this person see all of it".
    private const string ScopeProperties = """
        SELECT p.PropertyKey FROM dw.DimProperty p
        LEFT JOIN dw.DimRegion g ON g.RegionKey = p.RegionKey
        WHERE (@scopeType = N'PROPERTY' AND p.PublicId = @scopeId)
           OR (@scopeType = N'REGION' AND g.PublicId = @scopeId)
           OR (@scopeType = N'ORGANIZATION' AND EXISTS(SELECT 1 FROM dw.BridgePropertyManagement b JOIN dw.DimOrganization o ON o.OrganizationKey = b.OrganizationKey WHERE b.PropertyKey = p.PropertyKey AND o.PublicId = @scopeId AND b.EffectiveStartDate <= CAST(@now AS DATE) AND (b.EffectiveEndDate IS NULL OR b.EffectiveEndDate > CAST(@now AS DATE))))
        """;

    private const string SeesWholeScope = "NOT EXISTS(" + "SELECT s.PropertyKey FROM (" + ScopeProperties + ") s EXCEPT SELECT a.PropertyKey FROM app.fnAllowedProperty(u.AppUserKey, @now) a)";

    // Someone who could not open the exception must not own it (the same test as app.fnDutyCandidates).
    private const string CanOpen = """
        EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey=ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey=rp.PermissionKey AND pm.PermissionCode=N'PORTFOLIO.READ' WHERE ur.AppUserKey=u.AppUserKey AND ur.EffectiveStartUtc<=@now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc>@now))
        """;

    public async Task<IReadOnlyDictionary<Guid, long>> RouteUnownedAsync(DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var unowned = (await c.QueryAsync<Unowned>(new CommandDefinition("""
            SELECT e.ExceptionKey, e.PropertyKey, e.PublicId AS ExceptionId, e.ExceptionTypeCode, r.RuleKindCode, e.Title
            FROM app.Exception e WITH (UPDLOCK, HOLDLOCK)
            LEFT JOIN ops.ExceptionRule r ON r.ExceptionRuleKey = e.ExceptionRuleKey
            WHERE e.StatusCode IN (N'OPEN', N'IN_PROGRESS') AND e.PropertyKey IS NOT NULL
              AND NOT EXISTS(SELECT 1 FROM app.ExceptionAssignment a WHERE a.ExceptionKey = e.ExceptionKey AND a.EndedAtUtc IS NULL)
            """, transaction: tx, cancellationToken: ct))).ToList();
        var routed = new Dictionary<Guid, long>();
        foreach (var e in unowned)
        {
            var duty = ResponsibilityRules.DutyFor(e.ExceptionTypeCode, e.RuleKindCode);
            var owner = ResponsibilityRules.NextOwner(await CandidatesAsync(c, tx, e.PropertyKey, duty, now, ct), await DeclinedAsync(c, tx, e.ExceptionKey, ct));
            if (owner is null) continue;
            await InsertAsync(c, tx, e.ExceptionKey, owner.Value, duty, ResponsibilityRules.Routed, null, null, now, ct);
            await NotifyOwnerAsync(c, tx, owner.Value, e.ExceptionId, e.Title, now, ct);
            routed[e.ExceptionId] = owner.Value;
        }
        await tx.CommitAsync(ct);
        return routed;
    }

    private sealed class Waiting
    {
        public long AssignmentKey { get; set; }
        public long ExceptionKey { get; set; }
        public long OwnerKey { get; set; }
        public string DutyCode { get; set; } = "";
        public DateTime AssignedAtUtc { get; set; }
        public Guid ExceptionId { get; set; }
        public long PropertyKey { get; set; }
        public string SeverityCode { get; set; } = "";
        public string Title { get; set; } = "";
    }

    public async Task<int> SweepMissedAsync(DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var waiting = (await c.QueryAsync<Waiting>(new CommandDefinition("""
            SELECT a.ExceptionAssignmentKey AS AssignmentKey, a.ExceptionKey, a.OwnerUserKey AS OwnerKey, a.DutyCode, a.AssignedAtUtc,
                   e.PublicId AS ExceptionId, e.PropertyKey, e.SeverityCode, e.Title
            FROM app.ExceptionAssignment a JOIN app.Exception e ON e.ExceptionKey = a.ExceptionKey
            WHERE a.EndedAtUtc IS NULL AND a.AcknowledgedAtUtc IS NULL AND e.StatusCode IN(N'OPEN', N'IN_PROGRESS')
            """, cancellationToken: ct))).ToList();

        var missed = 0;
        foreach (var w in waiting.Where(w => ResponseTargets.IsMissed(ResponseTargets.DueAt(w.SeverityCode, w.AssignedAtUtc), null, now)))
        {
            missed++;
            await using var tx = await c.BeginTransactionAsync(ct);
            var passedOver = new HashSet<long>(await DeclinedAsync(c, tx, w.ExceptionKey, ct)) { w.OwnerKey };
            var next = ResponsibilityRules.NextOwner(await CandidatesAsync(c, tx, w.PropertyKey, w.DutyCode, now, ct), passedOver);
            if (next is { } to)
            {
                await EndAsync(c, tx, w.AssignmentKey, ResponsibilityRules.Missed, now, ct);
                await InsertAsync(c, tx, w.ExceptionKey, to, w.DutyCode, ResponsibilityRules.Escalated, null, null, now, ct);
            }
            // With nobody left the owner keeps it and is told once; otherwise the new owner is told, once per assignment.
            await hub.PublishAsync(c, tx, new CommMessage("EXCEPTION_OVERDUE", [next ?? w.OwnerKey], "An exception missed its response time", w.Title, now)
            {
                SubjectId = w.ExceptionId, PropertyKey = w.PropertyKey, Severity = w.SeverityCode, Route = $"/work/exceptions/{w.ExceptionId:D}",
                DedupText = $"OVERDUE:{w.AssignmentKey}",
            }, ct);
            await tx.CommitAsync(ct);
        }
        return missed;
    }

    public async Task<OwnershipRow?> OwnershipAsync(long userKey, DateTime now, Guid exceptionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var current = await CurrentAsync(c, null, userKey, now, exceptionId, ct);
        if (current is null) return null;
        var row = await c.QuerySingleOrDefaultAsync<OwnershipRow>(new CommandDefinition("""
            SELECT a.DutyCode, u.PublicId AS OwnerUserId, u.DisplayName AS OwnerName, CAST(CASE WHEN a.OwnerUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS IsMine,
                   a.SourceCode, a.AssignedAtUtc, a.AcknowledgedAtUtc
            FROM app.ExceptionAssignment a JOIN app.AppUser u ON u.AppUserKey = a.OwnerUserKey WHERE a.ExceptionAssignmentKey = @key
            """, new { key = current.AssignmentKey, userKey }, cancellationToken: ct))
            ?? new OwnershipRow { DutyCode = ResponsibilityRules.DutyFor(current.ExceptionTypeCode, current.RuleKindCode) };
        row.NotMineCount = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ExceptionAssignment WHERE ExceptionKey = @key AND EndCode = N'NOT_MINE'", new { key = current.ExceptionKey }, cancellationToken: ct));
        return row;
    }

    public async Task<IReadOnlyList<AssignmentHistoryRow>> HistoryAsync(Guid exceptionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AssignmentHistoryRow>(new CommandDefinition("""
            SELECT TOP (50) u.DisplayName AS OwnerName, a.SourceCode, a.EndCode, a.ReasonText, a.AssignedAtUtc
            FROM app.ExceptionAssignment a JOIN app.Exception e ON e.ExceptionKey = a.ExceptionKey JOIN app.AppUser u ON u.AppUserKey = a.OwnerUserKey
            WHERE e.PublicId = @exceptionId ORDER BY a.ExceptionAssignmentKey
            """, new { exceptionId }, cancellationToken: ct))).ToList();
    }

    public async Task<OwnershipResult> AcknowledgeAsync(long userKey, DateTime now, Guid exceptionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var current = await CurrentAsync(c, null, userKey, now, exceptionId, ct);
        if (current is null) return OwnershipResult.NotFound;
        if (current.OwnerKey != userKey) return OwnershipResult.NotYours;
        // Acknowledging twice keeps the first time.
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.ExceptionAssignment SET AcknowledgedAtUtc = @now WHERE ExceptionAssignmentKey = @key AND AcknowledgedAtUtc IS NULL", new { key = current.AssignmentKey, now }, cancellationToken: ct));
        return OwnershipResult.Ok;
    }

    public async Task<OwnershipResult> AssignAsync(long userKey, DateTime now, Guid exceptionId, Guid toUserId, string? reason, bool isManager, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var current = await CurrentAsync(c, tx, userKey, now, exceptionId, ct);
        if (current is null) return OwnershipResult.NotFound;
        if (Lifecycle.ExceptionClosed(current.StatusCode)) return OwnershipResult.Closed;
        if (current.OwnerKey is { } owner && owner != userKey && !isManager) return OwnershipResult.NotYours;
        var to = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"""
            SELECT u.AppUserKey FROM app.AppUser u
            WHERE u.PublicId = @toUserId AND u.UserStatusCode = N'ACTIVE' AND {CanOpen}
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) a WHERE a.PropertyKey = @propertyKey)
            """, new { toUserId, now, propertyKey = current.PropertyKey }, tx, cancellationToken: ct));
        if (to is null) return OwnershipResult.InvalidPerson;
        if (to == current.OwnerKey) return OwnershipResult.Ok;
        await EndAsync(c, tx, current.AssignmentKey, "REASSIGNED", now, ct);
        var source = to == userKey ? ResponsibilityRules.Taken : ResponsibilityRules.Reassigned;
        await InsertAsync(c, tx, current.ExceptionKey, to.Value, current.DutyCode ?? ResponsibilityRules.DutyFor(current.ExceptionTypeCode, current.RuleKindCode), source, reason, userKey, now, ct);
        if (to != userKey) await NotifyOwnerAsync(c, tx, to.Value, exceptionId, current.Title, now, ct);
        await tx.CommitAsync(ct);
        return OwnershipResult.Ok;
    }

    public async Task<OwnershipResult> NotMineAsync(long userKey, DateTime now, Guid exceptionId, string reason, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var current = await CurrentAsync(c, tx, userKey, now, exceptionId, ct);
        if (current is null) return OwnershipResult.NotFound;
        if (Lifecycle.ExceptionClosed(current.StatusCode)) return OwnershipResult.Closed;
        if (current.OwnerKey != userKey) return OwnershipResult.NotYours;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ExceptionAssignment SET EndedAtUtc = @now, EndCode = N'NOT_MINE', ReasonText = @reason WHERE ExceptionAssignmentKey = @key
            """, new { key = current.AssignmentKey, reason, now }, tx, cancellationToken: ct));
        var duty = current.DutyCode!;
        var next = ResponsibilityRules.NextOwner(await CandidatesAsync(c, tx, current.PropertyKey, duty, now, ct), await DeclinedAsync(c, tx, current.ExceptionKey, ct));
        if (next is { } to)
        {
            await InsertAsync(c, tx, current.ExceptionKey, to, duty, ResponsibilityRules.Returned, null, userKey, now, ct);
            await NotifyOwnerAsync(c, tx, to, exceptionId, current.Title, now, ct);
        }
        await tx.CommitAsync(ct);
        return OwnershipResult.Ok;
    }

    public async Task<IReadOnlyList<ScopeRow>> ScopesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ScopeRow>(new CommandDefinition("""
            WITH mine AS (SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @now))
            SELECT N'ORGANIZATION' AS ScopeTypeCode, o.PublicId AS ScopeId, o.OrganizationName AS ScopeName,
                   CAST(CASE WHEN COUNT(*) = COUNT(m.PropertyKey) THEN 1 ELSE 0 END AS BIT) AS SeesAll
            FROM dw.DimOrganization o JOIN dw.BridgePropertyManagement b ON b.OrganizationKey = o.OrganizationKey AND b.EffectiveStartDate <= CAST(@now AS DATE) AND (b.EffectiveEndDate IS NULL OR b.EffectiveEndDate > CAST(@now AS DATE))
                LEFT JOIN mine m ON m.PropertyKey = b.PropertyKey
            GROUP BY o.PublicId, o.OrganizationName HAVING COUNT(m.PropertyKey) > 0
            UNION ALL
            SELECT N'REGION', g.PublicId, g.RegionName, CAST(CASE WHEN COUNT(*) = COUNT(m.PropertyKey) THEN 1 ELSE 0 END AS BIT)
            FROM dw.DimRegion g JOIN dw.DimProperty p ON p.RegionKey = g.RegionKey LEFT JOIN mine m ON m.PropertyKey = p.PropertyKey
            GROUP BY g.PublicId, g.RegionName HAVING COUNT(m.PropertyKey) > 0
            UNION ALL
            SELECT N'PROPERTY', p.PublicId, p.PropertyName, CAST(1 AS BIT) FROM dw.DimProperty p JOIN mine m ON m.PropertyKey = p.PropertyKey
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<PlaceRow>> PlacesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PlaceRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyName, g.PublicId AS RegionId, org.PublicId AS OrganizationId
            FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey JOIN dw.DimRegion g ON g.RegionKey = p.RegionKey
            CROSS APPLY (SELECT TOP (1) o.PublicId FROM dw.BridgePropertyManagement b JOIN dw.DimOrganization o ON o.OrganizationKey = b.OrganizationKey WHERE b.PropertyKey = p.PropertyKey AND b.EffectiveStartDate <= CAST(@now AS DATE) AND (b.EffectiveEndDate IS NULL OR b.EffectiveEndDate > CAST(@now AS DATE)) ORDER BY b.OrganizationKey) org
            ORDER BY p.PropertyName
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<EntryRow>> EntriesAsync(IReadOnlyCollection<Guid> scopeIds, DateTime now, CancellationToken ct)
    {
        if (scopeIds.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<EntryRow>(new CommandDefinition("""
            SELECT r.DutyCode, r.ScopeTypeCode, COALESCE(p.PublicId, g.PublicId, o.PublicId) AS ScopeId, u.PublicId AS PrimaryUserId, u.DisplayName AS PrimaryName,
                   b.PublicId AS BackupUserId, b.DisplayName AS BackupName
            FROM app.Responsibility r
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey
            LEFT JOIN dw.DimRegion g ON g.RegionKey = r.RegionKey
            LEFT JOIN dw.DimOrganization o ON o.OrganizationKey = r.OrganizationKey
            JOIN app.AppUser u ON u.AppUserKey = r.PrimaryUserKey
            LEFT JOIN app.AppUser b ON b.AppUserKey = r.BackupUserKey
            WHERE r.EffectiveStartUtc <= @now AND (r.EffectiveEndUtc IS NULL OR r.EffectiveEndUtc > @now)
              AND COALESCE(p.PublicId, g.PublicId, o.PublicId) IN @scopeIds
            """, new { scopeIds, now }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<WhoRow>?> WhoAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var propertyKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId
            """, new { userKey, now, propertyId }, cancellationToken: ct));
        if (propertyKey is null) return null;
        return (await c.QueryAsync<WhoRow>(new CommandDefinition("""
            SELECT d.DutyCode, u.PublicId AS UserId, u.DisplayName, x.ScopeTypeCode, x.IsBackup, x.CandidateRank
            FROM (SELECT DISTINCT DutyCode FROM app.Responsibility) d
            CROSS APPLY app.fnDutyCandidates(@propertyKey, d.DutyCode, @now) x
            JOIN app.AppUser u ON u.AppUserKey = x.AppUserKey
            ORDER BY d.DutyCode, x.CandidateRank
            """, new { propertyKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<AssigneeRow>> PeopleAsync(DateTime now, string scopeType, Guid scopeId, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AssigneeRow>(new CommandDefinition($"""
            SELECT TOP (@take) u.PublicId AS UserId, u.DisplayName FROM app.AppUser u
            WHERE u.UserStatusCode = N'ACTIVE' AND {CanOpen} AND {SeesWholeScope}
            ORDER BY u.DisplayName, u.AppUserKey
            """, new { now, scopeType, scopeId, take }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> SetAsync(long userKey, DateTime now, string scopeType, Guid scopeId, string dutyCode, Guid? primaryUserId, Guid? backupUserId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var keys = new long?[2];
        var ids = new[] { primaryUserId, backupUserId };
        for (var i = 0; i < ids.Length; i++)
        {
            if (ids[i] is not { } id) continue;
            keys[i] = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"""
                SELECT u.AppUserKey FROM app.AppUser u WHERE u.PublicId = @id AND u.UserStatusCode = N'ACTIVE' AND {CanOpen} AND {SeesWholeScope}
                """, new { id, now, scopeType, scopeId }, tx, cancellationToken: ct));
            if (keys[i] is null) return false;
        }
        var args = new { userKey, now, scopeType, scopeId, dutyCode, primaryKey = keys[0], backupKey = keys[1] };
        const string target = """
            DECLARE @p BIGINT = CASE WHEN @scopeType = N'PROPERTY' THEN (SELECT PropertyKey FROM dw.DimProperty WHERE PublicId = @scopeId) END;
            DECLARE @g BIGINT = CASE WHEN @scopeType = N'REGION' THEN (SELECT RegionKey FROM dw.DimRegion WHERE PublicId = @scopeId) END;
            DECLARE @o BIGINT = CASE WHEN @scopeType = N'ORGANIZATION' THEN (SELECT OrganizationKey FROM dw.DimOrganization WHERE PublicId = @scopeId) END;
            """;
        await c.ExecuteAsync(new CommandDefinition(target + """
            UPDATE app.Responsibility SET EffectiveEndUtc = @now, ChangedByUserKey = @userKey
            WHERE DutyCode = @dutyCode AND EffectiveEndUtc IS NULL AND (PropertyKey = @p OR RegionKey = @g OR OrganizationKey = @o);
            """, args, tx, cancellationToken: ct));
        if (keys[0] is not null)
            await c.ExecuteAsync(new CommandDefinition(target + """
                INSERT INTO app.Responsibility(DutyCode, ScopeTypeCode, PropertyKey, RegionKey, OrganizationKey, PrimaryUserKey, BackupUserKey, EffectiveStartUtc, ChangedByUserKey)
                VALUES(@dutyCode, @scopeType, @p, @g, @o, @primaryKey, @backupKey, @now, @userKey);
                """, args, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    private static async Task<IReadOnlyList<DutyCandidate>> CandidatesAsync(DbConnection c, DbTransaction tx, long propertyKey, string duty, DateTime now, CancellationToken ct)
        => (await c.QueryAsync<DutyCandidate>(new CommandDefinition("SELECT AppUserKey AS UserKey, CandidateRank FROM app.fnDutyCandidates(@propertyKey, @duty, @now)",
            new { propertyKey, duty, now }, tx, cancellationToken: ct))).ToList();

    private static async Task<IReadOnlySet<long>> DeclinedAsync(DbConnection c, DbTransaction tx, long exceptionKey, CancellationToken ct)
        => (await c.QueryAsync<long>(new CommandDefinition("SELECT OwnerUserKey FROM app.ExceptionAssignment WHERE ExceptionKey = @exceptionKey AND EndCode IN(N'NOT_MINE', N'MISSED')",
            new { exceptionKey }, tx, cancellationToken: ct))).ToHashSet();

    private static Task<Current?> CurrentAsync(DbConnection c, DbTransaction? tx, long userKey, DateTime now, Guid exceptionId, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<Current>(new CommandDefinition("""
            SELECT e.ExceptionKey, e.PropertyKey, e.ExceptionTypeCode, r.RuleKindCode, e.StatusCode, e.Title,
                   a.ExceptionAssignmentKey AS AssignmentKey, a.OwnerUserKey AS OwnerKey, a.DutyCode
            FROM app.Exception e
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = e.PropertyKey
            LEFT JOIN ops.ExceptionRule r ON r.ExceptionRuleKey = e.ExceptionRuleKey
            LEFT JOIN app.ExceptionAssignment a ON a.ExceptionKey = e.ExceptionKey AND a.EndedAtUtc IS NULL
            WHERE e.PublicId = @exceptionId
            """, new { userKey, now, exceptionId }, tx, cancellationToken: ct));

    private static Task EndAsync(DbConnection c, DbTransaction tx, long? assignmentKey, string endCode, DateTime now, CancellationToken ct)
        => c.ExecuteAsync(new CommandDefinition("UPDATE app.ExceptionAssignment SET EndedAtUtc = @now, EndCode = @endCode WHERE ExceptionAssignmentKey = @assignmentKey",
            new { assignmentKey, endCode, now }, tx, cancellationToken: ct));

    private static Task InsertAsync(DbConnection c, DbTransaction tx, long exceptionKey, long ownerKey, string duty, string source, string? reason, long? byKey, DateTime now, CancellationToken ct)
        => c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ExceptionAssignment(ExceptionKey, OwnerUserKey, DutyCode, SourceCode, ReasonText, AssignedByUserKey, AssignedAtUtc)
            VALUES(@exceptionKey, @ownerKey, @duty, @source, @reason, @byKey, @now)
            """, new { exceptionKey, ownerKey, duty, source, reason, byKey, now }, tx, cancellationToken: ct));

    private async Task NotifyOwnerAsync(DbConnection c, DbTransaction tx, long toUserKey, Guid exceptionId, string title, DateTime now, CancellationToken ct)
    {
        var e = await c.QuerySingleAsync<(long PropertyKey, string SeverityCode)>(new CommandDefinition(
            "SELECT PropertyKey, SeverityCode FROM app.Exception WHERE PublicId = @exceptionId", new { exceptionId }, tx, cancellationToken: ct));
        await hub.PublishAsync(c, tx, new CommMessage("EXCEPTION_OWNER", [toUserKey], "You own an exception", title, now)
        {
            SubjectId = exceptionId, PropertyKey = e.PropertyKey, Severity = e.SeverityCode, Route = $"/work/exceptions/{exceptionId:D}",
        }, ct);
    }
}
