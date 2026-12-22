using System.Data;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class LeasingPartyRow
{
    public long Key { get; set; }
    public Guid PublicId { get; set; }
    public long ApplicationKey { get; set; }
    public string KindCode { get; set; } = "";
    public string InviteeEmail { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? ApplicantTypeCode { get; set; }
    public string IdentityStateCode { get; set; } = "";
}

/// <summary>A party's view of the application they are on: no detail, document or message of the applicant's.</summary>
public sealed class PartyApplicationRow
{
    public long PropertyKey { get; set; }
    public string PropertyName { get; set; } = "";
    public string ApplicantName { get; set; } = "";
    public string HandoffStatusCode { get; set; } = "";
    public DateTime StartedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
}

public sealed record FeeRow(string FeeCode, string LabelText, string DetailText, decimal Amount);
public sealed record PaymentRow(string FeeCode, decimal Amount, string ReferenceCode, DateTime PaidAtUtc);
/// <summary>PartyKey is null for the applicant's own signature.</summary>
public sealed record SignatureRow(long? PartyKey, string StatusCode, string ReferenceCode, DateTime ObservedAtUtc);

public sealed class PartyInvitationRow
{
    public string KindCode { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string ApplicantName { get; set; } = "";
    public string InviteeEmail { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
}

public sealed record AcceptedParty(AcceptOutcome Outcome, string? KindCode = null, string? PropertyName = null, string? Identifier = null, Guid? PublicId = null);

/// <summary>
/// LSG11: invitations, a party's own items, payments and signatures. An applicant's calls are keyed by their application and a party's by their own account; no key comes from a request.
/// Every write is one transaction that re-checks the state it changes and answers false when the state has moved on.
/// </summary>
public interface ILeasingPartyStore
{
    /// <summary>Every invitation of an application that was not withdrawn, oldest first.</summary>
    Task<IReadOnlyList<LeasingPartyRow>> PartiesAsync(long applicationKey, CancellationToken ct);
    /// <summary>False when a live invitation of that kind already exists.</summary>
    Task<bool> InviteAsync(long applicationKey, string kind, string email, byte[] tokenHash, Guid id, DateTime expiresUtc, DateTime nowUtc, CancellationToken ct);
    /// <summary>Withdraws an invitation, or removes an accepted person: their relationship ends and their sessions close.</summary>
    Task<bool> RemoveAsync(long applicationKey, Guid partyId, DateTime nowUtc, CancellationToken ct);
    Task<PartyInvitationRow?> FindInvitationAsync(byte[] tokenHash, CancellationToken ct);
    /// <summary>Makes the invitee's own account and relationship in one transaction.</summary>
    Task<AcceptedParty> AcceptAsync(byte[] tokenHash, string displayName, string passwordHash, DateTime nowUtc, CancellationToken ct);

    Task<LeasingPartyRow?> CurrentPartyAsync(long userKey, CancellationToken ct);
    Task<PartyApplicationRow?> ApplicationForPartyAsync(long applicationKey, CancellationToken ct);
    Task<IReadOnlyList<LeasingDocumentRow>> PartyDocumentsAsync(long partyKey, CancellationToken ct);
    Task<bool> SetPartyIdentityAsync(long partyKey, string from, string to, CancellationToken ct);
    Task SetPartyTypeAsync(long partyKey, string applicantType, CancellationToken ct);
    Task<bool> AddPartyDocumentAsync(long partyKey, string requirementCode, string sampleCode, Guid id, string reference, DateTime nowUtc, CancellationToken ct);
    Task<bool> ReviewPartyDocumentAsync(long partyKey, Guid documentId, string status, string? reasonCode, DateTime nowUtc, CancellationToken ct);

    Task<IReadOnlyList<FeeRow>> FeesAsync(long propertyKey, CancellationToken ct);
    Task<IReadOnlyList<PaymentRow>> PaymentsAsync(long applicationKey, CancellationToken ct);
    /// <summary>False when that fee was already paid.</summary>
    Task<bool> PayAsync(long applicationKey, string feeCode, decimal amount, string reference, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<SignatureRow>> SignaturesAsync(long applicationKey, CancellationToken ct);
    /// <summary>Records what the signature service reports. A signature once signed never changes.</summary>
    Task<bool> SignAsync(long applicationKey, long? partyKey, string status, string reference, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperLeasingPartyStore(IDbConnectionFactory db) : ILeasingPartyStore
{
    private const string PartyColumns = """
        x.LeasingPartyKey AS [Key], x.PublicId, x.LeasingApplicationKey AS ApplicationKey, x.KindCode, x.InviteeEmail, x.StatusCode, x.ExpiresAtUtc, x.CreatedAtUtc, x.ApplicantTypeCode, x.IdentityStateCode
        """;

    public async Task<IReadOnlyList<LeasingPartyRow>> PartiesAsync(long applicationKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<LeasingPartyRow>(new CommandDefinition($"""
            SELECT {PartyColumns} FROM app.LeasingParty x
            WHERE x.LeasingApplicationKey = @applicationKey AND x.StatusCode <> N'REVOKED' ORDER BY x.CreatedAtUtc, x.LeasingPartyKey
            """, new { applicationKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> InviteAsync(long applicationKey, string kind, string email, byte[] tokenHash, Guid id, DateTime expiresUtc, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var live = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.LeasingParty WITH (UPDLOCK, HOLDLOCK)
            WHERE LeasingApplicationKey = @applicationKey AND KindCode = @kind AND (StatusCode = N'ACCEPTED' OR (StatusCode = N'PENDING' AND ExpiresAtUtc > @nowUtc))
            """, new { applicationKey, kind, nowUtc }, tx, cancellationToken: ct));
        if (live > 0) { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.LeasingParty SET StatusCode = N'REVOKED' WHERE LeasingApplicationKey = @applicationKey AND KindCode = @kind AND StatusCode = N'PENDING';
            INSERT INTO app.LeasingParty(PublicId, LeasingApplicationKey, KindCode, InviteeEmail, TokenHash, ExpiresAtUtc, CreatedAtUtc)
            VALUES (@id, @applicationKey, @kind, @email, @tokenHash, @expiresUtc, @nowUtc)
            """, new { id, applicationKey, kind, email, tokenHash, expiresUtc, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> RemoveAsync(long applicationKey, Guid partyId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var row = await c.QuerySingleOrDefaultAsync<LeasingPartyRow>(new CommandDefinition($"""
            SELECT {PartyColumns} FROM app.LeasingParty x WITH (UPDLOCK, HOLDLOCK)
            WHERE x.PublicId = @partyId AND x.LeasingApplicationKey = @applicationKey AND x.StatusCode <> N'REVOKED'
            """, new { partyId, applicationKey }, tx, cancellationToken: ct));
        if (row is null) { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE r SET StatusCode = N'REVOKED', EndUtc = CASE WHEN @nowUtc > r.StartUtc THEN @nowUtc ELSE DATEADD(MILLISECOND, 1, r.StartUtc) END
            FROM app.Relationship r JOIN app.LeasingParty x ON x.AppUserKey = r.AppUserKey
            WHERE x.LeasingPartyKey = @Key AND r.ProductCode = N'leasing' AND r.RelationshipCode = x.KindCode AND r.StatusCode = N'ACTIVE';
            UPDATE u SET SessionsValidFromUtc = @nowUtc FROM app.AppUser u JOIN app.LeasingParty x ON x.AppUserKey = u.AppUserKey WHERE x.LeasingPartyKey = @Key;
            UPDATE app.LeasingParty SET StatusCode = N'REVOKED' WHERE LeasingPartyKey = @Key;
            """, new { row.Key, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    private const string InvitationSelect = """
        SELECT x.KindCode, p.PropertyName, u.DisplayName AS ApplicantName, x.InviteeEmail, x.StatusCode, x.ExpiresAtUtc
        FROM app.LeasingParty x
        JOIN app.LeasingApplication a ON a.LeasingApplicationKey = x.LeasingApplicationKey
        JOIN app.AppUser u ON u.AppUserKey = a.AppUserKey
        JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        WHERE x.TokenHash = @tokenHash
        """;

    public async Task<PartyInvitationRow?> FindInvitationAsync(byte[] tokenHash, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<PartyInvitationRow>(new CommandDefinition(InvitationSelect, new { tokenHash }, cancellationToken: ct));
    }

    private sealed class PendingInvite
    {
        public long Key { get; set; }
        public string KindCode { get; set; } = "";
        public string InviteeEmail { get; set; } = "";
        public string StatusCode { get; set; } = "";
        public DateTime ExpiresAtUtc { get; set; }
        public long ApplicantKey { get; set; }
        public string PropertyName { get; set; } = "";
        public Guid PublicId { get; set; }
    }

    public async Task<AcceptedParty> AcceptAsync(byte[] tokenHash, string displayName, string passwordHash, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var invite = await c.QuerySingleOrDefaultAsync<PendingInvite>(new CommandDefinition("""
            SELECT x.LeasingPartyKey AS [Key], x.KindCode, x.InviteeEmail, x.StatusCode, x.ExpiresAtUtc, a.AppUserKey AS ApplicantKey, p.PropertyName, x.PublicId
            FROM app.LeasingParty x WITH (UPDLOCK, HOLDLOCK)
            JOIN app.LeasingApplication a ON a.LeasingApplicationKey = x.LeasingApplicationKey
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE x.TokenHash = @tokenHash
            """, new { tokenHash }, tx, cancellationToken: ct));
        if (invite is null) return new AcceptedParty(AcceptOutcome.NotFound);
        if (invite.StatusCode != "PENDING" || invite.ExpiresAtUtc <= nowUtc) return new AcceptedParty(AcceptOutcome.NotPending);
        var taken = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.AppUser WHERE EmailAddress = @e OR ExternalSubject = @e", new { e = invite.InviteeEmail }, tx, cancellationToken: ct));
        if (taken > 0) return new AcceptedParty(AcceptOutcome.EmailTaken);
        // The invitee's OWN account in the PROSPECT domain (the trigger on app.UserRole refuses a role of another domain).
        var userKey = await c.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO app.AppUser(ExternalSubject, DisplayName, EmailAddress, IsSynthetic, AccessDomainCode, PasswordHash)
            OUTPUT INSERTED.AppUserKey VALUES (@e, @displayName, @e, 1, N'PROSPECT', @passwordHash)
            """, new { e = invite.InviteeEmail, displayName, passwordHash }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.UserRole(AppUserKey, RoleKey, EffectiveStartUtc) SELECT @userKey, RoleKey, @nowUtc FROM app.Role WHERE RoleCode = N'PROSPECT';
            INSERT INTO app.Relationship(AppUserKey, ProductCode, RelationshipCode, StartUtc, SourceCode, GrantedByUserKey)
            VALUES (@userKey, N'leasing', @KindCode, @nowUtc, N'APPLICATION_INVITATION', @ApplicantKey);
            UPDATE app.LeasingParty SET StatusCode = N'ACCEPTED', AppUserKey = @userKey, AcceptedAtUtc = @nowUtc WHERE LeasingPartyKey = @Key;
            """, new { userKey, nowUtc, invite.KindCode, invite.ApplicantKey, invite.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return new AcceptedParty(AcceptOutcome.Accepted, invite.KindCode, invite.PropertyName, invite.InviteeEmail, invite.PublicId);
    }

    public async Task<LeasingPartyRow?> CurrentPartyAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<LeasingPartyRow>(new CommandDefinition($"""
            SELECT TOP (1) {PartyColumns} FROM app.LeasingParty x
            WHERE x.AppUserKey = @userKey AND x.StatusCode = N'ACCEPTED' ORDER BY x.AcceptedAtUtc DESC, x.LeasingPartyKey DESC
            """, new { userKey }, cancellationToken: ct));
    }

    public async Task<PartyApplicationRow?> ApplicationForPartyAsync(long applicationKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<PartyApplicationRow>(new CommandDefinition("""
            SELECT a.PropertyKey, p.PropertyName, u.DisplayName AS ApplicantName, h.StatusCode AS HandoffStatusCode, a.CreatedAtUtc AS StartedAtUtc, a.SubmittedAtUtc
            FROM app.LeasingApplication a
            JOIN app.LeasingHandoff h ON h.LeasingHandoffKey = a.LeasingHandoffKey
            JOIN app.AppUser u ON u.AppUserKey = a.AppUserKey
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE a.LeasingApplicationKey = @applicationKey
            """, new { applicationKey }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<LeasingDocumentRow>> PartyDocumentsAsync(long partyKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<LeasingDocumentRow>(new CommandDefinition("""
            SELECT PublicId, RequirementCode, VersionNumber, SampleCode, ReferenceCode, StatusCode, ReasonCode, SubmittedAtUtc, ReviewedAtUtc
            FROM app.LeasingPartyDocument WHERE LeasingPartyKey = @partyKey ORDER BY RequirementCode, VersionNumber DESC
            """, new { partyKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> SetPartyIdentityAsync(long partyKey, string from, string to, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.LeasingParty SET IdentityStateCode = @to WHERE LeasingPartyKey = @partyKey AND IdentityStateCode = @from", new { partyKey, from, to }, cancellationToken: ct)) > 0;
    }

    public async Task SetPartyTypeAsync(long partyKey, string applicantType, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingParty SET ApplicantTypeCode = @applicantType WHERE LeasingPartyKey = @partyKey", new { partyKey, applicantType }, cancellationToken: ct));
    }

    private sealed class Latest
    {
        public int VersionNumber { get; set; }
        public string StatusCode { get; set; } = "";
    }

    public async Task<bool> AddPartyDocumentAsync(long partyKey, string requirementCode, string sampleCode, Guid id, string reference, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var latest = await c.QuerySingleOrDefaultAsync<Latest>(new CommandDefinition("""
            SELECT TOP (1) VersionNumber, StatusCode FROM app.LeasingPartyDocument WITH (UPDLOCK, HOLDLOCK)
            WHERE LeasingPartyKey = @partyKey AND RequirementCode = @requirementCode ORDER BY VersionNumber DESC
            """, new { partyKey, requirementCode }, tx, cancellationToken: ct));
        if (latest is not null && latest.StatusCode != "REPLACE_REQUESTED") { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingPartyDocument(PublicId, LeasingPartyKey, RequirementCode, VersionNumber, SampleCode, ReferenceCode, StatusCode, SubmittedAtUtc)
            VALUES (@id, @partyKey, @requirementCode, @version, @sampleCode, @reference, N'SUBMITTED', @nowUtc)
            """, new { id, partyKey, requirementCode, version = (latest?.VersionNumber ?? 0) + 1, sampleCode, reference, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> ReviewPartyDocumentAsync(long partyKey, Guid documentId, string status, string? reasonCode, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.LeasingPartyDocument SET StatusCode = @status, ReasonCode = @reasonCode, ReviewedAtUtc = @nowUtc
            WHERE PublicId = @documentId AND LeasingPartyKey = @partyKey AND StatusCode = N'SUBMITTED'
            """, new { documentId, partyKey, status, reasonCode, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<FeeRow>> FeesAsync(long propertyKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<FeeRow>(new CommandDefinition("""
            SELECT FactCode AS FeeCode, LabelText, DetailText, Amount FROM app.LeasingPropertyFact
            WHERE PropertyKey = @propertyKey AND FactCode IN (N'APPLICATION_FEE', N'SECURITY_DEPOSIT') AND Amount IS NOT NULL ORDER BY FactCode
            """, new { propertyKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<PaymentRow>> PaymentsAsync(long applicationKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PaymentRow>(new CommandDefinition(
            "SELECT FeeCode, Amount, ReferenceCode, PaidAtUtc FROM app.LeasingPayment WHERE LeasingApplicationKey = @applicationKey", new { applicationKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> PayAsync(long applicationKey, string feeCode, decimal amount, string reference, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingPayment(LeasingApplicationKey, FeeCode, Amount, ReferenceCode, PaidAtUtc)
            SELECT @applicationKey, @feeCode, @amount, @reference, @nowUtc
            WHERE NOT EXISTS (SELECT 1 FROM app.LeasingPayment WITH (UPDLOCK, HOLDLOCK) WHERE LeasingApplicationKey = @applicationKey AND FeeCode = @feeCode)
            """, new { applicationKey, feeCode, amount, reference, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<SignatureRow>> SignaturesAsync(long applicationKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SignatureRow>(new CommandDefinition(
            "SELECT LeasingPartyKey AS PartyKey, StatusCode, ReferenceCode, ObservedAtUtc FROM app.LeasingSignature WHERE LeasingApplicationKey = @applicationKey",
            new { applicationKey }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> SignAsync(long applicationKey, long? partyKey, string status, string reference, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var current = await c.QuerySingleOrDefaultAsync<string>(new CommandDefinition("""
            SELECT StatusCode FROM app.LeasingSignature WITH (UPDLOCK, HOLDLOCK)
            WHERE LeasingApplicationKey = @applicationKey AND (LeasingPartyKey = @partyKey OR (LeasingPartyKey IS NULL AND @partyKey IS NULL))
            """, new { applicationKey, partyKey }, tx, cancellationToken: ct));
        if (current == "SIGNED") { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition(current is null
            ? "INSERT INTO app.LeasingSignature(LeasingApplicationKey, LeasingPartyKey, StatusCode, ReferenceCode, ObservedAtUtc) VALUES (@applicationKey, @partyKey, @status, @reference, @nowUtc)"
            : """
              UPDATE app.LeasingSignature SET StatusCode = @status, ReferenceCode = @reference, ObservedAtUtc = @nowUtc
              WHERE LeasingApplicationKey = @applicationKey AND (LeasingPartyKey = @partyKey OR (LeasingPartyKey IS NULL AND @partyKey IS NULL))
              """, new { applicationKey, partyKey, status, reference, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }
}
