using System.Text.Json.Nodes;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Permissions by role, as the seed grants them (only the roles the tests use).</summary>
public sealed class FakeIdentityStore(InMemoryUserStore users) : IIdentityStore
{
    private static readonly Dictionary<string, string[]> PermissionsByRole = new()
    {
        ["ANALYST"] = ["ACTIONS.WRITE", "LEASING.READ", "OPERATIONS.READ", "PORTFOLIO.READ", "REPORTS.EXPORT"],
        ["COO"] = ["ACTIONS.WRITE", "LEASING.READ", "OPERATIONS.READ", "PORTFOLIO.READ", "REPORTS.EXPORT"],
        ["CFO"] = ["FINANCE.READ", "PORTFOLIO.READ"],
        ["DATA_ADMIN"] = ["ADMIN.ACCESS", "ADMIN.DATA"],
    };

    private readonly Dictionary<(long, string), JsonObject> _layouts = [];
    private readonly Dictionary<long, JsonObject> _prefs = [];

    public async Task<string[]> PermissionsAsync(long userKey, DateTime now, CancellationToken ct)
    {
        var roles = await users.RolesAsync(userKey, now, ct);
        return roles.SelectMany(r => PermissionsByRole.GetValueOrDefault(r) ?? []).Distinct().Order().ToArray();
    }

    public async Task<IReadOnlyList<RoleSummary>> RolesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        var roles = await users.RolesAsync(userKey, now, ct);
        return roles.Select((r, i) => new RoleSummary(Guid.NewGuid(), r, r, "P00", i == 0)).ToList();
    }

    public Task<IReadOnlyList<ScopeGrantSummary>> ScopesAsync(long userKey, DateTime now, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<ScopeGrantSummary>>([new ScopeGrantSummary("REGION", FakeReferenceStore.EastRegion, "East", "ALLOW")]);

    public Task<JsonObject> PreferencesAsync(long userKey, CancellationToken ct)
        => Task.FromResult(_prefs.TryGetValue(userKey, out var p) ? (JsonObject)p.DeepClone() : new JsonObject());

    public Task SavePreferencesAsync(long userKey, JsonObject preferences, CancellationToken ct)
    {
        _prefs[userKey] = (JsonObject)preferences.DeepClone();
        return Task.CompletedTask;
    }

    public Task<JsonObject?> DashboardLayoutAsync(long userKey, string personaCode, string layoutCode, CancellationToken ct)
        => Task.FromResult(_layouts.TryGetValue((userKey, personaCode + "/" + layoutCode), out var l) ? (JsonObject?)l.DeepClone() : null);

    public Task SaveDashboardLayoutAsync(long userKey, string personaCode, string layoutCode, JsonObject layout, CancellationToken ct)
    {
        _layouts[(userKey, personaCode + "/" + layoutCode)] = (JsonObject)layout.DeepClone();
        return Task.CompletedTask;
    }
}

/// <summary>Three properties; the analyst (user key 100) may see all, the COO (101) only Harborstone. Stands in for app.fnAllowedProperty so endpoint behaviour can be tested without SQL Server.</summary>
public sealed class FakeReferenceStore : IReferenceStore
{
    public static readonly Guid EastRegion = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    public static readonly Guid Harborstone = Guid.Parse("b0000000-0000-0000-0000-000000000001");
    public static readonly Guid Lakeview = Guid.Parse("b0000000-0000-0000-0000-000000000002");
    public static readonly Guid Cedarridge = Guid.Parse("b0000000-0000-0000-0000-000000000003");

    private static PropertySummary P(Guid id, string code, string name, int beds) =>
        new(id, code, name, EastRegion, "East", Guid.NewGuid(), "Market", Guid.NewGuid(), "Campus", "STUDENT_HOUSING", "GARDEN", "STABILISED", beds, beds, "USD");

    private static readonly PropertySummary[] All = [P(Harborstone, "E-001", "Harborstone", 600), P(Lakeview, "E-002", "Lakeview", 700), P(Cedarridge, "E-003", "Cedarridge", 800)];

    private static IEnumerable<PropertySummary> Visible(long userKey) => userKey == 101 ? All.Where(p => p.PropertyId == Harborstone) : userKey == 100 ? All : [];

    public Task<IReadOnlyList<Region>> RegionsAsync(long userKey, DateTime now, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<Region>>(Visible(userKey).Any() ? [new Region(EastRegion, "EAST", "East", Visible(userKey).Count(), Visible(userKey).Sum(p => p.BedCapacity))] : []);
    public Task<IReadOnlyList<Market>> MarketsAsync(long userKey, DateTime now, Guid? regionId, CancellationToken ct) => Task.FromResult<IReadOnlyList<Market>>([]);
    public Task<IReadOnlyList<University>> UniversitiesAsync(long userKey, DateTime now, CancellationToken ct) => Task.FromResult<IReadOnlyList<University>>([]);
    public Task<IReadOnlyList<Campus>> CampusesAsync(long userKey, DateTime now, Guid? marketId, CancellationToken ct) => Task.FromResult<IReadOnlyList<Campus>>([]);

    public Task<(IReadOnlyList<PropertySummary> Items, int Total)> PropertiesAsync(long userKey, DateTime now, PropertyQuery q, CancellationToken ct)
    {
        var all = Visible(userKey).OrderBy(p => p.PropertyName).ToList();
        return Task.FromResult<(IReadOnlyList<PropertySummary>, int)>((all.Skip(q.Skip).Take(q.Take).ToList(), all.Count));
    }

    public Task<PropertyDetail?> PropertyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct)
    {
        var p = Visible(userKey).FirstOrDefault(x => x.PropertyId == propertyId);
        return Task.FromResult(p is null ? null : new PropertyDetail(p, "America/Chicago", null, null, [], [], new DataFreshness("CURRENT")));
    }

    public Task<InventorySummary?> InventoryAsync(long userKey, DateTime now, Guid propertyId, DateOnly? asOf, CancellationToken ct)
    {
        var p = Visible(userKey).FirstOrDefault(x => x.PropertyId == propertyId);
        return Task.FromResult(p is null ? null : new InventorySummary(p.PropertyId, asOf ?? new DateOnly(2026, 11, 30), p.BedCapacity, p.BedCapacity, 0, 500, 550, 50, 10, 83.33m, 91.67m));
    }

    public Task<IReadOnlyList<AcademicYear>> AcademicYearsAsync(long userKey, DateTime now, CancellationToken ct) => Task.FromResult<IReadOnlyList<AcademicYear>>([]);
    public Task<IReadOnlyList<AcademicTerm>> AcademicTermsAsync(long userKey, DateTime now, Guid? academicYearId, Guid? campusId, CancellationToken ct) => Task.FromResult<IReadOnlyList<AcademicTerm>>([]);

    public Task<IReadOnlyList<MetricDefinition>> MetricDefinitionsAsync(string? domainCode, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<MetricDefinition>>(MetricRegistry.All
            .Select(m => new MetricDefinition(m.Code, m.Name, m.DomainCode, m.Definition, m.Formula, m.UnitCode, m.AggregationRule, m.OwnerRoleCode, m.CertificationStatusCode, m.Version)).ToList());

    public async Task<MetricDefinition?> MetricDefinitionAsync(string metricCode, CancellationToken ct)
        => (await MetricDefinitionsAsync(null, ct)).FirstOrDefault(m => m.MetricCode == metricCode);

    public Task<DataFreshness> FreshnessAsync(string datasetCode, CancellationToken ct) => Task.FromResult(new DataFreshness("CURRENT"));
}
