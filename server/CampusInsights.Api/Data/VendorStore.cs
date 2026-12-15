using Dapper;

namespace CampusInsights.Api.Data;

public sealed class VendorOrgRow
{
    public Guid PublicId { get; set; }
    public string Name { get; set; } = "";
    public string StatusCode { get; set; } = "";
}

public sealed class VendorCoverageRow
{
    public string PropertyName { get; set; } = "";
    public DateTime? ApprovedUntil { get; set; }
}

public sealed class VendorWorkerRow
{
    public Guid PublicId { get; set; }
    public string GivenName { get; set; } = "";
    public string RoleCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateTime? ClearedUntil { get; set; }
    public bool IsYou { get; set; }
}

public sealed class VendorDocumentRow
{
    public string DocumentCode { get; set; } = "";
    public string? ReferenceCode { get; set; }
    public DateTime? ExpiryDate { get; set; }
}

public sealed record VendorRows(
    VendorOrgRow Org, string RelationshipRoleCode, IReadOnlyList<string> Categories, IReadOnlyList<VendorCoverageRow> Coverage, IReadOnlyList<VendorWorkerRow> Workers, IReadOnlyList<VendorDocumentRow> Documents);

public sealed record VendorAdminRows(
    VendorOrgRow Org, IReadOnlyList<string> Categories, IReadOnlyList<VendorCoverageRow> Coverage, IReadOnlyList<VendorWorkerRow> Workers, IReadOnlyList<VendorDocumentRow> Documents);

public interface IVendorStore
{
    /// <summary>The company of the person's own crew relationship in force (the one named, or the oldest). None when there is none.</summary>
    Task<VendorRows?> LoadOwnAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Every vendor company with its categories, coverage, workers and documents. For the platform administrator.</summary>
    Task<IReadOnlyList<VendorAdminRows>> ListAllAsync(CancellationToken ct);
    /// <summary>Sets a vendor company's status. False when there is no such company.</summary>
    Task<bool> SetOrganizationStatusAsync(Guid organizationId, string status, CancellationToken ct);
    /// <summary>Sets a worker's status. False when there is no such worker.</summary>
    Task<bool> SetWorkerStatusAsync(Guid workerId, string status, CancellationToken ct);
}

public sealed class DapperVendorStore(IDbConnectionFactory db) : IVendorStore
{
    public async Task<VendorRows?> LoadOwnAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The only way to a company: the signed-in user's own active crew relationship, in force. A relationship id (public) can narrow it, never widen it.
        var rel = await c.QuerySingleOrDefaultAsync<(long RelKey, long OrgKey, string Role)?>(new CommandDefinition("""
            SELECT TOP (1) r.RelationshipKey, r.OrganizationKey, r.RelationshipCode
            FROM app.Relationship r JOIN app.Organization o ON o.OrganizationKey = r.OrganizationKey AND o.OrganizationTypeCode = N'VENDOR'
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'crew' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
              AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
        if (rel is null) return null;
        var x = rel.Value;
        var org = await c.QuerySingleAsync<VendorOrgRow>(new CommandDefinition(
            "SELECT PublicId, OrganizationName AS Name, StatusCode FROM app.Organization WHERE OrganizationKey = @org", new { org = x.OrgKey }, cancellationToken: ct));
        var rows = await ReadAsync(c, x.OrgKey, x.RelKey, ct);
        return new VendorRows(org, x.Role, rows.Categories, rows.Coverage, rows.Workers, rows.Documents);
    }

    public async Task<IReadOnlyList<VendorAdminRows>> ListAllAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var orgs = (await c.QueryAsync<(long Key, Guid PublicId, string Name, string StatusCode)>(new CommandDefinition(
            "SELECT OrganizationKey, PublicId, OrganizationName, StatusCode FROM app.Organization WHERE OrganizationTypeCode = N'VENDOR' ORDER BY OrganizationName", cancellationToken: ct))).ToList();
        var list = new List<VendorAdminRows>();
        foreach (var o in orgs)
        {
            var r = await ReadAsync(c, o.Key, null, ct);
            list.Add(new VendorAdminRows(new VendorOrgRow { PublicId = o.PublicId, Name = o.Name, StatusCode = o.StatusCode }, r.Categories, r.Coverage, r.Workers, r.Documents));
        }
        return list;
    }

    public async Task<bool> SetOrganizationStatusAsync(Guid organizationId, string status, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.Organization SET StatusCode = @status WHERE PublicId = @organizationId AND OrganizationTypeCode = N'VENDOR'", new { organizationId, status }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> SetWorkerStatusAsync(Guid workerId, string status, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.VendorWorker SET StatusCode = @status WHERE PublicId = @workerId", new { workerId, status }, cancellationToken: ct)) > 0;
    }

    private static async Task<(List<string> Categories, List<VendorCoverageRow> Coverage, List<VendorWorkerRow> Workers, List<VendorDocumentRow> Documents)> ReadAsync(
        System.Data.Common.DbConnection c, long orgKey, long? ownRelationshipKey, CancellationToken ct)
    {
        var categories = (await c.QueryAsync<string>(new CommandDefinition(
            "SELECT CategoryCode FROM app.VendorCategory WHERE OrganizationKey = @orgKey ORDER BY CategoryCode", new { orgKey }, cancellationToken: ct))).ToList();
        var coverage = (await c.QueryAsync<VendorCoverageRow>(new CommandDefinition("""
            SELECT p.PropertyName, v.ApprovedUntil FROM app.VendorCoverage v JOIN dw.DimProperty p ON p.PropertyKey = v.PropertyKey
            WHERE v.OrganizationKey = @orgKey ORDER BY p.PropertyName
            """, new { orgKey }, cancellationToken: ct))).ToList();
        var workers = (await c.QueryAsync<VendorWorkerRow>(new CommandDefinition("""
            SELECT PublicId, GivenName, RoleCode, StatusCode, ClearedUntil, CAST(CASE WHEN RelationshipKey IS NOT NULL AND RelationshipKey = @own THEN 1 ELSE 0 END AS BIT) AS IsYou
            FROM app.VendorWorker WHERE OrganizationKey = @orgKey ORDER BY VendorWorkerKey
            """, new { orgKey, own = ownRelationshipKey }, cancellationToken: ct))).ToList();
        var documents = (await c.QueryAsync<VendorDocumentRow>(new CommandDefinition(
            "SELECT DocumentCode, ReferenceCode, ExpiryDate FROM app.VendorDocument WHERE OrganizationKey = @orgKey ORDER BY VendorDocumentKey", new { orgKey }, cancellationToken: ct))).ToList();
        return (categories, coverage, workers, documents);
    }
}
