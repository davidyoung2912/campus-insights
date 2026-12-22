using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ProspectProfileRow
{
    public DateTime? EmailVerifiedAtUtc { get; set; }
    public string? PhoneText { get; set; }
    public DateTime? PhoneVerifiedAtUtc { get; set; }
    public string? FollowUpCode { get; set; }
    public string? ConsentVersion { get; set; }
    public DateTime? ConsentAtUtc { get; set; }
    public bool MarketingOptIn { get; set; }
    public DateTime? MarketingAtUtc { get; set; }
    public string? PreferredTermCode { get; set; }
}

public sealed record ProspectLeadRow(string PropertyName, DateTime CreatedAtUtc, string FollowUpCode, string ConsentVersion, string SourceCode);
public sealed record ProspectSavedRow(Guid PropertyId, string PropertyName, DateTime SavedAtUtc, string? LabelText, string? NoteText);
public sealed record ProspectHandoffRow(Guid PublicId, Guid PropertyId, string PropertyName, string ReferenceCode, string SourceCode, string StatusCode, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);
public sealed record ProspectInvitationRow(string CodeText, string PropertyName, DateTime IssuedAtUtc);
public enum ConfirmOutcome { Ok, NoCode, TooMany, Wrong }
public enum SaveOutcome { Done, Full }
public enum ReportOutcome { Done, NotFound, NotAllowed }

/// <summary>Campus Leasing prospect data (LSG5). Every call is about the signed-in person's own rows: the person is the key, never a request value.</summary>
public interface ILeasingProspectStore
{
    Task<ProspectProfileRow?> ProfileAsync(long userKey, CancellationToken ct);
    /// <summary>Leads made with this email, newest first.</summary>
    Task<IReadOnlyList<ProspectLeadRow>> LeadsAsync(string email, CancellationToken ct);
    Task<IReadOnlyList<ProspectSavedRow>> SavedAsync(long userKey, CancellationToken ct);
    Task<ProspectHandoffRow?> LatestHandoffAsync(long userKey, CancellationToken ct);
    Task<ProspectInvitationRow?> InvitationAsync(long userKey, Guid handoffId, CancellationToken ct);
    /// <summary>Retires earlier unused codes for the channel and stores the new hash. False when the day's limit is reached.</summary>
    Task<bool> StartVerificationAsync(long userKey, string channel, string target, byte[] codeHash, DateTime nowUtc, DateTime expiresUtc, int dailyCap, CancellationToken ct);
    /// <summary>Checks the newest unused, unexpired code for the channel in one transaction, counting the try. A match marks the channel verified (a phone also keeps its number).</summary>
    Task<ConfirmOutcome> ConfirmAsync(long userKey, string channel, byte[] codeHash, DateTime nowUtc, int maxAttempts, CancellationToken ct);
    Task SaveContactAsync(long userKey, string followUp, string? phone, string consentVersion, DateTime nowUtc, CancellationToken ct);
    Task<SaveOutcome> SavePlaceAsync(long userKey, long propertyKey, DateTime nowUtc, int max, CancellationToken ct);
    Task RemovePlaceAsync(long userKey, Guid propertyId, CancellationToken ct);
    /// <summary>LSG9. The person's own label and note on a place they saved. False when they have not saved it.</summary>
    Task<bool> NotePlaceAsync(long userKey, Guid propertyId, string? label, string? note, CancellationToken ct);
    /// <summary>LSG9. The marketing choice (dated when it changes) and preferred term.</summary>
    Task SavePreferencesAsync(long userKey, bool marketingOptIn, string? preferredTerm, DateTime nowUtc, CancellationToken ct);
    /// <summary>LSG9. Deletes the saved places and clears the contact, marketing and term choices. Verification and records of requests stay.</summary>
    Task ForgetSavedDetailsAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>Adds an open hand-off unless one is already open. False when one is.</summary>
    Task<bool> CreateHandoffAsync(long userKey, long propertyKey, string source, Guid id, string reference, string consentVersion, DateTime nowUtc, CancellationToken ct);
    /// <summary>The application system's report on the person's own open hand-off. A lease report issues the invitation in the same transaction.</summary>
    Task<ReportOutcome> ReportAsync(long userKey, Guid handoffId, string status, string? invitationCode, DateTime nowUtc, Func<string, string, bool> canReport, CancellationToken ct);
}

public sealed class DapperLeasingProspectStore(IDbConnectionFactory db) : ILeasingProspectStore
{
    public async Task<ProspectProfileRow?> ProfileAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ProspectProfileRow>(new CommandDefinition(
            "SELECT EmailVerifiedAtUtc, PhoneText, PhoneVerifiedAtUtc, FollowUpCode, ConsentVersion, ConsentAtUtc, MarketingOptIn, MarketingAtUtc, PreferredTermCode FROM app.LeasingProspectProfile WHERE AppUserKey = @userKey", new { userKey }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<ProspectLeadRow>> LeadsAsync(string email, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ProspectLeadRow>(new CommandDefinition("""
            SELECT p.PropertyName, l.CreatedAtUtc, l.FollowUpCode, l.ConsentVersion, l.SourceCode
            FROM app.LeasingLead l JOIN dw.DimProperty p ON p.PropertyKey = l.PropertyKey
            WHERE l.Email = @email ORDER BY l.CreatedAtUtc DESC, l.LeasingLeadKey DESC
            """, new { email }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<ProspectSavedRow>> SavedAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ProspectSavedRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyName, s.SavedAtUtc, s.LabelText, s.NoteText
            FROM app.LeasingSavedPlace s JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey
            WHERE s.AppUserKey = @userKey ORDER BY s.SavedAtUtc, s.LeasingSavedPlaceKey
            """, new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<ProspectHandoffRow?> LatestHandoffAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ProspectHandoffRow>(new CommandDefinition("""
            SELECT TOP (1) h.PublicId, p.PublicId AS PropertyId, p.PropertyName, h.ReferenceCode, h.SourceCode, h.StatusCode, h.CreatedAtUtc, h.UpdatedAtUtc
            FROM app.LeasingHandoff h JOIN dw.DimProperty p ON p.PropertyKey = h.PropertyKey
            WHERE h.AppUserKey = @userKey ORDER BY h.CreatedAtUtc DESC, h.LeasingHandoffKey DESC
            """, new { userKey }, cancellationToken: ct));
    }

    public async Task<ProspectInvitationRow?> InvitationAsync(long userKey, Guid handoffId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ProspectInvitationRow>(new CommandDefinition("""
            SELECT i.CodeText, p.PropertyName, i.IssuedAtUtc
            FROM app.LeasingLivingInvitation i
            JOIN app.LeasingHandoff h ON h.LeasingHandoffKey = i.LeasingHandoffKey
            JOIN dw.DimProperty p ON p.PropertyKey = i.PropertyKey
            WHERE i.AppUserKey = @userKey AND h.PublicId = @handoffId
            """, new { userKey, handoffId }, cancellationToken: ct));
    }

    private static Task EnsureProfileAsync(System.Data.IDbConnection c, System.Data.IDbTransaction tx, long userKey, DateTime nowUtc, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition("""
            IF NOT EXISTS (SELECT 1 FROM app.LeasingProspectProfile WITH (UPDLOCK, HOLDLOCK) WHERE AppUserKey = @userKey)
                INSERT INTO app.LeasingProspectProfile(AppUserKey, UpdatedAtUtc) VALUES (@userKey, @nowUtc)
            """, new { userKey, nowUtc }, tx, cancellationToken: ct));

    public async Task<bool> StartVerificationAsync(long userKey, string channel, string target, byte[] codeHash, DateTime nowUtc, DateTime expiresUtc, int dailyCap, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var count = await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.LeasingVerification WITH (UPDLOCK, HOLDLOCK) WHERE AppUserKey = @userKey AND ChannelCode = @channel AND CreatedAtUtc >= @since",
            new { userKey, channel, since = nowUtc.AddHours(-24) }, tx, cancellationToken: ct));
        if (count >= dailyCap) { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.LeasingVerification SET UsedAtUtc = @nowUtc WHERE AppUserKey = @userKey AND ChannelCode = @channel AND UsedAtUtc IS NULL", new { userKey, channel, nowUtc }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingVerification(AppUserKey, ChannelCode, TargetText, CodeHash, ExpiresAtUtc, CreatedAtUtc)
            VALUES (@userKey, @channel, @target, @codeHash, @expiresUtc, @nowUtc)
            """, new { userKey, channel, target, codeHash, expiresUtc, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    private sealed class PendingCode
    {
        public long Key { get; set; }
        public string TargetText { get; set; } = "";
        public byte[] CodeHash { get; set; } = [];
        public int Attempts { get; set; }
    }

    public async Task<ConfirmOutcome> ConfirmAsync(long userKey, string channel, byte[] codeHash, DateTime nowUtc, int maxAttempts, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var row = await c.QuerySingleOrDefaultAsync<PendingCode>(new CommandDefinition("""
            SELECT TOP (1) LeasingVerificationKey AS [Key], TargetText, CodeHash, Attempts
            FROM app.LeasingVerification WITH (UPDLOCK, HOLDLOCK)
            WHERE AppUserKey = @userKey AND ChannelCode = @channel AND UsedAtUtc IS NULL AND ExpiresAtUtc > @nowUtc
            ORDER BY CreatedAtUtc DESC, LeasingVerificationKey DESC
            """, new { userKey, channel, nowUtc }, tx, cancellationToken: ct));
        if (row is null) { await tx.RollbackAsync(ct); return ConfirmOutcome.NoCode; }
        if (row.Attempts >= maxAttempts) { await tx.RollbackAsync(ct); return ConfirmOutcome.TooMany; }
        if (!row.CodeHash.AsSpan().SequenceEqual(codeHash))
        {
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingVerification SET Attempts = Attempts + 1 WHERE LeasingVerificationKey = @Key", new { row.Key }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return ConfirmOutcome.Wrong;
        }
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingVerification SET UsedAtUtc = @nowUtc WHERE LeasingVerificationKey = @Key", new { nowUtc, row.Key }, tx, cancellationToken: ct));
        await EnsureProfileAsync(c, tx, userKey, nowUtc, ct);
        if (channel == "EMAIL")
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingProspectProfile SET EmailVerifiedAtUtc = @nowUtc, UpdatedAtUtc = @nowUtc WHERE AppUserKey = @userKey", new { nowUtc, userKey }, tx, cancellationToken: ct));
        else
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingProspectProfile SET PhoneText = @phone, PhoneVerifiedAtUtc = @nowUtc, UpdatedAtUtc = @nowUtc WHERE AppUserKey = @userKey", new { phone = row.TargetText, nowUtc, userKey }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return ConfirmOutcome.Ok;
    }

    public async Task SaveContactAsync(long userKey, string followUp, string? phone, string consentVersion, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        await EnsureProfileAsync(c, tx, userKey, nowUtc, ct);
        // A changed number is no longer a verified one.
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.LeasingProspectProfile
            SET PhoneVerifiedAtUtc = CASE WHEN @phone IS NOT NULL AND (PhoneText IS NULL OR PhoneText <> @phone) THEN NULL ELSE PhoneVerifiedAtUtc END,
                PhoneText = CASE WHEN @phone IS NOT NULL THEN @phone ELSE PhoneText END,
                FollowUpCode = @followUp, ConsentVersion = @consentVersion, ConsentAtUtc = @nowUtc, UpdatedAtUtc = @nowUtc
            WHERE AppUserKey = @userKey
            """, new { userKey, followUp, phone, consentVersion, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }

    public async Task<SaveOutcome> SavePlaceAsync(long userKey, long propertyKey, DateTime nowUtc, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var have = await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.LeasingSavedPlace WITH (UPDLOCK, HOLDLOCK) WHERE AppUserKey = @userKey", new { userKey }, tx, cancellationToken: ct));
        var already = await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.LeasingSavedPlace WHERE AppUserKey = @userKey AND PropertyKey = @propertyKey", new { userKey, propertyKey }, tx, cancellationToken: ct));
        if (already > 0) { await tx.CommitAsync(ct); return SaveOutcome.Done; }
        if (have >= max) { await tx.RollbackAsync(ct); return SaveOutcome.Full; }
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.LeasingSavedPlace(AppUserKey, PropertyKey, SavedAtUtc) VALUES (@userKey, @propertyKey, @nowUtc)", new { userKey, propertyKey, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return SaveOutcome.Done;
    }

    public async Task RemovePlaceAsync(long userKey, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            DELETE s FROM app.LeasingSavedPlace s JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey
            WHERE s.AppUserKey = @userKey AND p.PublicId = @propertyId
            """, new { userKey, propertyId }, cancellationToken: ct));
    }

    public async Task<bool> NotePlaceAsync(long userKey, Guid propertyId, string? label, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE s SET LabelText = @label, NoteText = @note FROM app.LeasingSavedPlace s JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey
            WHERE s.AppUserKey = @userKey AND p.PublicId = @propertyId
            """, new { userKey, propertyId, label, note }, cancellationToken: ct)) > 0;
    }

    public async Task SavePreferencesAsync(long userKey, bool marketingOptIn, string? preferredTerm, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        await EnsureProfileAsync(c, tx, userKey, nowUtc, ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.LeasingProspectProfile
            SET MarketingAtUtc = CASE WHEN MarketingOptIn <> @marketingOptIn THEN @nowUtc ELSE MarketingAtUtc END,
                MarketingOptIn = @marketingOptIn, PreferredTermCode = @preferredTerm, UpdatedAtUtc = @nowUtc
            WHERE AppUserKey = @userKey
            """, new { userKey, marketingOptIn, preferredTerm, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }

    public async Task ForgetSavedDetailsAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.LeasingSavedPlace WHERE AppUserKey = @userKey", new { userKey }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.LeasingProspectProfile
            SET FollowUpCode = NULL, ConsentVersion = NULL, ConsentAtUtc = NULL, PhoneText = NULL, PhoneVerifiedAtUtc = NULL, MarketingOptIn = 0, MarketingAtUtc = NULL, PreferredTermCode = NULL, UpdatedAtUtc = @nowUtc
            WHERE AppUserKey = @userKey
            """, new { userKey, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }

    public async Task<bool> CreateHandoffAsync(long userKey, long propertyKey, string source, Guid id, string reference, string consentVersion, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var open = await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.LeasingHandoff WITH (UPDLOCK, HOLDLOCK) WHERE AppUserKey = @userKey AND StatusCode IN (N'HANDED_OFF', N'IN_REVIEW')", new { userKey }, tx, cancellationToken: ct));
        if (open > 0) { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingHandoff(PublicId, AppUserKey, PropertyKey, SourceCode, ReferenceCode, ConsentVersion, StatusCode, CreatedAtUtc, UpdatedAtUtc)
            VALUES (@id, @userKey, @propertyKey, @source, @reference, @consentVersion, N'HANDED_OFF', @nowUtc, @nowUtc)
            """, new { id, userKey, propertyKey, source, reference, consentVersion, nowUtc }, tx, cancellationToken: ct));
        // LSG10: the hand-off and its application are one record chain; the preferred term is carried over so it is not asked twice.
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingApplication(LeasingHandoffKey, AppUserKey, PropertyKey, TermCode, CreatedAtUtc, UpdatedAtUtc)
            SELECT h.LeasingHandoffKey, @userKey, @propertyKey,
                   (SELECT CASE p.PreferredTermCode WHEN N'FALL' THEN N'FALL_2027' WHEN N'SPRING' THEN N'SPRING_2028' END FROM app.LeasingProspectProfile p WHERE p.AppUserKey = @userKey), @nowUtc, @nowUtc
            FROM app.LeasingHandoff h WHERE h.PublicId = @id;
            INSERT INTO app.LeasingApplicationEvent(LeasingApplicationKey, StatusCode, SourceStatusText, SourceText, ObservedAtUtc)
            SELECT a.LeasingApplicationKey, N'STARTED', N'Application started', N'Campus Leasing', @nowUtc
            FROM app.LeasingApplication a JOIN app.LeasingHandoff h ON h.LeasingHandoffKey = a.LeasingHandoffKey WHERE h.PublicId = @id
            """, new { id, userKey, propertyKey, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    private sealed class HandoffRef
    {
        public long Key { get; set; }
        public long PropertyKey { get; set; }
        public string StatusCode { get; set; } = "";
    }

    public async Task<ReportOutcome> ReportAsync(long userKey, Guid handoffId, string status, string? invitationCode, DateTime nowUtc, Func<string, string, bool> canReport, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var row = await c.QuerySingleOrDefaultAsync<HandoffRef>(new CommandDefinition(
            "SELECT LeasingHandoffKey AS [Key], PropertyKey, StatusCode FROM app.LeasingHandoff WITH (UPDLOCK, HOLDLOCK) WHERE PublicId = @handoffId AND AppUserKey = @userKey", new { handoffId, userKey }, tx, cancellationToken: ct));
        if (row is null) { await tx.RollbackAsync(ct); return ReportOutcome.NotFound; }
        if (!canReport(row.StatusCode, status)) { await tx.RollbackAsync(ct); return ReportOutcome.NotAllowed; }
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingHandoff SET StatusCode = @status, UpdatedAtUtc = @nowUtc WHERE LeasingHandoffKey = @Key", new { status, nowUtc, row.Key }, tx, cancellationToken: ct));
        // LSG10: the applicant's timeline records what the application system said.
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingApplicationEvent(LeasingApplicationKey, StatusCode, SourceStatusText, SourceText, ObservedAtUtc)
            SELECT LeasingApplicationKey,
                   CASE @status WHEN N'IN_REVIEW' THEN N'AWAITING_THIRD_PARTY' WHEN N'LEASE_SIGNED' THEN N'LEASE_EXECUTED' ELSE N'WITHDRAWN' END,
                   CASE @status WHEN N'IN_REVIEW' THEN N'In review' WHEN N'LEASE_SIGNED' THEN N'Lease signed' ELSE N'Withdrawn' END, N'Application system (simulated)', @nowUtc
            FROM app.LeasingApplication WHERE LeasingHandoffKey = @Key
            """, new { status, nowUtc, row.Key }, tx, cancellationToken: ct));
        if (invitationCode is not null)
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT INTO app.LeasingLivingInvitation(AppUserKey, LeasingHandoffKey, PropertyKey, CodeText, IssuedAtUtc)
                VALUES (@userKey, @Key, @PropertyKey, @invitationCode, @nowUtc)
                """, new { userKey, row.Key, row.PropertyKey, invitationCode, nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return ReportOutcome.Done;
    }
}
