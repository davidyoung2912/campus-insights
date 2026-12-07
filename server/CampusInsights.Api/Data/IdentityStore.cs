using System.Text.Json.Nodes;
using CampusInsights.Api.Contracts;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>Who the caller is allowed to be and see: permissions, roles, scope grants, display preferences and dashboard layouts. Keys passed in are internal and stay in this layer.</summary>
public interface IIdentityStore
{
    Task<string[]> PermissionsAsync(long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<RoleSummary>> RolesAsync(long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<ScopeGrantSummary>> ScopesAsync(long userKey, DateTime now, CancellationToken ct);
    Task<JsonObject> PreferencesAsync(long userKey, CancellationToken ct);
    /// <summary>Replaces the user's preference set: keys not in <paramref name="preferences"/> are removed.</summary>
    Task SavePreferencesAsync(long userKey, JsonObject preferences, CancellationToken ct);
    Task<JsonObject?> DashboardLayoutAsync(long userKey, string personaCode, string layoutCode, CancellationToken ct);
    Task SaveDashboardLayoutAsync(long userKey, string personaCode, string layoutCode, JsonObject layout, CancellationToken ct);
}

public sealed class DapperIdentityStore(IDbConnectionFactory db) : IIdentityStore
{
    public async Task<string[]> PermissionsAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<string>(new CommandDefinition("""
            SELECT DISTINCT pe.PermissionCode
            FROM app.UserRole ur
            JOIN app.AppUser u ON u.AppUserKey = ur.AppUserKey
            JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey
            JOIN app.Permission pe ON pe.PermissionKey = rp.PermissionKey
            JOIN app.AccessDomainPermission dp ON dp.PermissionKey = pe.PermissionKey AND dp.AccessDomainCode = u.AccessDomainCode
            WHERE ur.AppUserKey = @userKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now)
            ORDER BY pe.PermissionCode
            """, new { userKey, now }, cancellationToken: ct));
        return rows.ToArray();
    }

    public async Task<IReadOnlyList<RoleSummary>> RolesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<RoleSummary>(new CommandDefinition("""
            SELECT r.PublicId AS RoleId, r.RoleCode, r.RoleName, r.PersonaCode, CAST(0 AS bit) AS IsDefault
            FROM app.UserRole ur JOIN app.Role r ON r.RoleKey = ur.RoleKey
            WHERE ur.AppUserKey = @userKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now)
            ORDER BY r.RoleCode
            """, new { userKey, now }, cancellationToken: ct))).ToList();
        // The first role is the default one until a user can choose (Phase 8).
        if (rows.Count > 0) rows[0] = rows[0] with { IsDefault = true };
        return rows;
    }

    public async Task<IReadOnlyList<ScopeGrantSummary>> ScopesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<ScopeGrantSummary>(new CommandDefinition("""
            SELECT g.ScopeTypeCode AS ScopeType,
                   COALESCE(o.PublicId, r.PublicId, p.PublicId, v.PublicId, pr.PublicId, pa.PublicId) AS ScopeId,
                   COALESCE(o.OrganizationName, r.RegionName, p.PropertyName, v.VehicleName, pr.ProjectName, pa.AgreementCode) AS DisplayName,
                   g.GrantTypeCode AS GrantType
            FROM app.UserScopeGrant g
            LEFT JOIN dw.DimOrganization o ON o.OrganizationKey = g.OrganizationKey
            LEFT JOIN dw.DimRegion r ON r.RegionKey = g.RegionKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = g.PropertyKey
            LEFT JOIN dw.DimOwnershipVehicle v ON v.OwnershipVehicleKey = g.OwnershipVehicleKey
            LEFT JOIN dw.DimProject pr ON pr.ProjectKey = g.ProjectKey
            LEFT JOIN dw.FactPartnershipAgreement pa ON pa.PartnershipAgreementKey = g.PartnershipAgreementKey
            WHERE g.AppUserKey = @userKey AND g.EffectiveStartUtc <= @now AND (g.EffectiveEndUtc IS NULL OR g.EffectiveEndUtc > @now)
            ORDER BY g.ScopeTypeCode, DisplayName
            """, new { userKey, now }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<JsonObject> PreferencesAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<PreferenceRow>(new CommandDefinition(
            "SELECT PreferenceCode, PreferenceJson FROM app.UserPreference WHERE AppUserKey = @userKey ORDER BY PreferenceCode",
            new { userKey }, cancellationToken: ct));
        var result = new JsonObject();
        foreach (var row in rows) result[row.PreferenceCode] = JsonNode.Parse(row.PreferenceJson);
        return result;
    }

    public async Task SavePreferencesAsync(long userKey, JsonObject preferences, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var codes = preferences.Select(p => p.Key).ToArray();
        await c.ExecuteAsync(new CommandDefinition(
            codes.Length == 0
                ? "DELETE FROM app.UserPreference WHERE AppUserKey = @userKey"
                : "DELETE FROM app.UserPreference WHERE AppUserKey = @userKey AND PreferenceCode NOT IN @codes",
            new { userKey, codes }, tx, cancellationToken: ct));
        foreach (var (code, value) in preferences)
        {
            var json = value?.ToJsonString() ?? "null";
            await c.ExecuteAsync(new CommandDefinition("""
                UPDATE app.UserPreference SET PreferenceJson = @json, UpdatedAtUtc = SYSUTCDATETIME() WHERE AppUserKey = @userKey AND PreferenceCode = @code;
                IF @@ROWCOUNT = 0 INSERT INTO app.UserPreference(AppUserKey, PreferenceCode, PreferenceJson) VALUES(@userKey, @code, @json);
                """, new { userKey, code, json }, tx, cancellationToken: ct));
        }
        await tx.CommitAsync(ct);
    }

    public async Task<JsonObject?> DashboardLayoutAsync(long userKey, string personaCode, string layoutCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var json = await c.QuerySingleOrDefaultAsync<string>(new CommandDefinition(
            "SELECT LayoutJson FROM app.DashboardLayout WHERE AppUserKey = @userKey AND PersonaCode = @personaCode AND LayoutCode = @layoutCode",
            new { userKey, personaCode, layoutCode }, cancellationToken: ct));
        return json is null ? null : JsonNode.Parse(json) as JsonObject;
    }

    public async Task SaveDashboardLayoutAsync(long userKey, string personaCode, string layoutCode, JsonObject layout, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var json = layout.ToJsonString();
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.DashboardLayout SET LayoutJson = @json, UpdatedAtUtc = SYSUTCDATETIME() WHERE AppUserKey = @userKey AND PersonaCode = @personaCode AND LayoutCode = @layoutCode;
            IF @@ROWCOUNT = 0 INSERT INTO app.DashboardLayout(AppUserKey, PersonaCode, LayoutCode, LayoutJson, IsDefault) VALUES(@userKey, @personaCode, @layoutCode, @json, 0);
            """, new { userKey, personaCode, layoutCode, json }, cancellationToken: ct));
    }

    private sealed class PreferenceRow
    {
        public string PreferenceCode { get; set; } = "";
        public string PreferenceJson { get; set; } = "null";
    }
}
