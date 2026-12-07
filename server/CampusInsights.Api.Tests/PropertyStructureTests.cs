using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class PropertyStructureTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 7);
    private static PropertyStructure.SitePart S(string t, int b) => new(t, b);

    [Fact]
    public void Configuration_follows_the_number_of_sites()
    {
        Assert.Equal("UNKNOWN", PropertyStructure.Configuration([]));
        Assert.Equal("ON_CAMPUS", PropertyStructure.Configuration([S("ON_CAMPUS", 500)]));
        Assert.Equal("MIXED_USE", PropertyStructure.Configuration([S("MIXED_USE", 700)]));
        Assert.Equal("SCATTERED_SITE", PropertyStructure.Configuration([S("OFF_CAMPUS", 400), S("OFF_CAMPUS", 300)]));
    }

    [Fact]
    public void Site_beds_must_add_up_to_capacity()
    {
        Assert.True(PropertyStructure.BedsReconcile([S("OFF_CAMPUS", 400), S("OFF_CAMPUS", 500)], 900));
        Assert.False(PropertyStructure.BedsReconcile([S("OFF_CAMPUS", 400)], 900));
        Assert.False(PropertyStructure.BedsReconcile([], 900));
    }

    [Theory]
    [InlineData("2026-01-01", null, "2026-12-07", true)]
    [InlineData("2026-12-08", null, "2026-12-07", false)]   // not started yet
    [InlineData("2020-01-01", "2026-12-06", "2026-12-07", false)] // ended the day before
    [InlineData("2020-01-01", "2026-12-07", "2026-12-07", true)]  // the end date is inclusive
    public void In_effect_uses_inclusive_dates(string start, string? end, string asOf, bool expected) =>
        Assert.Equal(expected, PropertyStructure.InEffect(DateOnly.Parse(start), end is null ? null : DateOnly.Parse(end), DateOnly.Parse(asOf)));

    [Fact]
    public void A_lifecycle_change_must_move_forward_to_a_different_state()
    {
        var cs = new DateOnly(2026, 7, 1);
        Assert.Empty(PropertyStructure.LifecycleProblems("STABILIZED", new DateOnly(2026, 12, 1), "ok", "REPOSITIONING", cs, Today));
        Assert.Contains("stateCode", PropertyStructure.LifecycleProblems("MOON", new DateOnly(2026, 12, 1), null, "REPOSITIONING", cs, Today).Keys);
        Assert.Contains("stateCode", PropertyStructure.LifecycleProblems("REPOSITIONING", new DateOnly(2026, 12, 1), null, "REPOSITIONING", cs, Today).Keys);
        Assert.Contains("effectiveDate", PropertyStructure.LifecycleProblems("STABILIZED", cs, null, "REPOSITIONING", cs, Today).Keys);          // same day as the open state
        Assert.Contains("effectiveDate", PropertyStructure.LifecycleProblems("STABILIZED", null, null, "REPOSITIONING", cs, Today).Keys);
        Assert.Contains("effectiveDate", PropertyStructure.LifecycleProblems("STABILIZED", Today.AddDays(366), null, "REPOSITIONING", cs, Today).Keys);
        Assert.Empty(PropertyStructure.LifecycleProblems("STABILIZED", Today.AddDays(365), null, "REPOSITIONING", cs, Today));
    }

    [Theory]
    [InlineData("OCC-005", 94, "2026-27", true)]
    [InlineData("OCC-005", 101, "2026-27", false)]
    [InlineData("OCC-005", -1, "2026-27", false)]
    [InlineData("XXX-001", 50, "2026-27", false)]
    [InlineData("FIN-003", 2500000, "2026-27", true)]
    [InlineData("OCC-006", 90, " ", false)]
    public void Targets_are_checked_against_the_measure(string metric, double value, string year, bool ok) =>
        Assert.Equal(ok, PropertyStructure.TargetProblems(metric, (decimal)value, year).Count == 0);

    [Fact]
    public void Confidential_legal_entities_show_only_to_investor_or_legal_readers()
    {
        Assert.True(PropertyStructure.LegalEntityVisible(false, new HashSet<string>()));
        Assert.False(PropertyStructure.LegalEntityVisible(true, new HashSet<string> { "PORTFOLIO.READ" }));
        Assert.True(PropertyStructure.LegalEntityVisible(true, new HashSet<string> { "INVESTOR.READ" }));
        Assert.True(PropertyStructure.LegalEntityVisible(true, new HashSet<string> { "LEGAL.READ" }));
    }

    [Fact]
    public void The_proposer_cannot_decide() { Assert.False(PropertyStructure.MayDecideTarget(1, 1)); Assert.True(PropertyStructure.MayDecideTarget(2, 1)); }

    [Fact]
    public void Every_target_metric_is_in_the_registry()
    {
        foreach (var m in PropertyStructure.TargetMetrics) Assert.Contains(m.Code, CampusInsights.Api.Metrics.MetricRegistry.All.Select(x => x.Code));
    }

    private sealed class Clock : IClock { public DateTime UtcNow => Now; }
    private sealed class Audit : IAuditLog
    {
        public List<string> Types { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Types.Add(eventType); return Task.CompletedTask; }
    }
    private sealed class Store : IPropertyStructureStore
    {
        public StructureResult Lifecycle { get; set; } = StructureResult.Ok;
        public StructureResult Decide { get; set; } = StructureResult.Ok;
        public bool Missing { get; set; }
        public StructureRows Rows { get; } = new(new StructureHeadRow { PropertyCode = "C-003", PropertyName = "Riverbend", BedCapacity = 900 },
            [new LifecycleRow { StateCode = "STABILIZED", EffectiveStartDate = new DateTime(2018, 1, 1), RecordedBySubject = "x" }, new LifecycleRow { StateCode = "LEASE_UP", EffectiveStartDate = new DateTime(2014, 8, 1), EffectiveEndDate = new DateTime(2017, 12, 31), RecordedBySubject = "x" }],
            [new PartyRow { RoleCode = "LEGAL_ENTITY", Name = "Secret LLC", IsConfidential = true, OwnershipPercent = 1m, EffectiveStartDate = new DateTime(2010, 1, 1) }, new PartyRow { RoleCode = "MANAGER", Name = "Mgmt", EffectiveStartDate = new DateTime(2010, 1, 1) },
             new PartyRow { RoleCode = "MANAGER", Name = "Old Mgmt", EffectiveStartDate = new DateTime(2005, 1, 1), EffectiveEndDate = new DateTime(2009, 12, 31) }],
            [new SiteRow { SiteName = "A", SiteTypeCode = "OFF_CAMPUS", BedCount = 600 }, new SiteRow { SiteName = "B", SiteTypeCode = "OFF_CAMPUS", BedCount = 300 }],
            [new TargetRow { TargetId = Guid.NewGuid(), AcademicYearCode = "2026-27", MetricCode = "OCC-005", TargetValue = 94, StatusCode = "PROPOSED", ProposedByName = "P", ProposedAtUtc = Now, ProposerKey = 1 }],
            [new ContactRow { ContactRoleCode = "PROPERTY_MANAGER", ContactName = "n", EmailAddress = "e@campusinsights.local" }],
            [new DocumentRow { DocumentTypeCode = "INSURANCE", Title = "t", ReferenceCode = "r", DocumentDate = new DateTime(2025, 1, 1), ValidToDate = new DateTime(2026, 1, 1) }]);
        public Task<StructureRows?> StructureAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct) => Task.FromResult<StructureRows?>(Missing ? null : Rows);
        public Task<StructureResult> RecordLifecycleAsync(long userKey, DateTime now, Guid propertyId, string state, DateOnly date, string? note, string actorSubject, CancellationToken ct) => Task.FromResult(Lifecycle);
        public Task<(StructureResult Result, Guid? Id)> ProposeTargetAsync(long userKey, DateTime now, Guid propertyId, string yearCode, string metricCode, decimal value, CancellationToken ct) => Task.FromResult((StructureResult.Ok, (Guid?)Guid.NewGuid()));
        public Task<StructureResult> DecideTargetAsync(long userKey, DateTime now, Guid propertyId, Guid targetId, bool approve, string? note, CancellationToken ct) => Task.FromResult(Decide);
    }

    private static (PropertyStructureService Svc, Store Store, Audit Audit) Make() { var s = new Store(); var a = new Audit(); return (new PropertyStructureService(s, a, new Clock()), s, a); }
    private static UserRecord User(long id = 2) => new() { Id = id, PublicId = Guid.NewGuid(), ExternalSubject = $"u{id}", DisplayName = $"U{id}" };
    private static readonly IReadOnlySet<string> Plain = new HashSet<string> { "PORTFOLIO.READ" };
    private static readonly IReadOnlySet<string> Publisher = new HashSet<string> { "PORTFOLIO.READ", "FORECAST.PUBLISH" };

    [Fact]
    public async Task Structure_reads_as_of_a_date_and_hides_a_confidential_entity()
    {
        var (svc, _, _) = Make();
        var now = await svc.StructureAsync(User(), Plain, Guid.NewGuid(), null, CancellationToken.None);
        Assert.Equal("STABILIZED", now.CurrentLifecycleState);
        Assert.Equal("SCATTERED_SITE", now.ConfigurationCode);
        Assert.True(now.SiteBedsReconcile);
        var legal = now.Parties.Single(p => p.RoleCode == "LEGAL_ENTITY");
        Assert.Equal("Restricted", legal.Name);
        Assert.True(legal.NameRestricted);
        Assert.Null(legal.OwnershipPercent);
        Assert.Equal("Mgmt", now.Parties.Single(p => p.RoleCode == "MANAGER" && p.InEffect).Name);
        Assert.True(now.Documents[0].Expired);

        var then = await svc.StructureAsync(User(), Plain, Guid.NewGuid(), new DateOnly(2016, 6, 1), CancellationToken.None);
        Assert.Equal("LEASE_UP", then.CurrentLifecycleState);
        Assert.Equal("Old Mgmt", (await svc.StructureAsync(User(), Plain, Guid.NewGuid(), new DateOnly(2008, 1, 1), CancellationToken.None)).Parties.Single(p => p.InEffect).Name);
        var investor = await svc.StructureAsync(User(), new HashSet<string> { "INVESTOR.READ" }, Guid.NewGuid(), null, CancellationToken.None);
        Assert.Equal("Secret LLC", investor.Parties.Single(p => p.RoleCode == "LEGAL_ENTITY").Name);
    }

    [Fact]
    public async Task An_out_of_scope_property_is_not_found()
    {
        var (svc, store, _) = Make();
        store.Missing = true;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.StructureAsync(User(), Plain, Guid.NewGuid(), null, CancellationToken.None));
        Assert.Equal(404, ex.Status);
    }

    [Fact]
    public async Task A_lifecycle_change_is_validated_and_audited()
    {
        var (svc, store, audit) = Make();
        await Assert.ThrowsAsync<ApiException>(() => svc.RecordLifecycleAsync(User(), Plain, Guid.NewGuid(), new LifecycleChangeRequest("STABILIZED", Today, null), CancellationToken.None)); // same state
        await svc.RecordLifecycleAsync(User(), Plain, Guid.NewGuid(), new LifecycleChangeRequest("repositioning", Today, "Renovation"), CancellationToken.None);
        Assert.Contains("PROPERTY_LIFECYCLE_CHANGED", audit.Types);
        store.Lifecycle = StructureResult.Conflict;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.RecordLifecycleAsync(User(), Plain, Guid.NewGuid(), new LifecycleChangeRequest("REPOSITIONING", Today, null), CancellationToken.None));
        Assert.Equal(409, ex.Status);
    }

    [Fact]
    public async Task Targets_are_proposed_checked_and_decided_by_someone_else()
    {
        var (svc, store, audit) = Make();
        await Assert.ThrowsAsync<ApiException>(() => svc.ProposeTargetAsync(User(), Plain, Guid.NewGuid(), new TargetProposalRequest("2026-27", "OCC-005", 150), CancellationToken.None));
        await svc.ProposeTargetAsync(User(), Plain, Guid.NewGuid(), new TargetProposalRequest("2026-27", "occ-005", 93), CancellationToken.None);
        Assert.Contains("PROPERTY_TARGET_PROPOSED", audit.Types);

        Assert.True((await svc.StructureAsync(User(2), Publisher, Guid.NewGuid(), null, CancellationToken.None)).Targets[0].CanDecide);
        Assert.False((await svc.StructureAsync(User(1), Publisher, Guid.NewGuid(), null, CancellationToken.None)).Targets[0].CanDecide); // the proposer
        Assert.False((await svc.StructureAsync(User(2), Plain, Guid.NewGuid(), null, CancellationToken.None)).Targets[0].CanDecide);     // no publish permission

        await svc.DecideTargetAsync(User(2), Publisher, Guid.NewGuid(), Guid.NewGuid(), true, null, CancellationToken.None);
        Assert.Contains("PROPERTY_TARGET_APPROVED", audit.Types);
        store.Decide = StructureResult.SelfDecision;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.DecideTargetAsync(User(1), Publisher, Guid.NewGuid(), Guid.NewGuid(), false, null, CancellationToken.None));
        Assert.Equal(403, ex.Status);
    }
}
