using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Services;

public sealed record PartnerPropertyRef(Guid PropertyId, string PropertyName);

public interface IPartnerOutcomeStore
{
    /// <summary>The agreement's property, or null when the agreement is outside the caller's grants.</summary>
    Task<PartnerPropertyRef?> PropertyAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct);

    /// <summary>The projects at that property that the caller holds a project grant for. Agreement or property access alone reveals none.</summary>
    Task<IReadOnlyList<PartnerProjectData>> ProjectsAsync(long userKey, DateTime now, DateOnly asOf, Guid propertyId, CancellationToken ct);
}

public sealed class DapperPartnerOutcomeStore(IDbConnectionFactory db) : IPartnerOutcomeStore
{
    public async Task<PartnerPropertyRef?> PropertyAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<PartnerPropertyRef>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyName FROM app.fnAllowedAgreement(@userKey, @now) aa
            JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = aa.PartnershipAgreementKey
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE a.PublicId = @agreementId
            """, new { userKey, now, agreementId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<PartnerProjectData>> ProjectsAsync(long userKey, DateTime now, DateOnly asOf, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PartnerProjectData>(new CommandDefinition("""
            SELECT pr.ProjectCode, pr.ProjectName, x.ProjectStatusCode AS StatusCode, CAST(x.ApprovedBudget AS DECIMAL(19,4)) AS ApprovedBudget,
                   CAST(x.SpentCost AS DECIMAL(19,4)) AS SpentCost, CAST(x.CommittedCost AS DECIMAL(19,4)) AS CommittedCost, CAST(x.CurrencyCode AS NVARCHAR(3)) AS CurrencyCode
            FROM app.fnAllowedProject(@userKey, @now) ap
            JOIN dw.DimProject pr ON pr.ProjectKey = ap.ProjectKey
            JOIN dw.DimProperty p ON p.PropertyKey = pr.PropertyKey
            JOIN sem.fnCapitalProjects(@asOf) x ON x.ProjectKey = pr.ProjectKey
            WHERE p.PublicId = @propertyId ORDER BY pr.ProjectCode
            """, new { userKey, now, asOf, propertyId }, cancellationToken: ct))).ToList();
    }
}

public interface IPartnerOutcomeService
{
    Task<PartnerOutcomesData> OutcomesAsync(UserRecord user, Guid agreementId, bool mayReadFinance, CancellationToken ct);
}

/// <summary>
/// Puts an agreement's results beside its property's capital projects and operating income (P3-005, P3-007). Each part keeps its own access rule: projects need a project
/// grant, income needs FINANCE.READ and the property in scope. Nothing here says the partnership caused either.
/// </summary>
public sealed class PartnerOutcomeService(IPartnerOutcomeStore store, IFinanceService finance, IClock clock) : IPartnerOutcomeService
{
    public const string Basis = "The projects and operating income of the property this agreement covers. They are shown side by side; nothing here says the partnership caused them.";

    public async Task<PartnerOutcomesData> OutcomesAsync(UserRecord user, Guid agreementId, bool mayReadFinance, CancellationToken ct)
    {
        var property = await store.PropertyAsync(user.Id, clock.UtcNow, agreementId, ct) ?? throw ApiException.NotFound();
        var asOf = clock.Today;
        var projects = await store.ProjectsAsync(user.Id, clock.UtcNow, asOf, property.PropertyId, ct);
        PartnerNoiData? noi = null;
        if (mayReadFinance)
        {
            var period = finance.ResolvePeriod(asOf, null, null);
            var r = await finance.FinanceAsync(user.Id, asOf, period, new OccupancyFilter(PropertyId: property.PropertyId), ct);
            if (r.PropertiesWithData > 0) noi = new PartnerNoiData(period.FromMonth, period.ToMonth, r.CurrencyCode, r.NoiVsBudget.Actual, r.NoiVsBudget.Comparison, r.NoiVsBudget.Amount);
        }
        return new PartnerOutcomesData(property.PropertyId, property.PropertyName, projects, noi, Basis);
    }
}
