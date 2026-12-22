using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ResidentShareContextRow
{
    public DateTime? MoveInDate { get; set; }
    public int? MoveInOffsetDays { get; set; }
}

public sealed class FamilyShareRow
{
    public Guid PublicId { get; set; }
    public string RelationshipCode { get; set; } = "";
    public string? DisplayName { get; set; }
    public string Email { get; set; } = "";
    public string? PurposeText { get; set; }
    public DateTime SinceUtc { get; set; }
    public DateTime? EndUtc { get; set; }
    public bool EndsAtMoveIn { get; set; }
    public string StatusCode { get; set; } = "";
    /// <summary>Comma-separated topic codes.</summary>
    public string? Topics { get; set; }
}

public sealed class FamilyAccessRow
{
    public string DisplayName { get; set; } = "";
    public string RelationshipCode { get; set; } = "";
    public string WhatCode { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; }
}

public sealed class FamilyScopeRow
{
    public string RelationshipCode { get; set; } = "";
    public string? PropertyName { get; set; }
    public string? PurposeText { get; set; }
    public string SourceCode { get; set; } = "";
    public DateTime StartUtc { get; set; }
    public DateTime? EndUtc { get; set; }
    public bool EndsAtMoveIn { get; set; }
    public string? Topics { get; set; }
}

public sealed class FamilyAssignedTaskRow
{
    public Guid PublicId { get; set; }
    public Guid ShareId { get; set; }
    public string TaskCode { get; set; } = "";
    public DateTime DueDate { get; set; }
    public string StatusCode { get; set; } = "";
    public DateTime? AcknowledgedAtUtc { get; set; }
}

public sealed record ResidentShares(
    IReadOnlyList<FamilyShareRow> Relationships, IReadOnlyList<FamilyShareRow> Invitations, IReadOnlyList<FamilyAccessRow> Log, IReadOnlyList<FamilyAssignedTaskRow> Tasks);

public sealed record NewShareInvitation(
    string RelationshipCode, string Email, string Topics, string Purpose, DateTime? AccessEndUtc, bool EndsAtMoveIn, byte[] TokenHash, DateTime ExpiresAtUtc);

public interface IFamilySharingStore
{
    /// <summary>The signed-in resident's move-in date fields (app.fnResidentSelf). None for anyone else.</summary>
    Task<ResidentShareContextRow?> ResidentAsync(long userKey, CancellationToken ct);
    Task<ResidentShares> SharesAsync(long userKey, CancellationToken ct);
    /// <summary>Null when an open invitation of the same kind to the same address already exists.</summary>
    Task<Guid?> InviteAsync(long userKey, NewShareInvitation invitation, CancellationToken ct);
    /// <summary>Changes one of the resident's own active shares. False when nothing matched.</summary>
    Task<bool> UpdateAsync(long userKey, Guid relationshipId, IReadOnlyList<string> topics, string purpose, DateTime? endUtc, bool endsAtMoveIn, DateTime nowUtc, CancellationToken ct);
    /// <summary>Ends the access, its grants and the person's open sessions. False when the resident has no such active share.</summary>
    Task<bool> RevokeAsync(long userKey, Guid relationshipId, DateTime nowUtc, CancellationToken ct);
    Task<bool> WithdrawInvitationAsync(long userKey, Guid invitationId, CancellationToken ct);
    /// <summary>Gives a task to one of the resident's own active shares that has the tasks topic. False when there is no such share or the task is already on their list.</summary>
    Task<bool> AssignTaskAsync(long userKey, Guid relationshipId, string taskCode, DateOnly dueDate, DateTime nowUtc, CancellationToken ct);
    /// <summary>Takes back one of the resident's own tasks. False when nothing matched.</summary>
    Task<bool> WithdrawTaskAsync(long userKey, Guid taskId, CancellationToken ct);
    /// <summary>The person's own supporter or delegate access in force, recording that they opened it. Null when there is none.</summary>
    Task<FamilyScopeRow?> ScopeAsync(long userKey, Guid? relationshipId, DateOnly today, DateTime nowUtc, CancellationToken ct);
    /// <summary>The person ends their own access. False when there is none.</summary>
    Task<bool> LeaveAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperFamilySharingStore(IDbConnectionFactory db) : IFamilySharingStore
{
    private const string Roles = "(N'SUPPORTER', N'DELEGATE')";

    private const string ActiveTopics = """
        (SELECT STRING_AGG(g.TopicCode, N',') FROM app.ConsentGrant g WHERE g.RelationshipKey = r.RelationshipKey AND g.StatusCode = N'ACTIVE')
        """;

    public async Task<ResidentShareContextRow?> ResidentAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ResidentShareContextRow>(new CommandDefinition("""
            SELECT rp.MoveInDate, rp.MoveInOffsetDays FROM app.fnResidentSelf(@userKey) s
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = s.ResidentProfileKey
            """, new { userKey }, cancellationToken: ct));
    }

    public async Task<ResidentShares> SharesAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var q = await c.QueryMultipleAsync(new CommandDefinition($"""
            SELECT TOP (50) r.PublicId, r.RelationshipCode, u.DisplayName, u.EmailAddress AS Email, r.PurposeText, r.StartUtc AS SinceUtc, r.EndUtc, r.EndsAtMoveIn, r.StatusCode,
                   {ActiveTopics} AS Topics
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.Relationship r ON r.ResidentProfileKey = s.ResidentProfileKey AND r.ProductCode = N'family' AND r.RelationshipCode IN {Roles}
            JOIN app.AppUser u ON u.AppUserKey = r.AppUserKey
            ORDER BY r.StartUtc DESC, r.RelationshipKey DESC;

            SELECT TOP (50) i.PublicId, i.RelationshipCode, i.InviteeEmail AS Email, i.PurposeText, i.CreatedAtUtc AS SinceUtc, i.AccessEndUtc AS EndUtc, i.EndsAtMoveIn,
                   i.StatusCode, i.TopicCodes AS Topics
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.Invitation i ON i.ResidentProfileKey = s.ResidentProfileKey AND i.ProductCode = N'family' AND i.RelationshipCode IN {Roles}
            WHERE i.StatusCode = N'PENDING' AND i.ExpiresAtUtc > SYSUTCDATETIME()
            ORDER BY i.CreatedAtUtc DESC, i.InvitationKey DESC;

            SELECT TOP (50) u.DisplayName, r.RelationshipCode, l.WhatCode, l.OccurredAtUtc
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.Relationship r ON r.ResidentProfileKey = s.ResidentProfileKey AND r.ProductCode = N'family'
            JOIN app.FamilyAccessLog l ON l.RelationshipKey = r.RelationshipKey
            JOIN app.AppUser u ON u.AppUserKey = r.AppUserKey
            ORDER BY l.OccurredAtUtc DESC, l.FamilyAccessLogKey DESC;

            SELECT TOP (100) t.PublicId, r.PublicId AS ShareId, t.TaskCode, t.DueDate, t.StatusCode, t.AcknowledgedAtUtc
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.Relationship r ON r.ResidentProfileKey = s.ResidentProfileKey AND r.ProductCode = N'family' AND r.RelationshipCode IN {Roles}
            JOIN app.FamilyShareTask t ON t.RelationshipKey = r.RelationshipKey AND t.StatusCode <> N'WITHDRAWN'
            ORDER BY t.DueDate, t.FamilyShareTaskKey;
            """, new { userKey }, cancellationToken: ct));
        var relationships = (await q.ReadAsync<FamilyShareRow>()).ToList();
        var invitations = (await q.ReadAsync<FamilyShareRow>()).ToList();
        var log = (await q.ReadAsync<FamilyAccessRow>()).ToList();
        var tasks = (await q.ReadAsync<FamilyAssignedTaskRow>()).ToList();
        return new ResidentShares(relationships, invitations, log, tasks);
    }

    public async Task<bool> AssignTaskAsync(long userKey, Guid relationshipId, string taskCode, DateOnly dueDate, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition($"""
            INSERT INTO app.FamilyShareTask(RelationshipKey, TaskCode, DueDate, CreatedAtUtc)
            SELECT r.RelationshipKey, @taskCode, @due, @nowUtc
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.Relationship r ON r.ResidentProfileKey = s.ResidentProfileKey AND r.ProductCode = N'family' AND r.RelationshipCode IN {Roles}
            WHERE r.PublicId = @relationshipId AND r.StatusCode = N'ACTIVE' AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
              AND EXISTS(SELECT 1 FROM app.ConsentGrant g WHERE g.RelationshipKey = r.RelationshipKey AND g.TopicCode = N'MOVE_IN_TASKS' AND g.StatusCode = N'ACTIVE')
              AND NOT EXISTS(SELECT 1 FROM app.FamilyShareTask t WITH (UPDLOCK, HOLDLOCK) WHERE t.RelationshipKey = r.RelationshipKey AND t.TaskCode = @taskCode AND t.StatusCode <> N'WITHDRAWN')
            """, new { userKey, relationshipId, taskCode, due = dueDate.ToDateTime(TimeOnly.MinValue), nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> WithdrawTaskAsync(long userKey, Guid taskId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition($"""
            UPDATE t SET StatusCode = N'WITHDRAWN', CompletedAtUtc = NULL
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.Relationship r ON r.ResidentProfileKey = s.ResidentProfileKey AND r.ProductCode = N'family' AND r.RelationshipCode IN {Roles}
            JOIN app.FamilyShareTask t ON t.RelationshipKey = r.RelationshipKey
            WHERE t.PublicId = @taskId AND t.StatusCode <> N'WITHDRAWN'
            """, new { userKey, taskId }, cancellationToken: ct)) > 0;
    }

    public async Task<Guid?> InviteAsync(long userKey, NewShareInvitation n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var id = Guid.NewGuid();
        var added = await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.Invitation(PublicId, ProductCode, RelationshipCode, InviteeEmail, ResidentProfileKey, TokenHash, ExpiresAtUtc, CreatedByUserKey,
                                       PurposeText, TopicCodes, AccessEndUtc, EndsAtMoveIn)
            SELECT @id, N'family', @RelationshipCode, @Email, s.ResidentProfileKey, @TokenHash, @ExpiresAtUtc, @userKey, @Purpose, @Topics, @AccessEndUtc, @EndsAtMoveIn
            FROM app.fnResidentSelf(@userKey) s
            WHERE NOT EXISTS(SELECT 1 FROM app.Invitation i WHERE i.ProductCode = N'family' AND i.ResidentProfileKey = s.ResidentProfileKey AND i.RelationshipCode = @RelationshipCode
                             AND i.InviteeEmail = @Email AND i.StatusCode = N'PENDING' AND i.ExpiresAtUtc > SYSUTCDATETIME())
            """, new { id, userKey, n.RelationshipCode, n.Email, n.TokenHash, n.ExpiresAtUtc, n.Purpose, n.Topics, n.AccessEndUtc, n.EndsAtMoveIn }, cancellationToken: ct));
        return added > 0 ? id : null;
    }

    public async Task<bool> UpdateAsync(long userKey, Guid relationshipId, IReadOnlyList<string> topics, string purpose, DateTime? endUtc, bool endsAtMoveIn, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var found = await c.QuerySingleOrDefaultAsync<(long Key, long Grantee)?>(new CommandDefinition($"""
            SELECT r.RelationshipKey, r.AppUserKey FROM app.fnResidentSelf(@userKey) s
            JOIN app.Relationship r WITH (UPDLOCK, ROWLOCK) ON r.ResidentProfileKey = s.ResidentProfileKey AND r.ProductCode = N'family' AND r.RelationshipCode IN {Roles}
            WHERE r.PublicId = @relationshipId AND r.StatusCode = N'ACTIVE' AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
            """, new { userKey, relationshipId, nowUtc }, tx, cancellationToken: ct));
        if (found is null) return false;
        var f = found.Value;
        // A grant that stays is left as it was; one that goes is kept as REVOKED history.
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.Relationship SET PurposeText = @purpose, EndUtc = @endUtc, EndsAtMoveIn = @endsAtMoveIn WHERE RelationshipKey = @key;
            UPDATE app.ConsentGrant SET StatusCode = N'REVOKED', EndUtc = @nowUtc
            WHERE RelationshipKey = @key AND StatusCode = N'ACTIVE' AND TopicCode NOT IN (SELECT value FROM STRING_SPLIT(@topics, N','));
            INSERT INTO app.ConsentGrant(GrantorUserKey, GranteeUserKey, RelationshipKey, TopicCode, StartUtc)
            SELECT @userKey, @grantee, @key, t.value, @nowUtc FROM STRING_SPLIT(@topics, N',') t
            WHERE t.value <> N'' AND NOT EXISTS(SELECT 1 FROM app.ConsentGrant g WHERE g.RelationshipKey = @key AND g.TopicCode = t.value AND g.StatusCode = N'ACTIVE');
            """, new { key = f.Key, grantee = f.Grantee, userKey, purpose, endUtc, endsAtMoveIn, topics = string.Join(',', topics), nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> RevokeAsync(long userKey, Guid relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"""
            SELECT r.RelationshipKey FROM app.fnResidentSelf(@userKey) s
            JOIN app.Relationship r WITH (UPDLOCK, ROWLOCK) ON r.ResidentProfileKey = s.ResidentProfileKey AND r.ProductCode = N'family' AND r.RelationshipCode IN {Roles}
            WHERE r.PublicId = @relationshipId AND r.StatusCode = N'ACTIVE'
            """, new { userKey, relationshipId }, tx, cancellationToken: ct));
        if (key is null) return false;
        await EndAsync(c, tx, key.Value, nowUtc, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> WithdrawInvitationAsync(long userKey, Guid invitationId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition($"""
            UPDATE i SET StatusCode = N'REVOKED' FROM app.Invitation i
            JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = i.ResidentProfileKey
            WHERE i.PublicId = @invitationId AND i.ProductCode = N'family' AND i.RelationshipCode IN {Roles} AND i.StatusCode = N'PENDING'
            """, new { userKey, invitationId }, cancellationToken: ct)) > 0;
    }

    // The only way a supporter or delegate reaches their access: their own relationship, in force.
    private const string OwnShare = """
        FROM app.Relationship r
        JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
        WHERE r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.RelationshipCode IN (N'SUPPORTER', N'DELEGATE') AND r.StatusCode = N'ACTIVE'
          AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc) AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
        """;

    public async Task<FamilyScopeRow?> ScopeAsync(long userKey, Guid? relationshipId, DateOnly today, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var day = today.ToDateTime(TimeOnly.MinValue);
        var key = await c.QueryFirstOrDefaultAsync<long?>(new CommandDefinition($"""
            SELECT TOP (1) r.RelationshipKey {OwnShare}
              AND (r.EndsAtMoveIn = 0 OR @day <= COALESCE(rp.MoveInDate, DATEADD(DAY, rp.MoveInOffsetDays, @day)))
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc, day }, cancellationToken: ct));
        if (key is null) return null;
        // One entry for a visit, not one for every refetch: the five minutes are a starting value, untuned.
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.FamilyAccessLog(RelationshipKey, WhatCode, OccurredAtUtc)
            SELECT @key, N'SCOPE', @nowUtc
            WHERE NOT EXISTS(SELECT 1 FROM app.FamilyAccessLog WHERE RelationshipKey = @key AND WhatCode = N'SCOPE' AND OccurredAtUtc > DATEADD(MINUTE, -5, @nowUtc))
            """, new { key, nowUtc }, cancellationToken: ct));
        return await c.QuerySingleAsync<FamilyScopeRow>(new CommandDefinition($"""
            SELECT r.RelationshipCode, p.PropertyName, r.PurposeText, r.SourceCode, r.StartUtc, r.EndUtc, r.EndsAtMoveIn, {ActiveTopics} AS Topics
            FROM app.Relationship r
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
            JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE r.RelationshipKey = @key
            """, new { key }, cancellationToken: ct));
    }

    public async Task<bool> LeaveAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QueryFirstOrDefaultAsync<long?>(new CommandDefinition($"SELECT TOP (1) r.RelationshipKey {OwnShare} ORDER BY r.StartUtc, r.RelationshipKey",
            new { userKey, relationshipId, nowUtc }, tx, cancellationToken: ct));
        if (key is null) return false;
        await EndAsync(c, tx, key.Value, nowUtc, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private static Task EndAsync(System.Data.Common.DbConnection c, System.Data.Common.DbTransaction tx, long key, DateTime nowUtc, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.Relationship SET StatusCode = N'REVOKED', EndUtc = CASE WHEN @nowUtc > StartUtc THEN @nowUtc ELSE DATEADD(MILLISECOND, 1, StartUtc) END
            WHERE RelationshipKey = @key;
            UPDATE app.ConsentGrant SET StatusCode = N'REVOKED', EndUtc = @nowUtc WHERE RelationshipKey = @key AND StatusCode = N'ACTIVE';
            UPDATE app.AppUser SET SessionsValidFromUtc = @nowUtc WHERE AppUserKey = (SELECT AppUserKey FROM app.Relationship WHERE RelationshipKey = @key);
            """, new { key, nowUtc }, tx, cancellationToken: ct));
}
