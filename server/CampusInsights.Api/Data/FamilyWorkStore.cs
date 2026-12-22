using Dapper;

namespace CampusInsights.Api.Data;

public sealed class FamilyRelationshipRow
{
    public Guid PublicId { get; set; }
    public string RelationshipCode { get; set; } = "";
    public string? PropertyName { get; set; }
    /// <summary>When the guaranty's current record ends; null for a relationship with none.</summary>
    public DateTime? GuarantyEndDate { get; set; }
    /// <summary>When the payer's authority ends; null for a relationship with none.</summary>
    public DateTime? PayerExpiryDate { get; set; }
}

public sealed class FamilyTaskRow
{
    public Guid PublicId { get; set; }
    public string TaskCode { get; set; } = "";
    public string? DocumentCode { get; set; }
    public DateTime DueDate { get; set; }
    public string StatusCode { get; set; } = "";
    public DateTime? CompletedAtUtc { get; set; }
}

public sealed class FamilyDocumentRow
{
    public Guid PublicId { get; set; }
    public string DocumentCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string? ReferenceCode { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public bool IsDesignatedSigner { get; set; }
    /// <summary>When the signed-in person signed or gave it; null when they did not.</summary>
    public DateTime? SubmittedAtUtc { get; set; }
}

public sealed record FamilyWorkRows(FamilyRelationshipRow Relationship, IReadOnlyList<FamilyTaskRow> Tasks, IReadOnlyList<FamilyDocumentRow> Documents);

public interface IFamilyWorkStore
{
    /// <summary>The person's own family relationship in force at <paramref name="nowUtc"/> (the one named, or the oldest) and the tasks and documents of the resident it is about. None when there is no such relationship.</summary>
    Task<FamilyWorkRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Marks the guaranty signed and its task done, in one transaction, only for the designated signer while it waits. False when nothing matched.</summary>
    Task<bool> SignAsync(long userKey, Guid? relationshipId, Guid documentId, string confirmationReference, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records a proof of insurance (a reference and an end date) and completes its task, in one transaction, while the document is not started or was sent back. False when nothing matched.</summary>
    Task<bool> SubmitProofAsync(long userKey, Guid? relationshipId, Guid documentId, string referenceCode, DateOnly expiry, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperFamilyWorkStore(IDbConnectionFactory db) : IFamilyWorkStore
{
    // The only way to a family document: the signed-in user's own relationship, in force, tied to the document's resident. A relationship id (public) can narrow it, never widen it.
    private const string OwnRelationship = """
        JOIN app.Relationship r ON r.ResidentProfileKey = d.ResidentProfileKey AND r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.StatusCode = N'ACTIVE'
             AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc) AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
        """;

    public async Task<FamilyWorkRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rel = await c.QuerySingleOrDefaultAsync<(long Key, long Profile, Guid PublicId, string Code, string? Property, DateTime? GuarantyEnd)?>(new CommandDefinition($"""
            SELECT TOP (1) r.RelationshipKey, r.ResidentProfileKey, r.PublicId, r.RelationshipCode, p.PropertyName, {FamilyGuarantySql.EndDate} AS GuarantyEnd
            FROM app.Relationship r
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
            JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
              AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
        if (rel is null) return null;
        var x = rel.Value;
        var tasks = (await c.QueryAsync<FamilyTaskRow>(new CommandDefinition("""
            SELECT PublicId, TaskCode, DocumentCode, DueDate, StatusCode, CompletedAtUtc FROM app.FamilyTask
            WHERE ResidentProfileKey = @profile AND RelationshipCode = @code ORDER BY CASE StatusCode WHEN N'OPEN' THEN 0 ELSE 1 END, DueDate, FamilyTaskKey
            """, new { profile = x.Profile, code = x.Code }, cancellationToken: ct))).ToList();
        // A relationship sees the documents its own tasks are about, so a relationship with no such task sees none.
        var documents = (await c.QueryAsync<FamilyDocumentRow>(new CommandDefinition("""
            SELECT d.PublicId, d.DocumentCode, d.StatusCode, d.ReferenceCode, d.ExpiryDate, CAST(CASE WHEN d.SignerRelationshipKey = @rel THEN 1 ELSE 0 END AS BIT) AS IsDesignatedSigner,
                   CASE WHEN d.SubmittedByUserKey = @userKey THEN d.SubmittedAtUtc END AS SubmittedAtUtc
            FROM app.FamilyDocument d
            WHERE d.ResidentProfileKey = @profile
              AND EXISTS(SELECT 1 FROM app.FamilyTask t WHERE t.ResidentProfileKey = d.ResidentProfileKey AND t.DocumentCode = d.DocumentCode AND t.RelationshipCode = @code)
            ORDER BY d.FamilyDocumentKey
            """, new { profile = x.Profile, code = x.Code, rel = x.Key, userKey }, cancellationToken: ct))).ToList();
        return new FamilyWorkRows(new FamilyRelationshipRow { PublicId = x.PublicId, RelationshipCode = x.Code, PropertyName = x.Property, GuarantyEndDate = x.GuarantyEnd }, tasks, documents);
    }

    public async Task<bool> SignAsync(long userKey, Guid? relationshipId, Guid documentId, string confirmationReference, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var changed = await c.ExecuteAsync(new CommandDefinition($"""
            UPDATE d SET StatusCode = N'SIGNED', ReferenceCode = @confirmationReference, UpdatedAtUtc = @nowUtc, UpdatedByUserKey = @userKey,
                   SubmittedAtUtc = @nowUtc, SubmittedByUserKey = @userKey
            FROM app.FamilyDocument d {OwnRelationship}
            WHERE d.PublicId = @documentId AND d.DocumentCode = N'GUARANTY' AND d.StatusCode = N'SENT_FOR_SIGNATURE' AND d.SignerRelationshipKey = r.RelationshipKey
            """, new { userKey, relationshipId, documentId, confirmationReference, nowUtc }, tx, cancellationToken: ct));
        if (changed == 0) { await tx.RollbackAsync(ct); return false; }
        await CompleteTaskAsync(c, tx, documentId, nowUtc, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> SubmitProofAsync(long userKey, Guid? relationshipId, Guid documentId, string referenceCode, DateOnly expiry, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var changed = await c.ExecuteAsync(new CommandDefinition($"""
            UPDATE d SET StatusCode = N'SUBMITTED', ReferenceCode = @referenceCode, ExpiryDate = @expiry, UpdatedAtUtc = @nowUtc, UpdatedByUserKey = @userKey,
                   SubmittedAtUtc = @nowUtc, SubmittedByUserKey = @userKey
            FROM app.FamilyDocument d {OwnRelationship}
            WHERE d.PublicId = @documentId AND d.DocumentCode = N'INSURANCE_PROOF' AND d.StatusCode IN(N'NOT_STARTED', N'REJECTED') AND r.RelationshipCode = N'GUARANTOR'
            """, new { userKey, relationshipId, documentId, referenceCode, expiry = expiry.ToDateTime(TimeOnly.MinValue), nowUtc }, tx, cancellationToken: ct));
        if (changed == 0) { await tx.RollbackAsync(ct); return false; }
        await CompleteTaskAsync(c, tx, documentId, nowUtc, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private static Task CompleteTaskAsync(System.Data.Common.DbConnection c, System.Data.Common.DbTransaction tx, Guid documentId, DateTime nowUtc, CancellationToken ct) =>
        c.ExecuteAsync(new CommandDefinition("""
            UPDATE t SET StatusCode = N'DONE', CompletedAtUtc = @nowUtc
            FROM app.FamilyTask t JOIN app.FamilyDocument d ON d.ResidentProfileKey = t.ResidentProfileKey AND d.DocumentCode = t.DocumentCode
            WHERE d.PublicId = @documentId AND t.StatusCode = N'OPEN'
            """, new { documentId, nowUtc }, tx, cancellationToken: ct));
}
