using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A guarantor's own access in force. The keys stay inside the data layer and the service.</summary>
public sealed class GuarantorContext
{
    public long RelationshipKey { get; set; }
    public long ResidentProfileKey { get; set; }
    public string? PropertyName { get; set; }
}

public sealed class GuarantyVersionRow
{
    public int VersionNo { get; set; }
    public string KindCode { get; set; } = "";
    public string MatchCode { get; set; } = "";
    public string SourceReference { get; set; } = "";
    public string CoveredCode { get; set; } = "";
    public decimal? LimitAmount { get; set; }
    public DateTime EffectiveDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime RecordedUtc { get; set; }
}

/// <summary>Kind is SIGNED, PROOF, PAYMENT, CHECKLIST, CASE or VIEW; Code is the document, charge or item code; PublicId is the document's public id for a proof receipt.</summary>
public sealed class GuarantorActionRow
{
    public string Kind { get; set; } = "";
    public string? Code { get; set; }
    public Guid? PublicId { get; set; }
    public string? Reference { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}

/// <summary>Every method but the first takes keys the first returned for the signed-in person, so no caller can name another relationship.</summary>
public interface IFamilyGuarantorStore
{
    /// <summary>The person's own GUARANTOR relationship in force (the one named, or the oldest). Null when there is none.</summary>
    Task<GuarantorContext?> ContextAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>The records of the obligation recorded so far, newest first.</summary>
    Task<IReadOnlyList<GuarantyVersionRow>> VersionsAsync(long relationshipKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>What this person did, newest first.</summary>
    Task<IReadOnlyList<GuarantorActionRow>> HistoryAsync(long userKey, long relationshipKey, long residentProfileKey, CancellationToken ct);
}

/// <summary>The end date of a relationship's current guaranty record, for the guarantor pages that close once it has passed. Expects the relationship as <c>r</c> and <c>@nowUtc</c>.</summary>
public static class FamilyGuarantySql
{
    public const string EndDate = "(SELECT TOP (1) g.EndDate FROM app.FamilyGuaranty g WHERE g.RelationshipKey = r.RelationshipKey AND g.RecordedUtc <= @nowUtc ORDER BY g.VersionNo DESC)";
}

public sealed class DapperFamilyGuarantorStore(IDbConnectionFactory db) : IFamilyGuarantorStore
{
    public async Task<GuarantorContext?> ContextAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<GuarantorContext>(new CommandDefinition("""
            SELECT TOP (1) r.RelationshipKey, r.ResidentProfileKey, p.PropertyName
            FROM app.Relationship r
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
            JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.RelationshipCode = N'GUARANTOR' AND r.StatusCode = N'ACTIVE'
              AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc) AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<GuarantyVersionRow>> VersionsAsync(long relationshipKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<GuarantyVersionRow>(new CommandDefinition("""
            SELECT TOP (20) VersionNo, KindCode, MatchCode, SourceReference, CoveredCode, LimitAmount,
                   CAST(EffectiveDate AS DATETIME2(3)) AS EffectiveDate, CAST(EndDate AS DATETIME2(3)) AS EndDate, RecordedUtc
            FROM app.FamilyGuaranty WHERE RelationshipKey = @relationshipKey AND RecordedUtc <= @nowUtc ORDER BY VersionNo DESC
            """, new { relationshipKey, nowUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<GuarantorActionRow>> HistoryAsync(long userKey, long relationshipKey, long residentProfileKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<GuarantorActionRow>(new CommandDefinition("""
            SELECT TOP (100) x.Kind, x.Code, x.PublicId, x.Reference, x.OccurredAtUtc
            FROM (
              SELECT CASE d.DocumentCode WHEN N'GUARANTY' THEN N'SIGNED' ELSE N'PROOF' END AS Kind, d.DocumentCode AS Code, d.PublicId,
                     CASE d.DocumentCode WHEN N'GUARANTY' THEN d.ReferenceCode END AS Reference, d.SubmittedAtUtc AS OccurredAtUtc
              FROM app.FamilyDocument d WHERE d.ResidentProfileKey = @residentProfileKey AND d.SubmittedByUserKey = @userKey AND d.SubmittedAtUtc IS NOT NULL
              UNION ALL
              SELECT N'PAYMENT', ChargeCode, NULL, ConfirmationReference, PaidAtUtc FROM app.FamilyCharge
              WHERE ResidentProfileKey = @residentProfileKey AND PaidByUserKey = @userKey AND PaidAtUtc IS NOT NULL
              UNION ALL
              SELECT N'CHECKLIST', ItemCode, NULL, NULL, DoneAtUtc FROM app.FamilyChecklistItem
              WHERE ResidentProfileKey = @residentProfileKey AND DoneByUserKey = @userKey AND DoneAtUtc IS NOT NULL
              UNION ALL
              SELECT N'CASE', TopicCode, NULL, ReferenceCode, CreatedAtUtc FROM app.FamilySupportCase WHERE RelationshipKey = @relationshipKey
              UNION ALL
              SELECT N'VIEW', WhatCode, NULL, NULL, OccurredAtUtc FROM app.FamilyAccessLog WHERE RelationshipKey = @relationshipKey
            ) x
            ORDER BY x.OccurredAtUtc DESC
            """, new { userKey, relationshipKey, residentProfileKey }, cancellationToken: ct))).ToList();
    }
}
