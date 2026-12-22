using Dapper;

namespace CampusInsights.Api.Data;

public sealed class FamilyNoticeRow
{
    public Guid PublicId { get; set; }
    public string KindCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTime PostedUtc { get; set; }
    public DateTime? EndsUtc { get; set; }
}

public sealed class FamilyChecklistRow
{
    public string ItemCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateTime? DoneAtUtc { get; set; }
}

public sealed record FamilyMoveInRows(
    FamilyRelationshipRow Relationship, IReadOnlyList<FamilyNoticeRow> Notices, IReadOnlyList<FamilyChecklistRow> Checklist, IReadOnlyDictionary<string, bool> Preferences);

public interface IFamilyMoveInStore
{
    /// <summary>The person's own family relationship in force at <paramref name="nowUtc"/> (the one named, or the oldest), the notices of the property the resident lives at, the checklist of that resident for this kind of relationship and the person's own notification choices for it. None when there is no such relationship.</summary>
    Task<FamilyMoveInRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Marks an item done, only through the person's own relationship of the item's kind, while it is open. False when nothing matched.</summary>
    Task<bool> CompleteAsync(long userKey, Guid relationshipId, string itemCode, DateTime nowUtc, CancellationToken ct);
    /// <summary>Saves the person's choice for a category on their own relationship (one row each). False when the relationship is not theirs.</summary>
    Task<bool> SetPreferenceAsync(long userKey, Guid relationshipId, string category, bool enabled, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperFamilyMoveInStore(IDbConnectionFactory db) : IFamilyMoveInStore
{
    private const string OwnRelationship = """
        FROM app.Relationship r
        WHERE r.AppUserKey = @userKey AND r.ProductCode = N'family' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
        """;

    public async Task<FamilyMoveInRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rel = await c.QuerySingleOrDefaultAsync<(long Key, long Profile, Guid PublicId, string Code, string? Property, long? PropertyKey, DateTime? GuarantyEnd, DateTime? PayerExpiry)?>(new CommandDefinition($"""
            SELECT TOP (1) r.RelationshipKey, r.ResidentProfileKey, r.PublicId, r.RelationshipCode, p.PropertyName, ra.PropertyKey, {FamilyGuarantySql.EndDate} AS GuarantyEnd, {FamilyPayerSql.ExpiryDate} AS PayerExpiry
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
        var notices = (await c.QueryAsync<FamilyNoticeRow>(new CommandDefinition("""
            SELECT PublicId, KindCode, Title, Body, PostedUtc, EndsUtc FROM app.FamilyPropertyNotice
            WHERE PropertyKey = @propertyKey AND PostedUtc <= @nowUtc AND (EndsUtc IS NULL OR EndsUtc > @nowUtc)
            ORDER BY CASE KindCode WHEN N'EMERGENCY' THEN 0 ELSE 1 END, PostedUtc DESC, FamilyPropertyNoticeKey
            """, new { propertyKey = x.PropertyKey, nowUtc }, cancellationToken: ct))).ToList();
        var checklist = (await c.QueryAsync<FamilyChecklistRow>(new CommandDefinition("""
            SELECT ItemCode, StatusCode, DoneAtUtc FROM app.FamilyChecklistItem
            WHERE ResidentProfileKey = @profile AND RelationshipCode = @code ORDER BY CASE StatusCode WHEN N'OPEN' THEN 0 ELSE 1 END, FamilyChecklistItemKey
            """, new { profile = x.Profile, code = x.Code }, cancellationToken: ct))).ToList();
        var prefs = (await c.QueryAsync<(string CategoryCode, bool IsEnabled)>(new CommandDefinition(
            "SELECT CategoryCode, IsEnabled FROM app.FamilyNotificationPref WHERE RelationshipKey = @rel", new { rel = x.Key }, cancellationToken: ct)))
            .ToDictionary(p => p.CategoryCode, p => p.IsEnabled);
        return new FamilyMoveInRows(new FamilyRelationshipRow { PublicId = x.PublicId, RelationshipCode = x.Code, PropertyName = x.Property, GuarantyEndDate = x.GuarantyEnd, PayerExpiryDate = x.PayerExpiry }, notices, checklist, prefs);
    }

    public async Task<bool> CompleteAsync(long userKey, Guid relationshipId, string itemCode, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var changed = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE i SET StatusCode = N'DONE', DoneAtUtc = @nowUtc, DoneByUserKey = @userKey
            FROM app.FamilyChecklistItem i
            JOIN app.Relationship r ON r.ResidentProfileKey = i.ResidentProfileKey AND r.RelationshipCode = i.RelationshipCode AND r.AppUserKey = @userKey AND r.ProductCode = N'family'
                 AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc) AND r.PublicId = @relationshipId
            WHERE i.ItemCode = @itemCode AND i.StatusCode = N'OPEN'
            """, new { userKey, relationshipId, itemCode, nowUtc }, cancellationToken: ct));
        return changed > 0;
    }

    public async Task<bool> SetPreferenceAsync(long userKey, Guid relationshipId, string category, bool enabled, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rel = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"SELECT r.RelationshipKey {OwnRelationship} AND r.PublicId = @relationshipId",
            new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
        if (rel is null) return false;
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.FamilyNotificationPref SET IsEnabled = @enabled, UpdatedAtUtc = @nowUtc WHERE RelationshipKey = @rel AND CategoryCode = @category;
            IF @@ROWCOUNT = 0 INSERT INTO app.FamilyNotificationPref(RelationshipKey, CategoryCode, IsEnabled, UpdatedAtUtc) VALUES(@rel, @category, @enabled, @nowUtc);
            """, new { rel, category, enabled, nowUtc }, cancellationToken: ct));
        return true;
    }
}
