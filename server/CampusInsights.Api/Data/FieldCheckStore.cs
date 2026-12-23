using Dapper;

namespace CampusInsights.Api.Data;

public sealed class FieldCheckRow
{
    public Guid PublicId { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string UnitCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public DateOnly BusinessDate { get; set; }
    public string ByName { get; set; } = "";
}

public sealed class FieldCheckItemRow
{
    public Guid CheckId { get; set; }
    public string ItemCode { get; set; } = "";
    public string ConditionCode { get; set; } = "";
}

public sealed record FieldCheckRows(IReadOnlyList<FieldCheckRow> Checks, IReadOnlyList<FieldCheckItemRow> Items);

public interface IFieldCheckStore
{
    Task<IReadOnlyList<string>> UnitsAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct);
    /// <summary>The newest checks at properties the person may see, up to the as-of date.</summary>
    Task<FieldCheckRows> RecentAsync(long userKey, DateTime now, DateOnly asOf, Guid? propertyId, int max, CancellationToken ct);
    /// <summary>Null when the unit is not one of a property the person may see.</summary>
    Task<Guid?> InsertAsync(long userKey, DateTime now, DateOnly asOf, Guid propertyId, string unitCode, string kind, IReadOnlyList<(string Item, string Condition)> answers, CancellationToken ct);
}

public sealed class DapperFieldCheckStore(IDbConnectionFactory db) : IFieldCheckStore
{
    public async Task<IReadOnlyList<string>> UnitsAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<string>(new CommandDefinition("""
            SELECT u.UnitCode FROM dw.DimUnit u JOIN dw.DimProperty p ON p.PropertyKey = u.PropertyKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey
            WHERE p.PublicId = @propertyId AND u.UnitStatusCode <> N'RETIRED' ORDER BY u.UnitCode
            """, new { userKey, now, propertyId }, cancellationToken: ct))).ToList();
    }

    public async Task<FieldCheckRows> RecentAsync(long userKey, DateTime now, DateOnly asOf, Guid? propertyId, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var reader = await c.QueryMultipleAsync(new CommandDefinition("""
            DECLARE @recent TABLE(FieldCheckKey BIGINT PRIMARY KEY);
            INSERT INTO @recent
            SELECT TOP (@max) f.FieldCheckKey FROM app.FieldCheck f
            JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = f.PropertyKey
            WHERE f.BusinessDate <= @asOf AND (@propertyId IS NULL OR p.PublicId = @propertyId)
            ORDER BY f.BusinessDate DESC, f.FieldCheckKey DESC;

            SELECT f.PublicId, p.PublicId AS PropertyId, p.PropertyName, u.UnitCode, f.KindCode, f.BusinessDate, a.DisplayName AS ByName
            FROM @recent r JOIN app.FieldCheck f ON f.FieldCheckKey = r.FieldCheckKey
            JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey JOIN dw.DimUnit u ON u.UnitKey = f.UnitKey
            JOIN app.AppUser a ON a.AppUserKey = f.ByUserKey
            ORDER BY f.BusinessDate DESC, f.FieldCheckKey DESC;

            SELECT f.PublicId AS CheckId, i.ItemCode, i.ConditionCode
            FROM @recent r JOIN app.FieldCheck f ON f.FieldCheckKey = r.FieldCheckKey JOIN app.FieldCheckItem i ON i.FieldCheckKey = f.FieldCheckKey;
            """, new { userKey, now, asOf, propertyId, max }, cancellationToken: ct));
        var checks = (await reader.ReadAsync<FieldCheckRow>()).ToList();
        return new FieldCheckRows(checks, (await reader.ReadAsync<FieldCheckItemRow>()).ToList());
    }

    public async Task<Guid?> InsertAsync(long userKey, DateTime now, DateOnly asOf, Guid propertyId, string unitCode, string kind, IReadOnlyList<(string Item, string Condition)> answers, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<(long Key, Guid Id)?>(new CommandDefinition("""
            INSERT INTO app.FieldCheck(PropertyKey, UnitKey, KindCode, ByUserKey, BusinessDate, CreatedAtUtc)
            OUTPUT INSERTED.FieldCheckKey AS [Key], INSERTED.PublicId AS Id
            SELECT u.PropertyKey, u.UnitKey, @kind, @userKey, @asOf, @now
            FROM dw.DimUnit u JOIN dw.DimProperty p ON p.PropertyKey = u.PropertyKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey
            WHERE p.PublicId = @propertyId AND u.UnitCode = @unitCode AND u.UnitStatusCode <> N'RETIRED'
            """, new { userKey, now, asOf, propertyId, unitCode, kind }, tx, cancellationToken: ct));
        if (key is not { } created) return null;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.FieldCheckItem(FieldCheckKey, ItemCode, ConditionCode) VALUES(@key, @item, @condition)",
            answers.Select(a => new { key = created.Key, item = a.Item, condition = a.Condition }), tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return created.Id;
    }
}
