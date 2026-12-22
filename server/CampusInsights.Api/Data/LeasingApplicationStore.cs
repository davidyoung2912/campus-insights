using System.Data;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ApplicationRow
{
    public long Key { get; set; }
    public long PropertyKey { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string ReferenceCode { get; set; } = "";
    public string HandoffStatusCode { get; set; } = "";
    public string? ApplicantTypeCode { get; set; }
    public string? TermCode { get; set; }
    public string? RoomPreferenceCode { get; set; }
    public byte? LeaseMonths { get; set; }
    public bool FirstTimeRenter { get; set; }
    public string IdentityStateCode { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
}

public sealed record RequirementRow(string RequirementCode, string KindCode, string TitleText, string ExplainText, string SourceText, string OwnerCode, int? DueDays);
public sealed record LeasingDocumentRow(Guid PublicId, string RequirementCode, int VersionNumber, string SampleCode, string ReferenceCode, string StatusCode, string? ReasonCode, DateTime SubmittedAtUtc, DateTime? ReviewedAtUtc);
public sealed record LeasingEventRow(string StatusCode, string SourceStatusText, string SourceText, DateTime ObservedAtUtc);
public sealed record MessageRow(string KindCode, string FromText, string TitleText, string BodyText, DateTime CreatedAtUtc);

public sealed record NewEvent(string Status, string SourceStatus, string Source);
public sealed record NewMessage(string Kind, string From, string Title, string Body);

/// <summary>
/// The applicant workspace's data (LSG10). The application is found from the signed-in person, never from a request value; every write is one transaction that re-checks the state it changes,
/// and answers false when the state has moved on.
/// </summary>
public interface ILeasingApplicationStore
{
    /// <summary>The person's newest application, or null.</summary>
    Task<ApplicationRow?> CurrentAsync(long userKey, CancellationToken ct);
    /// <summary>The requirements for the property and applicant type, those for everyone included, in order.</summary>
    Task<IReadOnlyList<RequirementRow>> RequirementsAsync(long propertyKey, string? applicantType, CancellationToken ct);
    Task<IReadOnlyList<LeasingDocumentRow>> DocumentsAsync(long applicationKey, CancellationToken ct);
    Task<IReadOnlyList<LeasingEventRow>> EventsAsync(long applicationKey, CancellationToken ct);
    Task<IReadOnlyList<MessageRow>> MessagesAsync(long applicationKey, CancellationToken ct);
    /// <summary>Saves the details of an application that has not been sent.</summary>
    Task<bool> SaveDetailsAsync(long applicationKey, string applicantType, string term, string roomPreference, int leaseMonths, bool firstTimeRenter, DateTime nowUtc, CancellationToken ct);
    Task<bool> SetIdentityAsync(long applicationKey, string from, string to, DateTime nowUtc, CancellationToken ct);
    /// <summary>Adds the next version when there is none or the latest was asked for again; the event (a correction received) is written with it.</summary>
    Task<bool> AddDocumentAsync(long applicationKey, string requirementCode, string sampleCode, Guid id, string reference, NewEvent? then, DateTime nowUtc, CancellationToken ct);
    /// <summary>The property's report on a document that is waiting for review, with the event and message that go with it.</summary>
    Task<bool> ReviewDocumentAsync(long applicationKey, Guid documentId, string status, string? reasonCode, NewEvent? then, NewMessage? message, DateTime nowUtc, CancellationToken ct);
    Task<bool> SubmitAsync(long applicationKey, NewEvent then, DateTime nowUtc, CancellationToken ct);
    /// <summary>Adds a status the application system reports, only if the latest status is still <paramref name="expected"/>. A wait for an outside check also moves the hand-off to in review.</summary>
    Task<bool> ReportStatusAsync(long applicationKey, string expected, NewEvent then, NewMessage? message, DateTime nowUtc, CancellationToken ct);
    /// <summary>False when the person has asked as many questions as allowed since <paramref name="sinceUtc"/>.</summary>
    Task<bool> AddQuestionAsync(long applicationKey, NewMessage question, int cap, DateTime sinceUtc, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperLeasingApplicationStore(IDbConnectionFactory db) : ILeasingApplicationStore
{
    public async Task<ApplicationRow?> CurrentAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ApplicationRow>(new CommandDefinition("""
            SELECT TOP (1) a.LeasingApplicationKey AS [Key], a.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, h.ReferenceCode, h.StatusCode AS HandoffStatusCode,
                   a.ApplicantTypeCode, a.TermCode, a.RoomPreferenceCode, a.LeaseMonths, a.FirstTimeRenter, a.IdentityStateCode, a.CreatedAtUtc, a.SubmittedAtUtc
            FROM app.LeasingApplication a
            JOIN app.LeasingHandoff h ON h.LeasingHandoffKey = a.LeasingHandoffKey
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE a.AppUserKey = @userKey ORDER BY a.CreatedAtUtc DESC, a.LeasingApplicationKey DESC
            """, new { userKey }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<RequirementRow>> RequirementsAsync(long propertyKey, string? applicantType, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<RequirementRow>(new CommandDefinition("""
            SELECT RequirementCode, KindCode, TitleText, ExplainText, SourceText, OwnerCode, DueDays
            FROM app.LeasingRequirement
            WHERE (PropertyKey IS NULL OR PropertyKey = @propertyKey) AND (ApplicantTypeCode IS NULL OR ApplicantTypeCode = @applicantType)
            ORDER BY SortOrder, LeasingRequirementKey
            """, new { propertyKey, applicantType }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<LeasingDocumentRow>> DocumentsAsync(long applicationKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<LeasingDocumentRow>(new CommandDefinition("""
            SELECT PublicId, RequirementCode, VersionNumber, SampleCode, ReferenceCode, StatusCode, ReasonCode, SubmittedAtUtc, ReviewedAtUtc
            FROM app.LeasingDocument WHERE LeasingApplicationKey = @applicationKey ORDER BY RequirementCode, VersionNumber DESC
            """, new { applicationKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<LeasingEventRow>> EventsAsync(long applicationKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<LeasingEventRow>(new CommandDefinition("""
            SELECT StatusCode, SourceStatusText, SourceText, ObservedAtUtc
            FROM app.LeasingApplicationEvent WHERE LeasingApplicationKey = @applicationKey ORDER BY ObservedAtUtc DESC, LeasingApplicationEventKey DESC
            """, new { applicationKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MessageRow>> MessagesAsync(long applicationKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MessageRow>(new CommandDefinition("""
            SELECT KindCode, FromText, TitleText, BodyText, CreatedAtUtc
            FROM app.LeasingApplicationMessage WHERE LeasingApplicationKey = @applicationKey ORDER BY CreatedAtUtc DESC, LeasingApplicationMessageKey DESC
            """, new { applicationKey }, cancellationToken: ct))).ToList();
    }

    private static Task AddEventAsync(IDbConnection c, IDbTransaction tx, long applicationKey, NewEvent e, DateTime nowUtc, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingApplicationEvent(LeasingApplicationKey, StatusCode, SourceStatusText, SourceText, ObservedAtUtc)
            VALUES (@applicationKey, @Status, @SourceStatus, @Source, @nowUtc)
            """, new { applicationKey, e.Status, e.SourceStatus, e.Source, nowUtc }, tx, cancellationToken: ct));

    private static Task AddMessageAsync(IDbConnection c, IDbTransaction tx, long applicationKey, NewMessage m, DateTime nowUtc, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingApplicationMessage(LeasingApplicationKey, KindCode, FromText, TitleText, BodyText, CreatedAtUtc)
            VALUES (@applicationKey, @Kind, @From, @Title, @Body, @nowUtc)
            """, new { applicationKey, m.Kind, m.From, m.Title, m.Body, nowUtc }, tx, cancellationToken: ct));

    public async Task<bool> SaveDetailsAsync(long applicationKey, string applicantType, string term, string roomPreference, int leaseMonths, bool firstTimeRenter, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.LeasingApplication
            SET ApplicantTypeCode = @applicantType, TermCode = @term, RoomPreferenceCode = @roomPreference, LeaseMonths = @leaseMonths, FirstTimeRenter = @firstTimeRenter, UpdatedAtUtc = @nowUtc
            WHERE LeasingApplicationKey = @applicationKey AND SubmittedAtUtc IS NULL
            """, new { applicationKey, applicantType, term, roomPreference, leaseMonths, firstTimeRenter, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> SetIdentityAsync(long applicationKey, string from, string to, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.LeasingApplication SET IdentityStateCode = @to, IdentityAtUtc = @nowUtc, UpdatedAtUtc = @nowUtc
            WHERE LeasingApplicationKey = @applicationKey AND IdentityStateCode = @from
            """, new { applicationKey, from, to, nowUtc }, cancellationToken: ct)) > 0;
    }

    private sealed class LatestVersion
    {
        public int VersionNumber { get; set; }
        public string StatusCode { get; set; } = "";
    }

    public async Task<bool> AddDocumentAsync(long applicationKey, string requirementCode, string sampleCode, Guid id, string reference, NewEvent? then, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var latest = await c.QuerySingleOrDefaultAsync<LatestVersion>(new CommandDefinition("""
            SELECT TOP (1) VersionNumber, StatusCode FROM app.LeasingDocument WITH (UPDLOCK, HOLDLOCK)
            WHERE LeasingApplicationKey = @applicationKey AND RequirementCode = @requirementCode ORDER BY VersionNumber DESC
            """, new { applicationKey, requirementCode }, tx, cancellationToken: ct));
        if (latest is not null && latest.StatusCode != "REPLACE_REQUESTED") { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingDocument(PublicId, LeasingApplicationKey, RequirementCode, VersionNumber, SampleCode, ReferenceCode, StatusCode, SubmittedAtUtc)
            VALUES (@id, @applicationKey, @requirementCode, @version, @sampleCode, @reference, N'SUBMITTED', @nowUtc)
            """, new { id, applicationKey, requirementCode, version = (latest?.VersionNumber ?? 0) + 1, sampleCode, reference, nowUtc }, tx, cancellationToken: ct));
        if (then is not null) await AddEventAsync(c, tx, applicationKey, then, nowUtc, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> ReviewDocumentAsync(long applicationKey, Guid documentId, string status, string? reasonCode, NewEvent? then, NewMessage? message, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var changed = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.LeasingDocument SET StatusCode = @status, ReasonCode = @reasonCode, ReviewedAtUtc = @nowUtc
            WHERE PublicId = @documentId AND LeasingApplicationKey = @applicationKey AND StatusCode = N'SUBMITTED'
            """, new { documentId, applicationKey, status, reasonCode, nowUtc }, tx, cancellationToken: ct));
        if (changed == 0) { await tx.RollbackAsync(ct); return false; }
        if (then is not null) await AddEventAsync(c, tx, applicationKey, then, nowUtc, ct);
        if (message is not null) await AddMessageAsync(c, tx, applicationKey, message, nowUtc, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> SubmitAsync(long applicationKey, NewEvent then, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var changed = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.LeasingApplication SET SubmittedAtUtc = @nowUtc, UpdatedAtUtc = @nowUtc WHERE LeasingApplicationKey = @applicationKey AND SubmittedAtUtc IS NULL
            """, new { applicationKey, nowUtc }, tx, cancellationToken: ct));
        if (changed == 0) { await tx.RollbackAsync(ct); return false; }
        await AddEventAsync(c, tx, applicationKey, then, nowUtc, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> ReportStatusAsync(long applicationKey, string expected, NewEvent then, NewMessage? message, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var latest = await c.QuerySingleOrDefaultAsync<string>(new CommandDefinition("""
            SELECT TOP (1) StatusCode FROM app.LeasingApplicationEvent WITH (UPDLOCK, HOLDLOCK)
            WHERE LeasingApplicationKey = @applicationKey ORDER BY ObservedAtUtc DESC, LeasingApplicationEventKey DESC
            """, new { applicationKey }, tx, cancellationToken: ct));
        if (latest != expected) { await tx.RollbackAsync(ct); return false; }
        await AddEventAsync(c, tx, applicationKey, then, nowUtc, ct);
        if (message is not null) await AddMessageAsync(c, tx, applicationKey, message, nowUtc, ct);
        if (then.Status == "AWAITING_THIRD_PARTY")
            await c.ExecuteAsync(new CommandDefinition("""
                UPDATE h SET StatusCode = N'IN_REVIEW', UpdatedAtUtc = @nowUtc
                FROM app.LeasingHandoff h JOIN app.LeasingApplication a ON a.LeasingHandoffKey = h.LeasingHandoffKey
                WHERE a.LeasingApplicationKey = @applicationKey AND h.StatusCode = N'HANDED_OFF'
                """, new { applicationKey, nowUtc }, tx, cancellationToken: ct));
        // LSG11: a signed lease closes the hand-off and issues the Campus Living invitation in the same transaction (the LSG5 rule).
        if (then.Status == "LEASE_EXECUTED")
            await c.ExecuteAsync(new CommandDefinition("""
                UPDATE h SET StatusCode = N'LEASE_SIGNED', UpdatedAtUtc = @nowUtc
                FROM app.LeasingHandoff h JOIN app.LeasingApplication a ON a.LeasingHandoffKey = h.LeasingHandoffKey
                WHERE a.LeasingApplicationKey = @applicationKey AND h.StatusCode IN (N'HANDED_OFF', N'IN_REVIEW');
                INSERT INTO app.LeasingLivingInvitation(AppUserKey, LeasingHandoffKey, PropertyKey, CodeText, IssuedAtUtc)
                SELECT a.AppUserKey, a.LeasingHandoffKey, a.PropertyKey, @invitationCode, @nowUtc FROM app.LeasingApplication a
                WHERE a.LeasingApplicationKey = @applicationKey AND NOT EXISTS (SELECT 1 FROM app.LeasingLivingInvitation i WHERE i.LeasingHandoffKey = a.LeasingHandoffKey)
                """, new { applicationKey, invitationCode = LeasingProspectRules.InvitationCode(Guid.NewGuid()), nowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> AddQuestionAsync(long applicationKey, NewMessage question, int cap, DateTime sinceUtc, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var count = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.LeasingApplicationMessage WITH (UPDLOCK, HOLDLOCK)
            WHERE LeasingApplicationKey = @applicationKey AND KindCode = N'QUESTION' AND CreatedAtUtc >= @sinceUtc
            """, new { applicationKey, sinceUtc }, tx, cancellationToken: ct));
        if (count >= cap) { await tx.RollbackAsync(ct); return false; }
        await AddMessageAsync(c, tx, applicationKey, question, nowUtc, ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
