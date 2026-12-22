using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>An active relationship as the data layer reads it. No key leaves this layer: the public id is the relationship's PublicId.</summary>
public sealed class RelationshipRow
{
    public Guid PublicId { get; set; }
    public string RelationshipCode { get; set; } = "";
    public string? OrganizationName { get; set; }
    public string? PropertyName { get; set; }
}

public interface IConstituentStore
{
    /// <summary>The person's relationships in one app that are in force at <paramref name="nowUtc"/>: active, started, not ended, and (for an organization) the organization itself active. Oldest first.</summary>
    Task<IReadOnlyList<RelationshipRow>> ActiveAsync(long userKey, string product, DateTime nowUtc, CancellationToken ct);
    /// <summary>Names of the active properties in the person's scope (app.fnAllowedProperty), for a staff account of an app.</summary>
    Task<IReadOnlyList<string>> AssignedPropertiesAsync(long userKey, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperConstituentStore(IDbConnectionFactory db, IClock clock) : IConstituentStore
{
    public async Task<IReadOnlyList<string>> AssignedPropertiesAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<string>(new CommandDefinition("""
            SELECT p.PropertyName FROM app.fnAllowedProperty(@userKey, @nowUtc) a
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey AND p.IsActive = 1
            ORDER BY p.PropertyName
            """, new { userKey, nowUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<RelationshipRow>> ActiveAsync(long userKey, string product, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The only way to a relationship: rows tied to the signed-in user, in this app, in force now. A family relationship shows the resident's property by name, never the resident.
        return (await c.QueryAsync<RelationshipRow>(new CommandDefinition("""
            SELECT r.PublicId, r.RelationshipCode, o.OrganizationName, p.PropertyName
            FROM app.Relationship r
            LEFT JOIN app.Organization o ON o.OrganizationKey = r.OrganizationKey
            LEFT JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = r.ResidentProfileKey
            LEFT JOIN dw.DimResidentAccount ra ON ra.ResidentAccountKey = rp.ResidentAccountKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = ra.PropertyKey
            WHERE r.AppUserKey = @userKey AND r.ProductCode = @product AND r.StatusCode = N'ACTIVE'
              AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
              AND (r.OrganizationKey IS NULL OR o.StatusCode = N'ACTIVE')
              AND (r.EndsAtMoveIn = 0 OR @today <= COALESCE(rp.MoveInDate, DATEADD(DAY, rp.MoveInOffsetDays, @today)))
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, product, nowUtc, today = clock.Today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct))).ToList();
    }
}
