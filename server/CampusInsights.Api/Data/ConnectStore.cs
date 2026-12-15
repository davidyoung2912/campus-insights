using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ConnectAgreementRow
{
    public long AgreementKey { get; set; }
    public Guid PublicId { get; set; }
    public string OrganizationName { get; set; } = "";
    public string AgreementCode { get; set; } = "";
    public string UniversityName { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string AggregationLevel { get; set; } = "";
    public DateTime? EntitlementEndDate { get; set; }
    public DateTime? AgreementEndDate { get; set; }
    public DateTime NextReviewDate { get; set; }
    public DateTime? LastReviewedAtUtc { get; set; }
    public List<(string Product, string Action)> Entitlements { get; } = [];
    public List<(string Code, string Name)> Projects { get; } = [];
}

public sealed record ConnectOwnRows(string OrganizationName, string RelationshipRoleCode, IReadOnlyList<ConnectAgreementRow> Agreements);

public sealed record ConnectBuildingCount(string Code, string Name, int RentableBeds, int LeasedBeds);

/// <summary>The property behind one agreement: the snapshot totals (null when there is no snapshot on or before the date) and the beds by building.</summary>
public sealed record ConnectSummaryRows(string PropertyName, DateOnly? SnapshotDate, int? RentableBeds, int? LeasedBeds, IReadOnlyList<ConnectBuildingCount> Buildings);

public interface IConnectStore
{
    /// <summary>The bed counts of the property under one agreement, by its public id. Counts only. None when there is no such agreement.</summary>
    Task<ConnectSummaryRows?> SummaryAsync(Guid agreementId, DateOnly asOf, CancellationToken ct);
    /// <summary>The organization of the person's own connect relationship in force (the one named, or the oldest) with its agreements. None when there is none.</summary>
    Task<ConnectOwnRows?> LoadOwnAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Every partner agreement with its entitlements and projects. For the platform administrator.</summary>
    Task<IReadOnlyList<ConnectAgreementRow>> ListAllAsync(CancellationToken ct);
    /// <summary>The partner agreements whose partnership agreement the staff user may reach through <c>app.fnAllowedAgreement</c> (CON3). Never widens that grant.</summary>
    Task<IReadOnlyList<ConnectAgreementRow>> ListScopedAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>Sets an agreement's hand-set status. False when there is no such agreement.</summary>
    Task<bool> SetStatusAsync(Guid agreementId, string status, CancellationToken ct);
    /// <summary>Records an access review and the next review date. False when there is no such agreement.</summary>
    Task<bool> RecordReviewAsync(Guid agreementId, long reviewerUserKey, DateTime reviewedUtc, DateOnly nextReview, CancellationToken ct);
}

public sealed class DapperConnectStore(IDbConnectionFactory db) : IConnectStore
{
    public async Task<ConnectOwnRows?> LoadOwnAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The only way to an organization: the signed-in user's own active connect relationship, in force. A relationship id (public) can narrow it, never widen it.
        var rel = await c.QuerySingleOrDefaultAsync<(long OrgKey, string OrgName, string Role)?>(new CommandDefinition("""
            SELECT TOP (1) r.OrganizationKey, o.OrganizationName, r.RelationshipCode
            FROM app.Relationship r JOIN app.Organization o ON o.OrganizationKey = r.OrganizationKey AND o.OrganizationTypeCode = N'UNIVERSITY'
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'connect' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
              AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
        if (rel is null) return null;
        var x = rel.Value;
        return new ConnectOwnRows(x.OrgName, x.Role, await ReadAsync(c, x.OrgKey, null, DateTime.UtcNow, ct));
    }

    public async Task<ConnectSummaryRows?> SummaryAsync(Guid agreementId, DateOnly asOf, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The property is reached only through the agreement's own row; the caller has already checked the agreement belongs to the person's organization.
        var head = await c.QuerySingleOrDefaultAsync<(long PropertyKey, string PropertyName)?>(new CommandDefinition("""
            SELECT p.PropertyKey, p.PropertyName
            FROM app.ConnectAgreement ca
            JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = ca.PartnershipAgreementKey
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE ca.PublicId = @agreementId
            """, new { agreementId }, cancellationToken: ct));
        if (head is null) return null;
        var propertyKey = head.Value.PropertyKey;
        var snap = await c.QuerySingleOrDefaultAsync<(DateTime SnapshotDate, int RentableBeds, int LeasedBeds)?>(new CommandDefinition(
            "SELECT i.SnapshotDate, CAST(i.RentableBeds AS INT) AS RentableBeds, CAST(i.LeasedBeds AS INT) AS LeasedBeds FROM sem.fnOccupancyInventoryAsOf(@asOf) i WHERE i.PropertyKey = @propertyKey",
            new { asOf = asOf.ToDateTime(TimeOnly.MinValue), propertyKey }, cancellationToken: ct));
        var buildings = (await c.QueryAsync<ConnectBuildingCount>(new CommandDefinition("""
            WITH alc AS (
                SELECT al.UnitKey, SUM(CAST(al.AllocationQuantity AS INT)) AS Qty
                FROM dw.BridgeLeaseSpaceAllocation al
                JOIN dw.FactLeaseAgreement l ON l.LeaseKey = al.LeaseKey
                WHERE l.LeaseStatusCode = N'EXECUTED' AND al.UnitKey IS NOT NULL AND al.EffectiveStartDate <= @asOf AND al.EffectiveEndDate >= @asOf
                GROUP BY al.UnitKey),
            ub AS (
                SELECT bed.UnitKey, COUNT(*) AS Beds, SUM(CASE WHEN bed.IsRentable = 1 THEN 1 ELSE 0 END) AS Rentable
                FROM dw.DimBed bed WHERE bed.PropertyKey = @propertyKey GROUP BY bed.UnitKey)
            SELECT b.BuildingCode AS Code, b.BuildingName AS Name, CAST(SUM(ub.Rentable) AS INT) AS RentableBeds,
                   CAST(SUM(CASE WHEN alc.Qty IS NULL THEN 0 WHEN alc.Qty > ub.Beds THEN ub.Beds ELSE alc.Qty END) AS INT) AS LeasedBeds
            FROM dw.DimUnit u
            JOIN ub ON ub.UnitKey = u.UnitKey
            JOIN dw.DimBuilding b ON b.BuildingKey = u.BuildingKey
            LEFT JOIN alc ON alc.UnitKey = u.UnitKey
            WHERE u.PropertyKey = @propertyKey
            GROUP BY b.BuildingCode, b.BuildingName
            ORDER BY b.BuildingCode
            """, new { asOf = asOf.ToDateTime(TimeOnly.MinValue), propertyKey }, cancellationToken: ct))).ToList();
        return new ConnectSummaryRows(head.Value.PropertyName, snap is { } s ? DateOnly.FromDateTime(s.SnapshotDate) : null, snap?.RentableBeds, snap?.LeasedBeds, buildings);
    }

    public async Task<IReadOnlyList<ConnectAgreementRow>> ListAllAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await ReadAsync(c, null, null, DateTime.UtcNow, ct);
    }

    public async Task<IReadOnlyList<ConnectAgreementRow>> ListScopedAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await ReadAsync(c, null, userKey, nowUtc, ct);
    }

    public async Task<bool> SetStatusAsync(Guid agreementId, string status, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.ConnectAgreement SET StatusCode = @status WHERE PublicId = @agreementId", new { agreementId, status }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> RecordReviewAsync(Guid agreementId, long reviewerUserKey, DateTime reviewedUtc, DateOnly nextReview, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ConnectAgreement SET LastReviewedAtUtc = @reviewedUtc, LastReviewedByUserKey = @reviewerUserKey, NextReviewDate = @next WHERE PublicId = @agreementId
            """, new { agreementId, reviewerUserKey, reviewedUtc, next = nextReview.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct)) > 0;
    }

    internal static async Task<IReadOnlyList<ConnectAgreementRow>> ReadAsync(System.Data.Common.DbConnection c, long? orgKey, long? userKey, DateTime now, CancellationToken ct, long? propertyKey = null)
    {
        var agreements = (await c.QueryAsync<ConnectAgreementRow>(new CommandDefinition("""
            SELECT ca.ConnectAgreementKey AS AgreementKey, ca.PublicId, o.OrganizationName, a.AgreementCode, u.UniversityName, p.PropertyName, ca.StatusCode,
                   ca.AggregationLevelCode AS AggregationLevel, ca.EntitlementEndDate, a.EffectiveEndDate AS AgreementEndDate, ca.NextReviewDate, ca.LastReviewedAtUtc
            FROM app.ConnectAgreement ca
            JOIN app.Organization o ON o.OrganizationKey = ca.OrganizationKey AND o.OrganizationTypeCode = N'UNIVERSITY'
            JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = ca.PartnershipAgreementKey
            JOIN dw.DimUniversity u ON u.UniversityKey = a.UniversityKey
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE (@orgKey IS NULL OR ca.OrganizationKey = @orgKey) AND (@propertyKey IS NULL OR a.PropertyKey = @propertyKey)
              AND (@userKey IS NULL OR EXISTS (SELECT 1 FROM app.fnAllowedAgreement(@userKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey))
            ORDER BY o.OrganizationName, a.AgreementCode
            """, new { orgKey, userKey, now, propertyKey }, cancellationToken: ct))).ToList();
        if (agreements.Count == 0) return agreements;
        var keys = agreements.Select(a => a.AgreementKey).ToArray();
        var byKey = agreements.ToDictionary(a => a.AgreementKey);
        foreach (var e in await c.QueryAsync<(long Key, string Product, string Action)>(new CommandDefinition(
                     "SELECT ConnectAgreementKey, DataProductCode, ActionCode FROM app.ConnectEntitlement WHERE ConnectAgreementKey IN @keys ORDER BY ConnectEntitlementKey", new { keys }, cancellationToken: ct)))
            byKey[e.Key].Entitlements.Add((e.Product, e.Action));
        foreach (var p in await c.QueryAsync<(long Key, string Code, string Name)>(new CommandDefinition("""
                     SELECT cp.ConnectAgreementKey, pr.ProjectCode, pr.ProjectName FROM app.ConnectAgreementProject cp JOIN dw.DimProject pr ON pr.ProjectKey = cp.ProjectKey
                     WHERE cp.ConnectAgreementKey IN @keys ORDER BY pr.ProjectCode
                     """, new { keys }, cancellationToken: ct)))
            byKey[p.Key].Projects.Add((p.Code, p.Name));
        return agreements;
    }
}
