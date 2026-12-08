using System.Data.Common;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A property the caller may see. Its internal key is used only inside the data layer.</summary>
public sealed class VisibleProperty
{
    public long PropertyKey { get; set; }
    public string PropertyName { get; set; } = "";
    public string? CurrencyCode { get; set; }

    public static Task<VisibleProperty?> FindAsync(DbConnection c, DbTransaction? tx, long userKey, DateTime now, Guid propertyId, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<VisibleProperty?>(new CommandDefinition("""
            SELECT p.PropertyKey, p.PropertyName, cur.CurrencyCode FROM dw.DimProperty p
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey
            LEFT JOIN ref.Currency cur ON cur.CurrencyId = p.CurrencyId
            WHERE p.PublicId = @propertyId
            """, new { userKey, now, propertyId }, tx, cancellationToken: ct));
}
