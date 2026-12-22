using Dapper;

namespace CampusInsights.Api.Data;

public sealed class FamilyInviteRow
{
    public Guid PublicId { get; set; }
    public string RelationshipCode { get; set; } = "";
    public string? PropertyName { get; set; }
    public string Status { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
    public string InviteeEmail { get; set; } = "";
    /// <summary>What a resident's own invitation will share (FAM6); null for a staff invitation.</summary>
    public string? TopicCodes { get; set; }
}

public sealed class FamilyInviteListRow
{
    public Guid PublicId { get; set; }
    public string RelationshipCode { get; set; } = "";
    public string ResidentAccountCode { get; set; } = "";
    public string? PropertyName { get; set; }
    public string InviteeEmail { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? AcceptedAtUtc { get; set; }
}

public enum AcceptOutcome { Accepted, NotFound, NotPending, EmailTaken }

public enum RevokeOutcome { NotFound, InvitationRevoked, RelationshipRevoked, Nothing }

public sealed record AcceptedFamilyInvite(AcceptOutcome Outcome, string? RelationshipCode = null, string? PropertyName = null, string? Identifier = null);

public sealed record CreatedInviteRow(bool ResidentFound, bool Duplicate, Guid? PublicId);

public interface IFamilyInvitationStore
{
    Task<FamilyInviteRow?> FindAsync(byte[] tokenHash, CancellationToken ct);
    Task<CreatedInviteRow> CreateAsync(long createdByUserKey, string residentAccountCode, string relationshipCode, string inviteeEmail, byte[] tokenHash, DateTime expiresAtUtc, CancellationToken ct);
    Task<IReadOnlyList<FamilyInviteListRow>> ListAsync(CancellationToken ct);
    /// <summary>Makes the invitee's own account and relationship in one transaction. The account, the relationship and the invitation change together or not at all.</summary>
    Task<AcceptedFamilyInvite> AcceptAsync(byte[] tokenHash, string displayName, string passwordHash, DateTime nowUtc, CancellationToken ct);
    /// <summary>Revokes a pending invitation, or an accepted one's relationship (and the invitee's open sessions).</summary>
    Task<RevokeOutcome> RevokeAsync(Guid publicId, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperFamilyInvitationStore(IDbConnectionFactory db) : IFamilyInvitationStore
{
    private const string Join = """
        FROM app.Invitation i
        JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = i.ResidentProfileKey
        JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
        LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
        """;

    public async Task<FamilyInviteRow?> FindAsync(byte[] tokenHash, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<FamilyInviteRow>(new CommandDefinition($"""
            SELECT i.PublicId, i.RelationshipCode, p.PropertyName, i.StatusCode AS Status, i.ExpiresAtUtc, i.InviteeEmail, i.TopicCodes
            {Join} WHERE i.TokenHash = @tokenHash AND i.ProductCode = N'family'
            """, new { tokenHash }, cancellationToken: ct));
    }

    public async Task<CreatedInviteRow> CreateAsync(long createdByUserKey, string residentAccountCode, string relationshipCode, string inviteeEmail, byte[] tokenHash, DateTime expiresAtUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT rp.ResidentProfileKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            WHERE ra.AccountCode = @residentAccountCode
            """, new { residentAccountCode }, cancellationToken: ct));
        if (profile is null) return new CreatedInviteRow(false, false, null);
        var email = inviteeEmail.Trim().ToLowerInvariant();
        var duplicate = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.Invitation WHERE ProductCode = N'family' AND ResidentProfileKey = @profile AND RelationshipCode = @relationshipCode
              AND InviteeEmail = @email AND StatusCode = N'PENDING'
            """, new { profile, relationshipCode, email }, cancellationToken: ct));
        if (duplicate > 0) return new CreatedInviteRow(true, true, null);
        var id = Guid.NewGuid();
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.Invitation(PublicId, ProductCode, RelationshipCode, InviteeEmail, ResidentProfileKey, TokenHash, ExpiresAtUtc, CreatedByUserKey)
            VALUES(@id, N'family', @relationshipCode, @email, @profile, @tokenHash, @expiresAtUtc, @createdByUserKey)
            """, new { id, relationshipCode, email, profile, tokenHash, expiresAtUtc, createdByUserKey }, cancellationToken: ct));
        return new CreatedInviteRow(true, false, id);
    }

    public async Task<IReadOnlyList<FamilyInviteListRow>> ListAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<FamilyInviteListRow>(new CommandDefinition($"""
            SELECT TOP (200) i.PublicId, i.RelationshipCode, ra.AccountCode AS ResidentAccountCode, p.PropertyName, i.InviteeEmail, i.StatusCode AS Status,
                   i.CreatedAtUtc, i.ExpiresAtUtc, i.AcceptedAtUtc
            {Join} WHERE i.ProductCode = N'family' ORDER BY i.CreatedAtUtc DESC, i.InvitationKey DESC
            """, cancellationToken: ct))).ToList();
    }

    public async Task<AcceptedFamilyInvite> AcceptAsync(byte[] tokenHash, string displayName, string passwordHash, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var inv = await c.QuerySingleOrDefaultAsync<(long Key, string Rel, long Profile, string Email, string Status, DateTime Expires, long CreatedBy, string? Property, string? Purpose, string? Topics, DateTime? AccessEnd, bool EndsAtMoveIn)?>(new CommandDefinition("""
            SELECT i.InvitationKey, i.RelationshipCode, i.ResidentProfileKey, i.InviteeEmail, i.StatusCode, i.ExpiresAtUtc, i.CreatedByUserKey, p.PropertyName,
                   i.PurposeText, i.TopicCodes, i.AccessEndUtc, i.EndsAtMoveIn
            FROM app.Invitation i WITH (UPDLOCK, ROWLOCK)
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = i.ResidentProfileKey
            JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE i.TokenHash = @tokenHash AND i.ProductCode = N'family'
            """, new { tokenHash }, tx, cancellationToken: ct));
        if (inv is null) return new AcceptedFamilyInvite(AcceptOutcome.NotFound);
        var i = inv.Value;
        if (i.Status != "PENDING" || i.Expires <= nowUtc || i.AccessEnd <= nowUtc) return new AcceptedFamilyInvite(AcceptOutcome.NotPending);
        var taken = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.AppUser WHERE EmailAddress = @e OR ExternalSubject = @e", new { e = i.Email }, tx, cancellationToken: ct));
        if (taken > 0) return new AcceptedFamilyInvite(AcceptOutcome.EmailTaken);
        // The invitee's OWN account in the FAMILY domain (the trigger on app.UserRole refuses a role of another domain).
        var userKey = await c.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO app.AppUser(ExternalSubject, DisplayName, EmailAddress, IsSynthetic, AccessDomainCode, PasswordHash)
            OUTPUT INSERTED.AppUserKey VALUES(@e, @displayName, @e, 1, N'FAMILY', @passwordHash)
            """, new { e = i.Email, displayName, passwordHash }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.UserRole(AppUserKey, RoleKey, EffectiveStartUtc) SELECT @userKey, RoleKey, @nowUtc FROM app.Role WHERE RoleCode = N'FAMILY_MEMBER';
            INSERT INTO app.Relationship(AppUserKey, ProductCode, RelationshipCode, ResidentProfileKey, StartUtc, EndUtc, EndsAtMoveIn, PurposeText, SourceCode, GrantedByUserKey)
            VALUES(@userKey, N'family', @rel, @profile, @nowUtc, @accessEnd, @endsAtMoveIn, @purpose,
                   CASE @rel WHEN N'SUPPORTER' THEN N'RESIDENT_INVITATION' WHEN N'DELEGATE' THEN N'RESIDENT_DELEGATION' ELSE N'INVITATION' END, @createdBy);
            DECLARE @relationshipKey BIGINT = SCOPE_IDENTITY();
            INSERT INTO app.ConsentGrant(GrantorUserKey, GranteeUserKey, RelationshipKey, TopicCode, StartUtc)
            SELECT @createdBy, @userKey, @relationshipKey, value, @nowUtc FROM STRING_SPLIT(COALESCE(@topics, N''), N',') WHERE value <> N'';
            UPDATE app.Invitation SET StatusCode = N'ACCEPTED', AcceptedAtUtc = @nowUtc, AcceptedByUserKey = @userKey WHERE InvitationKey = @key;
            """, new { userKey, nowUtc, rel = i.Rel, profile = i.Profile, createdBy = i.CreatedBy, key = i.Key, accessEnd = i.AccessEnd, endsAtMoveIn = i.EndsAtMoveIn, purpose = i.Purpose, topics = i.Topics }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return new AcceptedFamilyInvite(AcceptOutcome.Accepted, i.Rel, i.Property, i.Email);
    }

    public async Task<RevokeOutcome> RevokeAsync(Guid publicId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var inv = await c.QuerySingleOrDefaultAsync<(long Key, string Status, string Rel, long Profile, long? AcceptedBy)?>(new CommandDefinition("""
            SELECT InvitationKey, StatusCode, RelationshipCode, ResidentProfileKey, AcceptedByUserKey FROM app.Invitation WITH (UPDLOCK, ROWLOCK)
            WHERE PublicId = @publicId AND ProductCode = N'family'
            """, new { publicId }, tx, cancellationToken: ct));
        if (inv is null) return RevokeOutcome.NotFound;
        var i = inv.Value;
        if (i.Status == "PENDING")
        {
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.Invitation SET StatusCode = N'REVOKED' WHERE InvitationKey = @key", new { key = i.Key }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return RevokeOutcome.InvitationRevoked;
        }
        if (i.Status == "ACCEPTED" && i.AcceptedBy is { } user)
        {
            var changed = await c.ExecuteAsync(new CommandDefinition("""
                UPDATE app.Relationship SET StatusCode = N'REVOKED', EndUtc = CASE WHEN @nowUtc > StartUtc THEN @nowUtc ELSE DATEADD(MILLISECOND, 1, StartUtc) END
                WHERE AppUserKey = @user AND ProductCode = N'family' AND ResidentProfileKey = @profile AND RelationshipCode = @rel AND StatusCode = N'ACTIVE';
                UPDATE app.AppUser SET SessionsValidFromUtc = @nowUtc WHERE AppUserKey = @user;
                """, new { user, profile = i.Profile, rel = i.Rel, nowUtc }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return changed > 0 ? RevokeOutcome.RelationshipRevoked : RevokeOutcome.Nothing;
        }
        return RevokeOutcome.Nothing;
    }
}
