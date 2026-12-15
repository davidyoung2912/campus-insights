using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ConnectObligationRow
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = "";
    public string EvidenceStatus { get; set; } = "";
}

public sealed class ConnectEvidenceRow
{
    public Guid Id { get; set; }
    public string ObligationCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string ReferenceCode { get; set; } = "";
    public string Status { get; set; } = "";
    public string? ReturnReason { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
}

public sealed class ConnectRecordRow
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "";
    public string? ObligationCode { get; set; }
    public string Title { get; set; } = "";
    public string OwnerSide { get; set; } = "";
    public DateTime? DueDate { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? DoneAtUtc { get; set; }
}

/// <summary>Everything under one agreement. Keys stay in this layer; the service maps to public ids and business codes.</summary>
public sealed class ConnectObligationBundle
{
    public List<ConnectObligationRow> Obligations { get; } = [];
    public List<ConnectEvidenceRow> Evidence { get; } = [];
    public List<ConnectRecordRow> Records { get; } = [];
}

public interface IConnectObligationStore
{
    /// <summary>The register of each named agreement. The caller has already checked the agreements are the person's own (partner) or in the staff user's scope.</summary>
    Task<IReadOnlyDictionary<Guid, ConnectObligationBundle>> LoadAsync(IReadOnlyCollection<Guid> agreementIds, CancellationToken ct);
    /// <summary>Adds a submission. NotFound when the agreement has no such obligation; Conflict when it is complete or one is already waiting.</summary>
    Task<PartnerResult> AddEvidenceAsync(long userKey, DateTime now, Guid agreementId, string obligationCode, string title, string referenceCode, CancellationToken ct);
    /// <summary>Accepts or returns a waiting submission in the staff user's scope. Conflict when it is no longer waiting.</summary>
    Task<PartnerResult> ReviewEvidenceAsync(long userKey, DateTime now, Guid evidenceId, string? returnReason, CancellationToken ct);
    /// <summary>Adds a record in the staff user's scope. NotFound outside scope or for an obligation code the agreement does not have.</summary>
    Task<PartnerResult> AddRecordAsync(long userKey, DateTime now, Guid agreementId, ConnectRecordRow record, CancellationToken ct);
    Task<PartnerResult> CompleteRecordAsync(long userKey, DateTime now, Guid recordId, CancellationToken ct);
}

/// <summary>
/// Connect obligations (CON4). Obligations are read from the warehouse and never written. Every write re-checks the state under a row lock; staff writes also resolve the agreement
/// through <c>app.fnAllowedAgreement</c>, so an agreement outside their grants is simply not found.
/// </summary>
public sealed class DapperConnectObligationStore(IDbConnectionFactory db) : IConnectObligationStore
{
    public async Task<IReadOnlyDictionary<Guid, ConnectObligationBundle>> LoadAsync(IReadOnlyCollection<Guid> agreementIds, CancellationToken ct)
    {
        var result = agreementIds.Distinct().ToDictionary(id => id, _ => new ConnectObligationBundle());
        if (result.Count == 0) return result;
        var ids = result.Keys.ToArray();
        await using var c = await db.OpenAsync(ct);
        foreach (var o in await c.QueryAsync<(Guid Agreement, string Code, string Name, DateTime Due, string Status, string Evidence)>(new CommandDefinition("""
                     SELECT ca.PublicId, o.ObligationCode, o.ObligationName, o.DueDate, o.ObligationStatusCode, o.EvidenceStatusCode
                     FROM app.ConnectAgreement ca JOIN dw.FactPartnershipObligation o ON o.PartnershipAgreementKey = ca.PartnershipAgreementKey
                     WHERE ca.PublicId IN @ids ORDER BY o.DueDate, o.ObligationCode
                     """, new { ids }, cancellationToken: ct)))
            result[o.Agreement].Obligations.Add(new ConnectObligationRow { Code = o.Code, Name = o.Name, DueDate = o.Due, Status = o.Status, EvidenceStatus = o.Evidence });
        foreach (var e in await c.QueryAsync<(Guid Agreement, Guid Id, string Code, string Title, string Ref, string Status, string? Reason, DateTime Submitted, DateTime? Reviewed)>(new CommandDefinition("""
                     SELECT ca.PublicId, e.PublicId, e.ObligationCode, e.Title, e.ReferenceCode, e.StatusCode, e.ReturnReasonCode, e.SubmittedAtUtc, e.ReviewedAtUtc
                     FROM app.ConnectEvidence e JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = e.ConnectAgreementKey
                     WHERE ca.PublicId IN @ids ORDER BY e.SubmittedAtUtc DESC, e.ConnectEvidenceKey DESC
                     """, new { ids }, cancellationToken: ct)))
            result[e.Agreement].Evidence.Add(new ConnectEvidenceRow
            {
                Id = e.Id, ObligationCode = e.Code, Title = e.Title, ReferenceCode = e.Ref, Status = e.Status, ReturnReason = e.Reason, SubmittedAtUtc = e.Submitted, ReviewedAtUtc = e.Reviewed,
            });
        foreach (var k in await c.QueryAsync<(Guid Agreement, Guid Id, string Kind, string? Code, string Title, string Owner, DateTime? Due, string? Note, string Status, DateTime Created, DateTime? Done)>(new CommandDefinition("""
                     SELECT ca.PublicId, k.PublicId, k.KindCode, k.ObligationCode, k.Title, k.OwnerSideCode, k.DueDate, k.NoteText, k.StatusCode, k.CreatedAtUtc, k.DoneAtUtc
                     FROM app.ConnectRecord k JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = k.ConnectAgreementKey
                     WHERE ca.PublicId IN @ids ORDER BY k.CreatedAtUtc DESC, k.ConnectRecordKey DESC
                     """, new { ids }, cancellationToken: ct)))
            result[k.Agreement].Records.Add(new ConnectRecordRow
            {
                Id = k.Id, Kind = k.Kind, ObligationCode = k.Code, Title = k.Title, OwnerSide = k.Owner, DueDate = k.Due, Note = k.Note, Status = k.Status, CreatedAtUtc = k.Created, DoneAtUtc = k.Done,
            });
        return result;
    }

    public async Task<PartnerResult> AddEvidenceAsync(long userKey, DateTime now, Guid agreementId, string obligationCode, string title, string referenceCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        // The agreement row is locked so two submissions for one obligation cannot both pass the "none waiting" check.
        var found = await c.QuerySingleOrDefaultAsync<(long Key, string Status, string Evidence)?>(new CommandDefinition("""
            SELECT ca.ConnectAgreementKey AS [Key], o.ObligationStatusCode AS [Status], o.EvidenceStatusCode AS Evidence
            FROM app.ConnectAgreement ca WITH (UPDLOCK)
            JOIN dw.FactPartnershipObligation o ON o.PartnershipAgreementKey = ca.PartnershipAgreementKey AND o.ObligationCode = @obligationCode
            WHERE ca.PublicId = @agreementId
            """, new { agreementId, obligationCode }, tx, cancellationToken: ct));
        if (found is not { } f) return PartnerResult.NotFound;
        var waiting = await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.ConnectEvidence WHERE ConnectAgreementKey = @key AND ObligationCode = @obligationCode AND StatusCode = N'SUBMITTED'", new { key = f.Key, obligationCode }, tx, cancellationToken: ct));
        if (ConnectObligationRules.SubmitProblem(ConnectObligationRules.IsComplete(f.Status, f.Evidence), waiting > 0) is not null) return PartnerResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ConnectEvidence(ConnectAgreementKey, ObligationCode, Title, ReferenceCode, StatusCode, SubmittedByUserKey, SubmittedAtUtc)
            VALUES(@key, @obligationCode, @title, @referenceCode, N'SUBMITTED', @userKey, @now)
            """, new { key = f.Key, obligationCode, title, referenceCode, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task<PartnerResult> ReviewEvidenceAsync(long userKey, DateTime now, Guid evidenceId, string? returnReason, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var e = await c.QuerySingleOrDefaultAsync<(long Key, string Status)?>(new CommandDefinition("""
            SELECT e.ConnectEvidenceKey AS [Key], e.StatusCode AS [Status]
            FROM app.ConnectEvidence e WITH (UPDLOCK)
            JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = e.ConnectAgreementKey
            WHERE e.PublicId = @evidenceId AND EXISTS (SELECT 1 FROM app.fnAllowedAgreement(@userKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey)
            """, new { evidenceId, userKey, now }, tx, cancellationToken: ct));
        if (e is not { } row) return PartnerResult.NotFound;
        if (row.Status != ConnectObligationRules.EvidenceSubmitted) return PartnerResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ConnectEvidence SET StatusCode = @status, ReturnReasonCode = @returnReason, ReviewedByUserKey = @userKey, ReviewedAtUtc = @now WHERE ConnectEvidenceKey = @key
            """, new { status = returnReason is null ? ConnectObligationRules.EvidenceAccepted : ConnectObligationRules.EvidenceReturned, returnReason, userKey, now, key = row.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task<PartnerResult> AddRecordAsync(long userKey, DateTime now, Guid agreementId, ConnectRecordRow record, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT ca.ConnectAgreementKey FROM app.ConnectAgreement ca
            WHERE ca.PublicId = @agreementId AND EXISTS (SELECT 1 FROM app.fnAllowedAgreement(@userKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey)
            """, new { agreementId, userKey, now }, tx, cancellationToken: ct));
        if (key is not { } k) return PartnerResult.NotFound;
        if (record.ObligationCode is { } code)
        {
            var has = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
                SELECT COUNT(*) FROM app.ConnectAgreement ca JOIN dw.FactPartnershipObligation o ON o.PartnershipAgreementKey = ca.PartnershipAgreementKey
                WHERE ca.ConnectAgreementKey = @k AND o.ObligationCode = @code
                """, new { k, code }, tx, cancellationToken: ct));
            if (has == 0) return PartnerResult.NotFound;
        }
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ConnectRecord(ConnectAgreementKey, KindCode, ObligationCode, Title, OwnerSideCode, DueDate, NoteText, StatusCode, CreatedByUserKey, CreatedAtUtc)
            VALUES(@k, @kind, @code, @title, @owner, @due, @note, N'OPEN', @userKey, @now)
            """, new { k, kind = record.Kind, code = record.ObligationCode, title = record.Title, owner = record.OwnerSide, due = record.DueDate, note = record.Note, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }

    public async Task<PartnerResult> CompleteRecordAsync(long userKey, DateTime now, Guid recordId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var r = await c.QuerySingleOrDefaultAsync<(long Key, string Status)?>(new CommandDefinition("""
            SELECT k.ConnectRecordKey AS [Key], k.StatusCode AS [Status]
            FROM app.ConnectRecord k WITH (UPDLOCK)
            JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = k.ConnectAgreementKey
            WHERE k.PublicId = @recordId AND EXISTS (SELECT 1 FROM app.fnAllowedAgreement(@userKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey)
            """, new { recordId, userKey, now }, tx, cancellationToken: ct));
        if (r is not { } row) return PartnerResult.NotFound;
        if (row.Status != ConnectObligationRules.RecordOpen) return PartnerResult.Conflict;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.ConnectRecord SET StatusCode = N'DONE', DoneAtUtc = @now WHERE ConnectRecordKey = @key", new { now, key = row.Key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return PartnerResult.Ok;
    }
}
