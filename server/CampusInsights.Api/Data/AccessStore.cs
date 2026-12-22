using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class DelegationRow
{
    public Guid DelegationId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public string RequestedByName { get; set; } = "";
    public Guid DelegateUserId { get; set; }
    public string DelegateName { get; set; } = "";
    public string ScopeType { get; set; } = "";
    public Guid ScopeId { get; set; }
    public string ScopeName { get; set; } = "";
    public string ReasonText { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string StatusCode { get; set; } = "";
    public string? DecidedByName { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? DecisionNote { get; set; }
    // Internal keys: read in this class only, used to apply the two-person rule, never returned.
    public long RequesterKey { get; set; }
    public long DelegateKey { get; set; }
    public long? DeciderKey { get; set; }
}

public sealed class ReviewRow
{
    public Guid GrantId { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = "";
    public string DomainCode { get; set; } = "";
    public string ScopeType { get; set; } = "";
    public Guid ScopeId { get; set; }
    public string ScopeName { get; set; } = "";
    public string GrantType { get; set; } = "";
    public DateTime EffectiveStartUtc { get; set; }
    public DateTime? EffectiveEndUtc { get; set; }
    public string GrantedBy { get; set; } = "";
    public DateTime? LastLoginAtUtc { get; set; }
    public DateTime? LastReviewedAtUtc { get; set; }
    public string? LastDecision { get; set; }
    public long UserKey { get; set; }
}

public sealed class DomainRow
{
    public string DomainCode { get; set; } = "";
    public string Permissions { get; set; } = "";
    public string Roles { get; set; } = "";
    public int Users { get; set; }
}

public sealed class PersonRow
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = "";
}

public enum AccessResult { Ok, NotFound, Conflict, InvalidDelegate, InvalidScope, SelfDecision, Expired, ScopeLost }

public sealed record NewDelegation(Guid DelegateId, string ScopeType, Guid ScopeId, string Reason, DateTime ExpiresAtUtc);

/// <summary>Delegations, access reviews and access domains. Scope is checked in SQL through <c>app.fnAllowedProperty</c>; internal keys are read here and never returned.</summary>
public interface IAccessStore
{
    Task<(AccessResult Result, Guid? Id)> CreateDelegationAsync(long requesterKey, DateTime now, NewDelegation d, CancellationToken ct);
    Task<IReadOnlyList<DelegationRow>> DelegationsAsync(long userKey, bool all, CancellationToken ct);
    Task<DelegationRow?> DelegationAsync(Guid id, CancellationToken ct);
    Task<AccessResult> DecideDelegationAsync(long deciderKey, string deciderSubject, DateTime now, Guid id, bool approve, string? note, CancellationToken ct);
    Task<AccessResult> CancelDelegationAsync(long requesterKey, DateTime now, Guid id, CancellationToken ct);
    Task<AccessResult> RevokeDelegationAsync(long userKey, bool isAdmin, DateTime now, Guid id, CancellationToken ct);

    Task<IReadOnlyList<ReviewRow>> ReviewItemsAsync(DateTime now, CancellationToken ct);
    Task<AccessResult> ReviewAsync(long reviewerKey, DateTime now, Guid grantId, string decision, string? note, CancellationToken ct);
    Task<IReadOnlyList<DomainRow>> DomainsAsync(CancellationToken ct);
    Task<IReadOnlyList<PersonRow>> PeopleAsync(long userKey, CancellationToken ct);
}

public sealed class DapperAccessStore(IDbConnectionFactory db) : IAccessStore
{
    private static DateTime Utc(DateTime t) => DateTime.SpecifyKind(t, DateTimeKind.Utc);

    private const string DelegationSelect = """
        SELECT d.PublicId AS DelegationId, rq.PublicId AS RequestedByUserId, rq.DisplayName AS RequestedByName, dl.PublicId AS DelegateUserId, dl.DisplayName AS DelegateName,
               d.ScopeTypeCode AS ScopeType, COALESCE(r.PublicId, p.PublicId) AS ScopeId, COALESCE(r.RegionName, p.PropertyName) AS ScopeName, d.ReasonText, d.RequestedAtUtc, d.ExpiresAtUtc,
               d.StatusCode, dc.DisplayName AS DecidedByName, d.DecidedAtUtc, d.DecisionNote, d.RequestedByUserKey AS RequesterKey, d.DelegateUserKey AS DelegateKey, d.DecidedByUserKey AS DeciderKey
        FROM app.AccessDelegation d
        JOIN app.AppUser rq ON rq.AppUserKey = d.RequestedByUserKey
        JOIN app.AppUser dl ON dl.AppUserKey = d.DelegateUserKey
        LEFT JOIN app.AppUser dc ON dc.AppUserKey = d.DecidedByUserKey
        LEFT JOIN dw.DimRegion r ON r.RegionKey = d.RegionKey
        LEFT JOIN dw.DimProperty p ON p.PropertyKey = d.PropertyKey
        """;

    private static void Fix(DelegationRow r)
    {
        r.RequestedAtUtc = Utc(r.RequestedAtUtc);
        r.ExpiresAtUtc = Utc(r.ExpiresAtUtc);
        if (r.DecidedAtUtc is { } t) r.DecidedAtUtc = Utc(t);
    }

    public async Task<(AccessResult Result, Guid? Id)> CreateDelegationAsync(long requesterKey, DateTime now, NewDelegation d, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);

        // The delegate is an active person, not the requester, in the requester's own access domain.
        var delegateKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT u.AppUserKey FROM app.AppUser u JOIN app.AppUser me ON me.AppUserKey = @requesterKey
            WHERE u.PublicId = @delegateId AND u.UserStatusCode = N'ACTIVE' AND u.AppUserKey <> @requesterKey AND u.AccessDomainCode = me.AccessDomainCode
            """, new { requesterKey, d.DelegateId }, tx, cancellationToken: ct));
        if (delegateKey is null) return (AccessResult.InvalidDelegate, null);

        long? regionKey = null, propertyKey = null;
        if (d.ScopeType == "PROPERTY")
        {
            propertyKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
                SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@requesterKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @scopeId
                """, new { requesterKey, now, d.ScopeId }, tx, cancellationToken: ct));
            if (propertyKey is null) return (AccessResult.InvalidScope, null);
        }
        else
        {
            // A region can be delegated only when the requester can see every active property in it: nobody delegates more than they have.
            regionKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
                SELECT r.RegionKey FROM dw.DimRegion r
                WHERE r.PublicId = @scopeId
                  AND NOT EXISTS(SELECT 1 FROM dw.DimProperty p WHERE p.RegionKey = r.RegionKey AND p.IsActive = 1
                                 AND NOT EXISTS(SELECT 1 FROM app.fnAllowedProperty(@requesterKey, @now) al WHERE al.PropertyKey = p.PropertyKey))
                """, new { requesterKey, now, d.ScopeId }, tx, cancellationToken: ct));
            if (regionKey is null) return (AccessResult.InvalidScope, null);
        }

        var duplicate = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.AccessDelegation
            WHERE DelegateUserKey = @delegateKey AND StatusCode IN (N'REQUESTED', N'APPROVED') AND ExpiresAtUtc > @now
              AND ((@regionKey IS NOT NULL AND RegionKey = @regionKey) OR (@propertyKey IS NOT NULL AND PropertyKey = @propertyKey))
            """, new { delegateKey, now, regionKey, propertyKey }, tx, cancellationToken: ct));
        if (duplicate > 0) return (AccessResult.Conflict, null);

        var id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.AccessDelegation(RequestedByUserKey, DelegateUserKey, ScopeTypeCode, RegionKey, PropertyKey, ReasonText, RequestedAtUtc, ExpiresAtUtc)
            OUTPUT inserted.PublicId INTO @out
            VALUES(@requesterKey, @delegateKey, @scopeType, @regionKey, @propertyKey, @reason, @now, @expires);
            SELECT PublicId FROM @out;
            """, new { requesterKey, delegateKey, scopeType = d.ScopeType, regionKey, propertyKey, reason = d.Reason, now, expires = d.ExpiresAtUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return (AccessResult.Ok, id);
    }

    public async Task<IReadOnlyList<DelegationRow>> DelegationsAsync(long userKey, bool all, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<DelegationRow>(new CommandDefinition($"""
            SELECT TOP (200) * FROM ({DelegationSelect}) x
            WHERE @all = 1 OR x.RequesterKey = @userKey OR x.DelegateKey = @userKey
            ORDER BY x.RequestedAtUtc DESC
            """, new { all = all ? 1 : 0, userKey }, cancellationToken: ct))).ToList();
        foreach (var r in rows) Fix(r);
        return rows;
    }

    public async Task<DelegationRow?> DelegationAsync(Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<DelegationRow>(new CommandDefinition($"{DelegationSelect} WHERE d.PublicId = @id", new { id }, cancellationToken: ct));
        if (row is not null) Fix(row);
        return row;
    }

    public async Task<AccessResult> DecideDelegationAsync(long deciderKey, string deciderSubject, DateTime now, Guid id, bool approve, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var d = await c.QuerySingleOrDefaultAsync<DelegationRow>(new CommandDefinition($"{DelegationSelect} WHERE d.PublicId = @id", new { id }, tx, cancellationToken: ct));
        if (d is null) return AccessResult.NotFound;
        if (d.StatusCode != AccessRules.Requested) return AccessResult.Conflict;
        if (Utc(d.ExpiresAtUtc) <= now) return AccessResult.Expired;
        if (deciderKey == d.RequesterKey || deciderKey == d.DelegateKey) return AccessResult.SelfDecision;

        long? grantKey = null;
        if (approve)
        {
            // The requester must still be able to see what they are delegating, at the moment it is approved.
            var stillHeld = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
                SELECT CASE WHEN EXISTS(SELECT 1 FROM app.AccessDelegation x WHERE x.PublicId = @id AND (
                          (x.PropertyKey IS NOT NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(x.RequestedByUserKey, @now) al WHERE al.PropertyKey = x.PropertyKey))
                       OR (x.RegionKey IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dw.DimProperty p WHERE p.RegionKey = x.RegionKey AND p.IsActive = 1
                              AND NOT EXISTS(SELECT 1 FROM app.fnAllowedProperty(x.RequestedByUserKey, @now) al WHERE al.PropertyKey = p.PropertyKey))))) THEN 1 ELSE 0 END
                """, new { id, now }, tx, cancellationToken: ct));
            if (stillHeld == 0) return AccessResult.ScopeLost;
            grantKey = await c.QuerySingleAsync<long>(new CommandDefinition("""
                DECLARE @out TABLE(UserScopeGrantKey BIGINT);
                INSERT INTO app.UserScopeGrant(AppUserKey, ScopeTypeCode, RegionKey, PropertyKey, GrantTypeCode, EffectiveStartUtc, EffectiveEndUtc, GrantedBySubject)
                OUTPUT inserted.UserScopeGrantKey INTO @out
                SELECT x.DelegateUserKey, x.ScopeTypeCode, x.RegionKey, x.PropertyKey, N'ALLOW', @now, x.ExpiresAtUtc, @deciderSubject
                FROM app.AccessDelegation x WHERE x.PublicId = @id;
                SELECT UserScopeGrantKey FROM @out;
                """, new { id, now, deciderSubject }, tx, cancellationToken: ct));
        }

        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.AccessDelegation SET StatusCode = @status, DecidedByUserKey = @deciderKey, DecidedAtUtc = @now, DecisionNote = @note, UserScopeGrantKey = @grantKey WHERE PublicId = @id
            """, new { id, status = approve ? AccessRules.Approved : AccessRules.Rejected, deciderKey, now, note, grantKey }, tx, cancellationToken: ct));

        var title = approve ? "Temporary access approved" : "Temporary access request declined";
        var summary = $"{d.ScopeName}, until {d.ExpiresAtUtc:yyyy-MM-dd}";
        foreach (var to in new[] { d.RequesterKey, d.DelegateKey }.Distinct())
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT INTO app.AppNotification(AppUserKey, NotificationTypeCode, Title, Summary, TargetRoute, RelatedEntityPublicId, CreatedAtUtc)
                VALUES(@to, N'ACCESS_DELEGATION', @title, LEFT(@summary, 500), N'/me', @id, @now)
                """, new { to, title, summary, id, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return AccessResult.Ok;
    }

    public async Task<AccessResult> CancelDelegationAsync(long requesterKey, DateTime now, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var exists = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.AccessDelegation WHERE PublicId = @id AND RequestedByUserKey = @requesterKey", new { id, requesterKey }, cancellationToken: ct));
        if (exists == 0) return AccessResult.NotFound;
        var rows = await c.ExecuteAsync(new CommandDefinition("UPDATE app.AccessDelegation SET StatusCode = N'CANCELLED', DecidedAtUtc = @now WHERE PublicId = @id AND StatusCode = N'REQUESTED'", new { id, now }, cancellationToken: ct));
        return rows == 1 ? AccessResult.Ok : AccessResult.Conflict;
    }

    public async Task<AccessResult> RevokeDelegationAsync(long userKey, bool isAdmin, DateTime now, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var d = await c.QuerySingleOrDefaultAsync<DelegationRow>(new CommandDefinition($"{DelegationSelect} WHERE d.PublicId = @id", new { id }, tx, cancellationToken: ct));
        if (d is null || !(isAdmin || userKey == d.RequesterKey || userKey == d.DeciderKey)) return AccessResult.NotFound;
        if (d.StatusCode != AccessRules.Approved || Utc(d.ExpiresAtUtc) <= now) return AccessResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE g SET EffectiveEndUtc = CASE WHEN g.EffectiveStartUtc < @now THEN @now ELSE g.EffectiveEndUtc END
            FROM app.UserScopeGrant g JOIN app.AccessDelegation x ON x.UserScopeGrantKey = g.UserScopeGrantKey WHERE x.PublicId = @id;
            UPDATE app.AccessDelegation SET StatusCode = N'REVOKED' WHERE PublicId = @id;
            """, new { id, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return AccessResult.Ok;
    }

    public async Task<IReadOnlyList<ReviewRow>> ReviewItemsAsync(DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<ReviewRow>(new CommandDefinition("""
            SELECT TOP (500) g.PublicId AS GrantId, u.PublicId AS UserId, u.DisplayName AS UserName, u.AccessDomainCode AS DomainCode, g.ScopeTypeCode AS ScopeType,
                   COALESCE(o.PublicId, r.PublicId, p.PublicId, v.PublicId, pr.PublicId, pa.PublicId) AS ScopeId,
                   COALESCE(o.OrganizationName, r.RegionName, p.PropertyName, v.VehicleName, pr.ProjectName, pa.AgreementCode) AS ScopeName,
                   g.GrantTypeCode AS GrantType, g.EffectiveStartUtc, g.EffectiveEndUtc, g.GrantedBySubject AS GrantedBy, u.LastLoginAtUtc, rv.ReviewedAtUtc AS LastReviewedAtUtc, rv.DecisionCode AS LastDecision,
                   u.AppUserKey AS UserKey
            FROM app.UserScopeGrant g
            JOIN app.AppUser u ON u.AppUserKey = g.AppUserKey
            LEFT JOIN dw.DimOrganization o ON o.OrganizationKey = g.OrganizationKey
            LEFT JOIN dw.DimRegion r ON r.RegionKey = g.RegionKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = g.PropertyKey
            LEFT JOIN dw.DimOwnershipVehicle v ON v.OwnershipVehicleKey = g.OwnershipVehicleKey
            LEFT JOIN dw.DimProject pr ON pr.ProjectKey = g.ProjectKey
            LEFT JOIN dw.FactPartnershipAgreement pa ON pa.PartnershipAgreementKey = g.PartnershipAgreementKey
            OUTER APPLY(SELECT TOP (1) a.ReviewedAtUtc, a.DecisionCode FROM app.AccessReview a WHERE a.UserScopeGrantKey = g.UserScopeGrantKey ORDER BY a.ReviewedAtUtc DESC, a.AccessReviewKey DESC) rv
            WHERE g.EffectiveStartUtc <= @now AND (g.EffectiveEndUtc IS NULL OR g.EffectiveEndUtc > @now)
            ORDER BY u.DisplayName, g.UserScopeGrantKey
            """, new { now }, cancellationToken: ct))).ToList();
        foreach (var r in rows)
        {
            r.EffectiveStartUtc = Utc(r.EffectiveStartUtc);
            if (r.EffectiveEndUtc is { } e) r.EffectiveEndUtc = Utc(e);
            if (r.LastLoginAtUtc is { } l) r.LastLoginAtUtc = Utc(l);
            if (r.LastReviewedAtUtc is { } v) r.LastReviewedAtUtc = Utc(v);
        }
        return rows;
    }

    public async Task<AccessResult> ReviewAsync(long reviewerKey, DateTime now, Guid grantId, string decision, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var g = await c.QuerySingleOrDefaultAsync<(long GrantKey, long UserKey, DateTime Start, DateTime? End)?>(new CommandDefinition(
            "SELECT UserScopeGrantKey AS GrantKey, AppUserKey AS UserKey, EffectiveStartUtc AS Start, EffectiveEndUtc AS [End] FROM app.UserScopeGrant WHERE PublicId = @grantId", new { grantId }, tx, cancellationToken: ct));
        if (g is null) return AccessResult.NotFound;
        if (g.Value.UserKey == reviewerKey) return AccessResult.SelfDecision;
        if (decision == "REVOKED")
        {
            if (Utc(g.Value.Start) >= now || (g.Value.End is { } e && Utc(e) <= now)) return AccessResult.Conflict;
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.UserScopeGrant SET EffectiveEndUtc = @now WHERE UserScopeGrantKey = @key", new { key = g.Value.GrantKey, now }, tx, cancellationToken: ct));
        }
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.AccessReview(UserScopeGrantKey, ReviewedByUserKey, ReviewedAtUtc, DecisionCode, NoteText) VALUES(@key, @reviewerKey, @now, @decision, @note)
            """, new { key = g.Value.GrantKey, reviewerKey, now, decision, note }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return AccessResult.Ok;
    }

    public async Task<IReadOnlyList<DomainRow>> DomainsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DomainRow>(new CommandDefinition("""
            SELECT d.DomainCode,
                   COALESCE((SELECT STRING_AGG(pe.PermissionCode, N';') WITHIN GROUP (ORDER BY pe.PermissionCode) FROM app.AccessDomainPermission dp JOIN app.Permission pe ON pe.PermissionKey = dp.PermissionKey WHERE dp.AccessDomainCode = d.DomainCode), N'') AS Permissions,
                   COALESCE((SELECT STRING_AGG(r.RoleCode, N';') WITHIN GROUP (ORDER BY r.RoleCode) FROM app.Role r WHERE r.AccessDomainCode = d.DomainCode), N'') AS Roles,
                   (SELECT COUNT(*) FROM app.AppUser u WHERE u.AccessDomainCode = d.DomainCode) AS Users
            FROM(VALUES (N'EMPLOYEE'), (N'INVESTOR'), (N'UNIVERSITY_PARTNER'), (N'PLATFORM_ADMIN'), (N'RESIDENT'), (N'FAMILY'), (N'VENDOR'), (N'PROSPECT'), (N'CONNECT'), (N'LEASING_STAFF')) d(DomainCode)
            ORDER BY d.DomainCode
            """, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<PersonRow>> PeopleAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PersonRow>(new CommandDefinition("""
            SELECT u.PublicId AS UserId, u.DisplayName FROM app.AppUser u JOIN app.AppUser me ON me.AppUserKey = @userKey
            WHERE u.AppUserKey <> @userKey AND u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = me.AccessDomainCode ORDER BY u.DisplayName
            """, new { userKey }, cancellationToken: ct))).ToList();
    }
}
