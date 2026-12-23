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
        // The last seven are test-only, so one account can run the tools that need them.
        ["ANALYST"] = ["DATASCOPE.USE", "ACTIONS.WRITE", "AI.USE", "FINANCE.READ", "FORECAST.MANAGE", "LEASING.READ", "MYCROFT.READ", "OPERATIONS.READ", "PORTFOLIO.READ", "REPORTS.EXPORT", "SCREENING.READ",
            "ACCOMMODATION.READ", "CONDUCT.READ", "PLAN.WORK", "RISK.READ", "CONTROLS.READ", "SEASON.PLAY", "AUTOMATION.MANAGE"],
        ["COO"] = ["DATASCOPE.USE", "ACTIONS.WRITE", "DEALS.READ", "LEASING.READ", "MYCROFT.READ", "OPERATIONS.READ", "PORTFOLIO.READ", "REPORTS.EXPORT"],
        ["CFO"] = ["DATASCOPE.USE", "COLLECTIONS.WORK", "FINANCE.READ", "FORECAST.PUBLISH", "PORTFOLIO.READ"],
        ["DATA_ADMIN"] = ["ADMIN.ACCESS", "ADMIN.DATA", "ADMIN.DEMO", "MYCROFT.ADMIN", "MYCROFT.SIMULATE"],
        ["FACILITIES"] = ["DATASCOPE.USE", "ACTIONS.WRITE", "MYCROFT.READ", "OPERATIONS.READ", "PORTFOLIO.READ"],
        ["MARKETING"] = ["DATASCOPE.USE", "LEASING.READ", "PORTFOLIO.READ", "REPORTS.EXPORT"],
        ["ASSET_MANAGER"] = ["DATASCOPE.USE", "ACTIONS.WRITE", "DEALS.READ", "DEALS.WORK", "FINANCE.READ", "INVESTOR.READ", "LEASING.READ", "OPERATIONS.READ", "PARTNER.READ", "PORTFOLIO.READ", "REPORTS.EXPORT"],
        ["DEVELOPMENT"] = ["DATASCOPE.USE", "ACTIONS.WRITE", "DEALS.READ", "DEALS.WORK", "FINANCE.READ", "OPERATIONS.READ", "PORTFOLIO.READ", "REPORTS.EXPORT"],
        ["UNIVERSITY_PARTNERSHIP"] = ["ACTIONS.WRITE", "PARTNER.READ", "PORTFOLIO.READ", "REPORTS.EXPORT"],
        ["LEGAL_RISK"] = ["DATASCOPE.USE", "INVESTOR.READ", "LEGAL.READ", "PARTNER.READ", "REPORTS.APPROVE"],
        ["INVESTOR_REPORTING"] = ["INVESTOR.READ", "REPORTS.EXPORT"],
        // Test-only: the seeded roles keep the outside-audience grants apart from dashboard access, so no seeded role can author an investor report; this one can.
        ["RESIDENT"] = ["LIVING.USE"],
        // The Campus apps (CE4): one permission each, in the role of the same audience.
        ["FAMILY_MEMBER"] = ["FAMILY.USE"],
        ["CREW_MEMBER"] = ["CREW.USE"],
        ["PROSPECT"] = ["LEASING.USE"],
        ["LSG_TEAM"] = ["LEASINGTEAM.USE"],
        ["LVG_ROOMMATE"] = ["HOUSEHOLD.USE"],
        ["LVG_TEAM"] = ["LIVINGTEAM.USE"],
        ["LVG_DESK"] = ["LIVINGTEAM.USE", "LIVINGDESK.USE"],
        ["LVG_ASSIST"] = ["LIVINGTEAM.USE", "LIVINGASSIST.USE"],
        ["LVG_MANAGE"] = ["LIVINGTEAM.USE", "LIVINGMANAGE.USE"],
        ["LSG_CONSULTANT"] = ["LEASINGTEAM.USE", "LEASINGTEAM.LEADS"],
        ["LSG_TOUR_COORDINATOR"] = ["LEASINGTEAM.USE", "LEASINGTEAM.TOURS"],
        ["LSG_MANAGER"] = ["LEASINGTEAM.USE", "LEASINGTEAM.MANAGE"],
        ["LSG_MARKETING"] = ["LEASINGTEAM.USE", "LEASINGTEAM.MARKETING"],
        ["CONNECT_PARTNER"] = ["CONNECT.USE"],
        // Test-only: the staff side of Campus Living (the seed grants these to property, regional and executive roles). One can send, one only read.
        ["COMMS_SENDER"] = ["PORTFOLIO.READ", "RESIDENTCOMMS.READ", "RESIDENTCOMMS.SEND"],
        ["COMMS_READER"] = ["PORTFOLIO.READ", "RESIDENTCOMMS.READ"],
        ["OWNER_REPORTER"] = ["FINANCE.READ", "INVESTOR.READ", "PORTFOLIO.READ", "REPORTS.EXPORT"],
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

/// <summary>
/// The analytic stores over the fixture rows. The analyst (user key 100) sees every fixture property; the COO (101) only the strong one; anyone else nothing. It applies the
/// same property filter the real stores apply after the scope join, so endpoint behaviour (including the 404 for an out-of-scope property) is tested without SQL Server.
/// </summary>
public sealed class FakeAnalyticsStore : IOccupancyStore, ILeasingStore
{
    private static bool Visible(long userKey, Guid property, OccupancyFilter f) =>
        (userKey == 100 || (userKey == 101 && property == KpiFixtures.S)) && (f.PropertyId is null || f.PropertyId == property);

    public Task<IReadOnlyList<OccupancyInventoryRow>> InventoryAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter f, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<OccupancyInventoryRow>>(KpiFixtures.InventoryRows.Where(r => Visible(userKey, r.PropertyId, f)).ToList());

    public Task<IReadOnlyList<PreleasingRow>> PreleasingAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter f, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<PreleasingRow>>(KpiFixtures.PreleasingRows.Where(r => Visible(userKey, r.PropertyId, f)).ToList());

    public Task<OccupancyTrendSet> TrendAsync(long userKey, DateTime now, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        var rows = KpiFixtures.TrendRows.Where(r => Visible(userKey, r.PropertyId, f) && r.SnapshotDate >= from && r.SnapshotDate <= to).ToList();
        return Task.FromResult(new OccupancyTrendSet(new[] { KpiFixtures.S, KpiFixtures.A }.Count(p => Visible(userKey, p, f)), rows));
    }

    public Task<AcademicYearRef?> ResolveYearAsync(Guid? academicYearId, string termTypeCode, DateOnly asOf, CancellationToken ct)
        => Task.FromResult(termTypeCode == "FALL" && (academicYearId is null || academicYearId == KpiFixtures.LeaseAcademicYear) ? KpiFixtures.Year : null);

    public Task<IReadOnlyList<LeasingPaceRow>> PaceAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter f, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<LeasingPaceRow>>(KpiFixtures.LeasePaceRows.Where(r => Visible(userKey, r.PropertyId, f)).ToList());

    public Task<PaceCurveData> PaceCurveAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter f, CancellationToken ct)
        => Task.FromResult(new PaceCurveData(KpiFixtures.PaceCurve.Current.Where(r => Visible(userKey, r.PropertyId, f)).ToList(), KpiFixtures.PaceCurve.Prior.Where(r => Visible(userKey, r.PropertyId, f)).ToList()));

    public Task<IReadOnlyList<FunnelRow>> FunnelAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<FunnelRow>>(KpiFixtures.FunnelRows.Where(r => Visible(userKey, r.PropertyId, f)).ToList());

    public Task<IReadOnlyList<LeaseSigningRow>> SigningsAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter f, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LeaseSigningRow>>([]);

    public Task<IReadOnlyList<StageAgingRow>> StageAgingAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<StageAgingRow>>(Visible(userKey, KpiFixtures.S, f) ? KpiFixtures.StageRows : []);

    public Task<IReadOnlyList<CancellationRow>> CancellationsAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, DateOnly executedFrom, DateOnly executedTo,
        OccupancyFilter f, CancellationToken ct)
        => Task.FromResult<IReadOnlyList<CancellationRow>>(KpiFixtures.CancellationRows.Where(r => Visible(userKey, r.PropertyId, f)).ToList());

    public Task<int> PropertiesInScopeAsync(long userKey, DateTime now, OccupancyFilter f, CancellationToken ct)
        => Task.FromResult(new[] { KpiFixtures.S, KpiFixtures.A, KpiFixtures.W, KpiFixtures.Z, KpiFixtures.N }.Count(p => Visible(userKey, p, f)));
}


/// <summary>Keeps assistant usage in memory so the tests never need a database.</summary>
public sealed class InMemoryAiUsageStore : CampusInsights.Api.Services.Ai.IAiUsageStore
{
    private readonly List<(DateTime At, CampusInsights.Api.Services.Ai.AiUsageEntry Entry)> rows = [];

    public Task<CampusInsights.Api.Domain.AiUsageTotals> TotalsAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        lock (rows)
        {
            var today = rows.Where(r => r.At >= nowUtc.Date).ToList();
            return Task.FromResult(new CampusInsights.Api.Domain.AiUsageTotals(
                today.Where(r => r.Entry.UserKey == userKey).Sum(r => r.Entry.InputTokens + r.Entry.OutputTokens),
                today.Count(r => r.Entry.UserKey == userKey && r.At >= nowUtc.AddHours(-1)),
                today.Sum(r => r.Entry.InputTokens + r.Entry.OutputTokens)));
        }
    }

    public Task RecordAsync(CampusInsights.Api.Services.Ai.AiUsageEntry entry, CancellationToken ct)
    {
        lock (rows) rows.Add((DateTime.UtcNow, entry));
        return Task.CompletedTask;
    }

    public Task<CampusInsights.Api.Services.Ai.AiUsageSummary> SummaryAsync(DateTime sinceUtc, CancellationToken ct)
    {
        lock (rows)
        {
            var r = rows.Where(x => x.At >= sinceUtc).Select(x => x.Entry).ToList();
            return Task.FromResult(new CampusInsights.Api.Services.Ai.AiUsageSummary(r.Count, r.Sum(x => x.InputTokens), r.Sum(x => x.OutputTokens), r.Count(x => x.Outcome == "REFUSED"),
                r.Count(x => x.Outcome == "FALLBACK"), r.Select(x => x.UserKey).Distinct().Count()));
        }
    }
}
