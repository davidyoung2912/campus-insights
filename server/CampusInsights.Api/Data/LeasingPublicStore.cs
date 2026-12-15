using CampusInsights.Api.Contracts;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record LeasingPropertyRow(Guid PublicId, long PropertyKey, string Name, string CampusName, string UniversityName, string MarketName, string PropertyType, string Headline, string Summary, string? WalkNote, DateTime? OpenedDate);
public sealed record LeasingAmenityRow(long PropertyKey, string AmenityCode);
public sealed record LeasingFloorPlanRow(long PropertyKey, string Code, string Name, int Bedrooms, decimal Bathrooms, int Beds);
public sealed record NewLeasingLead(long PropertyKey, string GivenName, string Email, string? Phone, string FollowUp, string? Term, string ConsentVersion, DateTime NowUtc);
public sealed record LeasingPropertyRef(long Key, string Name);
public sealed record ExistingLead(Guid PublicId, long Key);
public sealed record LeadInsert(Guid PublicId, bool Duplicate, bool Capped);

public interface ILeasingPublicStore
{
    /// <summary>Published listings of active properties. Read-only.</summary>
    Task<(IReadOnlyList<LeasingPropertyRow> Properties, IReadOnlyList<LeasingAmenityRow> Amenities, IReadOnlyList<LeasingFloorPlanRow> Plans)> ListAsync(Guid? propertyId, CancellationToken ct);
    /// <summary>Resolves a public id to the property key and name, only for a published listing of an active property.</summary>
    Task<LeasingPropertyRef?> FindPropertyAsync(Guid propertyId, CancellationToken ct);
    /// <summary>Applies the duplicate and daily-cap rules and inserts the lead in one transaction, so two quick submissions cannot both pass.</summary>
    Task<LeadInsert> AddLeadAsync(NewLeasingLead lead, int duplicateDays, int dailyCap, CancellationToken ct);
}

public sealed class DapperLeasingPublicStore(IDbConnectionFactory db) : ILeasingPublicStore
{
    public async Task<(IReadOnlyList<LeasingPropertyRow>, IReadOnlyList<LeasingAmenityRow>, IReadOnlyList<LeasingFloorPlanRow>)> ListAsync(Guid? propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var p = new { propertyId };
        var props = (await c.QueryAsync<LeasingPropertyRow>(new CommandDefinition("""
            SELECT p.PublicId, p.PropertyKey, p.PropertyName AS Name, ca.CampusName, u.UniversityName, m.MarketName, p.PropertyTypeCode AS PropertyType,
                   l.Headline, l.Summary, l.WalkNote, p.OpenedDate
            FROM dw.DimProperty p
            JOIN app.LeasingListing l ON l.PropertyKey = p.PropertyKey AND l.IsPublished = 1
            JOIN dw.DimCampus ca ON ca.CampusKey = p.PrimaryCampusKey
            JOIN dw.DimUniversity u ON u.UniversityKey = ca.UniversityKey
            JOIN dw.DimMarket m ON m.MarketKey = p.MarketKey
            WHERE p.IsActive = 1 AND (@propertyId IS NULL OR p.PublicId = @propertyId)
            ORDER BY m.MarketName, p.PropertyName
            """, p, cancellationToken: ct))).ToList();
        if (props.Count == 0) return (props, [], []);
        var keys = props.Select(x => x.PropertyKey).ToArray();
        var amenities = (await c.QueryAsync<LeasingAmenityRow>(new CommandDefinition(
            "SELECT PropertyKey, AmenityCode FROM app.LeasingAmenity WHERE PropertyKey IN @keys ORDER BY PropertyKey, AmenityCode", new { keys }, cancellationToken: ct))).ToList();
        var plans = (await c.QueryAsync<LeasingFloorPlanRow>(new CommandDefinition(
            "SELECT PropertyKey, FloorPlanCode AS Code, FloorPlanName AS Name, CAST(BedroomCount AS INT) AS Bedrooms, BathroomCount AS Bathrooms, CAST(BedCapacity AS INT) AS Beds FROM dw.DimFloorPlan WHERE PropertyKey IN @keys ORDER BY PropertyKey, BedroomCount, FloorPlanCode",
            new { keys }, cancellationToken: ct))).ToList();
        return (props, amenities, plans);
    }

    public async Task<LeasingPropertyRef?> FindPropertyAsync(Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<LeasingPropertyRef>(new CommandDefinition("""
            SELECT p.PropertyKey AS [Key], p.PropertyName AS Name FROM dw.DimProperty p
            JOIN app.LeasingListing l ON l.PropertyKey = p.PropertyKey AND l.IsPublished = 1
            WHERE p.PublicId = @propertyId AND p.IsActive = 1
            """, new { propertyId }, cancellationToken: ct));
        return row;
    }

    public async Task<LeadInsert> AddLeadAsync(NewLeasingLead lead, int duplicateDays, int dailyCap, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var since = lead.NowUtc.AddDays(-duplicateDays);
        var today = lead.NowUtc.AddHours(-24);
        var existing = await c.QuerySingleOrDefaultAsync<ExistingLead>(new CommandDefinition("""
            SELECT TOP (1) PublicId, LeasingLeadKey AS [Key] FROM app.LeasingLead WITH (UPDLOCK, HOLDLOCK)
            WHERE Email = @Email AND PropertyKey = @PropertyKey AND StatusCode <> N'CLOSED' AND CreatedAtUtc >= @since ORDER BY CreatedAtUtc DESC
            """, new { lead.Email, lead.PropertyKey, since }, tx, cancellationToken: ct));
        if (existing is { } e)
        {
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingLead SET RepeatCount = RepeatCount + 1, LastSeenAtUtc = @NowUtc WHERE LeasingLeadKey = @Key", new { lead.NowUtc, e.Key }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return new LeadInsert(e.PublicId, true, false);
        }
        var count = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.LeasingLead WHERE Email = @Email AND CreatedAtUtc >= @today", new { lead.Email, today }, tx, cancellationToken: ct));
        if (count >= dailyCap) { await tx.RollbackAsync(ct); return new LeadInsert(Guid.Empty, false, true); }
        var id = Guid.NewGuid();
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingLead(PublicId, PropertyKey, GivenName, Email, PhoneText, FollowUpCode, MoveInTermCode, ConsentVersion, ConsentAtUtc, CreatedAtUtc, LastSeenAtUtc)
            VALUES (@id, @PropertyKey, @GivenName, @Email, @Phone, @FollowUp, @Term, @ConsentVersion, @NowUtc, @NowUtc, @NowUtc)
            """, new { id, lead.PropertyKey, lead.GivenName, lead.Email, lead.Phone, lead.FollowUp, lead.Term, lead.ConsentVersion, lead.NowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return new LeadInsert(id, false, false);
    }
}
