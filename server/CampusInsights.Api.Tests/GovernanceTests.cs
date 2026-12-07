using System.Text.RegularExpressions;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class GovernanceTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(10, 36, null, false, "CLASS")]
    [InlineData(36, 36, null, false, "CLASS")]      // exactly at the limit is not overdue
    [InlineData(37, 36, null, true, "CLASS")]
    [InlineData(37, 840, 24, true, "DATASET")]      // the dataset's own limit wins over the class
    [InlineData(100, 36, 200, false, "DATASET")]
    public void Freshness_uses_the_dataset_limit_when_there_is_one(int ageHours, int classLimit, int? critical, bool overdue, string source)
    {
        var f = Governance.Freshness(Now.AddHours(-ageHours), Now, classLimit, critical);
        Assert.Equal(overdue, f.IsOverdue);
        Assert.Equal(source, f.LimitSource);
        Assert.Equal(critical ?? classLimit, f.LimitHours);
    }

    [Fact]
    public void A_refresh_in_the_future_has_zero_age()
    {
        Assert.Equal(0, Governance.Freshness(Now.AddHours(5), Now, 36, null).AgeHours);
    }

    [Theory]
    [InlineData(null, "NEVER_REVIEWED")]
    [InlineData("2026-12-01", "OK")]           // due 2027-05-30
    [InlineData("2026-06-20", "DUE_SOON")]     // due 2026-12-17, ten days away
    [InlineData("2026-06-01", "OVERDUE")]      // due 2026-11-28
    public void Review_status_follows_the_cycle(string? last, string status)
    {
        var s = Governance.Review(last is null ? null : DateOnly.Parse(last), 180, new DateOnly(2026, 12, 7));
        Assert.Equal(status, s.StatusCode);
    }

    [Fact]
    public void Review_due_date_is_last_review_plus_the_cycle()
    {
        var s = Governance.Review(new DateOnly(2026, 12, 1), 180, new DateOnly(2026, 12, 7));
        Assert.Equal(new DateOnly(2027, 5, 30), s.NextReviewOn);
        Assert.Equal(174, s.DaysUntilDue);
    }

    private static readonly GlossaryEntry[] Terms =
    [
        new("Physical occupancy", "Beds occupied as a share of rentable beds.", "OCC-005", ["occupancy", "physical occ"]),
        new("Leased occupancy", "Beds leased as a share of rentable beds.", "OCC-004", []),
        new("Stale", "A dataset that did not arrive.", null, ["late data"]),
    ];

    [Fact]
    public void Glossary_search_ranks_exact_synonym_first_and_finds_definitions()
    {
        Assert.Equal("Physical occupancy", Governance.SearchGlossary(Terms, "occupancy")[0].Term);   // exact synonym
        Assert.Equal(2, Governance.SearchGlossary(Terms, "occupancy").Count);                         // leased matches by name
        Assert.Equal("Stale", Assert.Single(Governance.SearchGlossary(Terms, "LATE DATA")).Term);     // synonym, any case
        Assert.Equal("Stale", Assert.Single(Governance.SearchGlossary(Terms, "did not arrive")).Term); // definition
        Assert.Empty(Governance.SearchGlossary(Terms, "zzz"));
        Assert.Equal(3, Governance.SearchGlossary(Terms, "  ").Count);
    }

    [Fact]
    public void Synonyms_split_on_semicolons()
    {
        Assert.Equal(["a", "b"], Governance.SplitSynonyms("a; b;"));
        Assert.Empty(Governance.SplitSynonyms(null));
    }

    private static MappingSpan M(string start, string? end, string status = "APPROVED", string value = "X") =>
        new("STATUS", "SYN-LEASE", value, DateOnly.Parse(start), end is null ? null : DateOnly.Parse(end), status);

    [Fact]
    public void Approved_spans_for_the_same_value_may_not_overlap()
    {
        Assert.True(Governance.Overlaps(M("2024-01-01", null), M("2025-01-01", null)));
        Assert.True(Governance.Overlaps(M("2024-01-01", "2024-12-31"), M("2024-12-31", null)));   // shares a day
        Assert.False(Governance.Overlaps(M("2024-01-01", "2024-12-31"), M("2025-01-01", null)));  // back to back
        Assert.False(Governance.Overlaps(M("2024-01-01", null), M("2024-06-01", null, "PENDING")));
        Assert.False(Governance.Overlaps(M("2024-01-01", null), M("2024-06-01", null, value: "Y")));
    }

    [Fact]
    public void The_mapping_in_effect_is_the_approved_span_that_holds_the_date()
    {
        var rows = new[] { M("2024-01-01", "2024-12-31"), M("2025-01-01", null) };
        Assert.Equal(new DateOnly(2024, 1, 1), Governance.MappingInEffect(rows, "STATUS", "SYN-LEASE", "X", new DateOnly(2024, 6, 1))!.Start);
        Assert.Equal(new DateOnly(2025, 1, 1), Governance.MappingInEffect(rows, "STATUS", "SYN-LEASE", "X", new DateOnly(2026, 1, 1))!.Start);
        Assert.Null(Governance.MappingInEffect(rows, "STATUS", "SYN-LEASE", "X", new DateOnly(2023, 1, 1)));
    }

    [Fact]
    public void A_notice_is_active_between_start_and_end_unless_resolved()
    {
        Assert.True(Governance.NoticeActive(Now.AddHours(-1), null, null, Now));
        Assert.False(Governance.NoticeActive(Now.AddHours(1), null, null, Now));
        Assert.False(Governance.NoticeActive(Now.AddHours(-2), Now.AddHours(-1), null, Now));
        Assert.False(Governance.NoticeActive(Now.AddHours(-2), null, Now.AddMinutes(-5), Now));
    }

    [Fact]
    public void Scorecard_pass_rate_is_a_ratio_of_sums_and_empty_has_no_rate()
    {
        var facts = new[]
        {
            new QualityFact("FINANCE", "SYN-GL", "PASS", Now, true), new QualityFact("FINANCE", "SYN-GL", "FAIL", Now, true),
            new QualityFact("FINANCE", "SYN-GL", "PASS", Now.AddMonths(-1), false), new QualityFact("LEASING", "SYN-LEASE", "WARN", Now, true),
        };
        var byDomain = Scorecards.ByLatest(facts, f => f.Domain);
        var finance = byDomain.Single(l => l.Key == "FINANCE");
        Assert.Equal(2, finance.Results);                  // the older result is not the latest
        Assert.Equal(50.0, finance.PassRatePct);
        Assert.Null(Scorecards.Line("none", "none", []).PassRatePct);
        Assert.Equal(["2026-12", "2026-11"], Scorecards.ByMonth(facts).Select(l => l.Key));
        Assert.Equal(3, Scorecards.ByMonth(facts)[0].Results);   // three results this month, one last month
    }

    [Fact]
    public void Coverage_is_within_the_window_and_status_follows_the_count()
    {
        var asOf = new DateOnly(2026, 12, 7);
        Assert.True(Scorecards.Covered(asOf.AddDays(-45), asOf));
        Assert.False(Scorecards.Covered(asOf.AddDays(-46), asOf));
        Assert.False(Scorecards.Covered(null, asOf));
        Assert.Equal("COMPLETE", Scorecards.CoverageStatus(4, 4));
        Assert.Equal("PARTIAL", Scorecards.CoverageStatus(2, 4));
        Assert.Equal("MISSING", Scorecards.CoverageStatus(0, 4));
    }

    // ---- the catalogues against the repository ----

    [Fact]
    public void Every_metric_domain_in_the_seed_has_lineage_and_every_listed_object_exists()
    {
        var seed = RepoFiles.Read("db/seed/01-synthetic-seed.sql");
        var schema = RepoFiles.Read("db/01-schema.sql");
        var start = seed.IndexOf("INSERT INTO ops.MetricDefinition", StringComparison.Ordinal);
        var domains = Regex.Matches(seed[start..], @"\(N'[A-Z]{2,4}-\d{3}',N'(?:[^']|'')*',N'([A-Z_]+)'").Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.NotEmpty(domains);
        foreach (var d in domains) Assert.True(IntegrationCatalog.LineageFor(d) is not null, $"No lineage for metric domain {d}.");
        foreach (var l in IntegrationCatalog.Lineage)
        {
            foreach (var t in l.WarehouseObjects) Assert.Contains($"CREATE TABLE {t}(", schema);
            foreach (var f in l.SemanticObjects.Where(x => x.StartsWith("sem.", StringComparison.Ordinal))) Assert.Contains($"FUNCTION {f}(", schema);
        }
    }

    [Fact]
    public void Every_source_system_in_the_seed_has_a_contract_and_every_dataset_a_governing_row()
    {
        var seed = RepoFiles.Read("db/seed/01-synthetic-seed.sql");
        var sources = Regex.Matches(seed, @"\(N'(SYN-[A-Z]+)',N'Synthetic [^']*',N'[A-Z]+',1\)").Select(m => m.Groups[1].Value).Distinct().ToList();
        Assert.NotEmpty(sources);
        foreach (var s in sources) Assert.Contains(IntegrationCatalog.Contracts, c => c.SourceCode == s);
        Assert.Contains(IntegrationCatalog.Contracts, c => c.SourceCode == "IDENTITY");
        // The datasets in DatasetRefresh each get an ownership row.
        var refresh = seed[seed.IndexOf("INSERT INTO ops.DatasetRefresh", StringComparison.Ordinal)..];
        refresh = refresh[..refresh.IndexOf("v(DatasetCode,SourceCode,RowsLoaded)", StringComparison.Ordinal)];
        var datasets = Regex.Matches(refresh, @"\(N'([A-Z_]+)',N'SYN-").Select(m => m.Groups[1].Value).ToList();
        var governed = seed[seed.IndexOf("INSERT INTO ops.DatasetGovernance", StringComparison.Ordinal)..];
        foreach (var d in datasets) Assert.Contains($"(N'{d}',", governed);
    }

    // ---- the service ----

    private sealed class Clock : IClock { public DateTime UtcNow => Now; }
    private sealed class Audit : IAuditLog
    {
        public List<string> Types { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Types.Add(eventType); return Task.CompletedTask; }
    }

    private sealed class Store : IGovernanceStore
    {
        public List<MappingRow> Mappings { get; } = [new() { MappingId = Guid.NewGuid(), MappingTypeCode = "STATUS", SourceCode = "SYN-LEASE", SourceValue = "ACTIVE", TargetCode = "EXECUTED", EffectiveStartDate = new DateOnly(2024, 1, 1), ApprovalStatusCode = "APPROVED" }];
        public List<NoticeRow> Notices { get; } = [];
        public List<MetricGovernanceRow> Metrics { get; } = [new() { MetricCode = "OCC-001", MetricName = "Total", DomainCode = "OCCUPANCY", CertificationStatusCode = "SYNTHETIC_CERTIFIED", OwnerRoleCode = "PM", StewardRoleCode = "S", CustodianRoleCode = "C", ReviewCycleDays = 180 },
            new() { MetricCode = "ZZZ-001", MetricName = "Unknown domain", DomainCode = "NOPE", CertificationStatusCode = "ILLUSTRATIVE", OwnerRoleCode = "PM", StewardRoleCode = "S", CustodianRoleCode = "C", LastReviewedOn = new DateOnly(2026, 1, 1), ReviewCycleDays = 180 }];
        public Task<IReadOnlyList<NoticeRow>> NoticesAsync(bool activeOnly, DateTime now, CancellationToken ct) => Task.FromResult<IReadOnlyList<NoticeRow>>(Notices.Where(n => !activeOnly || (n.ResolvedAtUtc is null && n.StartsAtUtc <= now)).ToList());
        public Task<Guid> CreateNoticeAsync(long userKey, NewNotice n, CancellationToken ct) { var id = Guid.NewGuid(); Notices.Add(new NoticeRow { NoticeId = id, SeverityCode = n.Severity, Title = n.Title, Body = n.Body, RunbookCode = n.RunbookCode, StartsAtUtc = n.StartsAtUtc, EndsAtUtc = n.EndsAtUtc }); return Task.FromResult(id); }
        public Task<bool> ResolveNoticeAsync(Guid noticeId, DateTime now, CancellationToken ct) { var n = Notices.FirstOrDefault(x => x.NoticeId == noticeId && x.ResolvedAtUtc is null); if (n is null) return Task.FromResult(false); n.ResolvedAtUtc = now; return Task.FromResult(true); }
        public Task<IReadOnlyList<FreshnessClassRow>> ClassesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<FreshnessClassRow>>([new() { ClassCode = "MONTHLY", ClassName = "Monthly", MaxAgeHours = 840 }]);
        public Task<bool> UpdateClassAsync(string classCode, string? name, int? maxAgeHours, CancellationToken ct) => Task.FromResult(classCode == "MONTHLY");
        public Task<IReadOnlyList<DatasetGovernanceRow>> DatasetsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<DatasetGovernanceRow>>([new() { DatasetCode = "INVENTORY", SourceCode = "SYN-PMS", FreshnessClassCode = "MONTHLY", ClassMaxAgeHours = 840, LastRefreshAtUtc = Now.AddHours(-900), StatusCode = "CURRENT" }]);
        public Task<bool> UpdateDatasetAsync(string datasetCode, string? classCode, int? criticalHours, bool clearCritical, string? owner, string? steward, string? custodian, CancellationToken ct) => Task.FromResult(datasetCode == "INVENTORY");
        public Task<IReadOnlyList<MetricGovernanceRow>> MetricsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MetricGovernanceRow>>(Metrics);
        public Task<bool> UpdateMetricAsync(string metricCode, string? owner, string? steward, string? custodian, int? cycleDays, CancellationToken ct) => Task.FromResult(Metrics.Any(m => m.MetricCode == metricCode));
        public Task<bool> RecordReviewAsync(string metricCode, DateOnly today, CancellationToken ct) { var m = Metrics.FirstOrDefault(x => x.MetricCode == metricCode); if (m is null) return Task.FromResult(false); m.LastReviewedOn = today; return Task.FromResult(true); }
        public Task<IReadOnlyList<AssumptionRow>> AssumptionsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<AssumptionRow>>([new() { AssumptionCode = "ASM-001", StatusCode = "ASSUMED" }]);
        public Task<bool> SetAssumptionStatusAsync(string code, string status, DateOnly today, DateTime now, CancellationToken ct) => Task.FromResult(code == "ASM-001");
        public Task<IReadOnlyList<GlossaryRow>> GlossaryAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<GlossaryRow>>([new() { Term = "Bed", Definition = "A place.", Synonyms = "space" }]);
        public Task<IReadOnlyList<MappingRow>> MappingsAsync(string? type, CancellationToken ct) => Task.FromResult<IReadOnlyList<MappingRow>>(Mappings.Where(m => type is null || m.MappingTypeCode == type).ToList());
        public Task<Guid> CreateMappingAsync(NewMapping m, CancellationToken ct) { var id = Guid.NewGuid(); Mappings.Add(new MappingRow { MappingId = id, MappingTypeCode = m.Type, SourceCode = m.Source, SourceValue = m.Value, TargetCode = m.Target, EffectiveStartDate = m.Start, ApprovalStatusCode = "APPROVED" }); return Task.FromResult(id); }
        public Task<bool> EndMappingAsync(Guid mappingId, DateOnly end, CancellationToken ct) { var m = Mappings.FirstOrDefault(x => x.MappingId == mappingId && x.EffectiveEndDate is null && x.EffectiveStartDate <= end); if (m is null) return Task.FromResult(false); m.EffectiveEndDate = end; return Task.FromResult(true); }
        public Task<IReadOnlyList<QualityFactRow>> QualityFactsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<QualityFactRow>>([]);
        public Task<IReadOnlyList<CoverageRow>> CoverageAsync(DateOnly asOf, CancellationToken ct) => Task.FromResult<IReadOnlyList<CoverageRow>>([new() { PropertyId = Guid.NewGuid(), PropertyName = "P", LatestOccupancy = asOf }]);
    }

    private static readonly UserRecord Admin = new() { Id = 1, PublicId = Guid.NewGuid(), ExternalSubject = "demo.admin", DisplayName = "Admin" };
    private static (GovernanceService Svc, Store Store, Audit Audit) Make() { var s = new Store(); var a = new Audit(); return (new GovernanceService(s, a, new Clock()), s, a); }

    [Fact]
    public async Task Data_governance_marks_a_dataset_overdue_past_its_class_limit()
    {
        var (svc, _, _) = Make();
        var d = await svc.DataGovernanceAsync(CancellationToken.None);
        Assert.Equal(1, d.OverdueCount);
        Assert.True(d.Datasets[0].IsOverdue);
    }

    [Fact]
    public async Task A_notice_can_be_raised_listed_and_resolved_and_each_is_audited()
    {
        var (svc, _, audit) = Make();
        var created = await svc.CreateNoticeAsync(Admin, new ServiceNoticeCreateRequest("incident", " Feed delayed ", "The leasing feed is late.", "Data-Feed-Failure", null, null), CancellationToken.None);
        Assert.True(created.IsActive);
        Assert.Equal("INCIDENT", created.SeverityCode);
        Assert.Equal("data-feed-failure", created.RunbookCode);
        Assert.Single((await svc.ActiveNoticesAsync(CancellationToken.None)).Items);
        var resolved = await svc.ResolveNoticeAsync(Admin, created.NoticeId, CancellationToken.None);
        Assert.False(resolved.IsActive);
        Assert.Empty((await svc.ActiveNoticesAsync(CancellationToken.None)).Items);
        await Assert.ThrowsAsync<ApiException>(() => svc.ResolveNoticeAsync(Admin, created.NoticeId, CancellationToken.None));
        Assert.Equal(["SERVICE_NOTICE_CREATED", "SERVICE_NOTICE_RESOLVED"], audit.Types);
    }

    [Fact]
    public async Task A_notice_with_a_bad_severity_or_end_before_start_is_refused()
    {
        var (svc, _, _) = Make();
        await Assert.ThrowsAsync<ApiException>(() => svc.CreateNoticeAsync(Admin, new ServiceNoticeCreateRequest("LOUD", "t", "b", null, null, null), CancellationToken.None));
        await Assert.ThrowsAsync<ApiException>(() => svc.CreateNoticeAsync(Admin, new ServiceNoticeCreateRequest("INFO", "t", "b", null, Now, Now.AddHours(-1)), CancellationToken.None));
        await Assert.ThrowsAsync<ApiException>(() => svc.CreateNoticeAsync(Admin, new ServiceNoticeCreateRequest("INFO", "t", "b", "has space", null, null), CancellationToken.None));
    }

    [Fact]
    public async Task The_calendar_lists_the_urgent_first_and_a_review_resets_it()
    {
        var (svc, _, audit) = Make();
        var cal = await svc.CalendarAsync(CancellationToken.None);
        Assert.Equal("ZZZ-001", cal.Items[0].MetricCode);          // overdue first, then never reviewed
        Assert.Equal("OCC-001", cal.Items[1].MetricCode);
        Assert.Equal(1, cal.NeverReviewed);
        Assert.Equal(1, cal.Overdue);
        var after = await svc.ReviewAsync(Admin, "occ-001", CancellationToken.None);
        Assert.Equal(0, after.NeverReviewed);
        Assert.Contains("METRIC_REVIEWED", audit.Types);
        await Assert.ThrowsAsync<ApiException>(() => svc.ReviewAsync(Admin, "not a code", CancellationToken.None));
    }

    [Fact]
    public async Task Lineage_names_the_gap_when_a_metric_domain_is_undocumented()
    {
        var (svc, _, _) = Make();
        var all = await svc.LineageAsync(null, CancellationToken.None);
        Assert.Equal(1, all.Undocumented);
        var one = await svc.LineageAsync("OCC-001", CancellationToken.None);
        Assert.Contains("SYN-PMS", one.Items[0].SourceSystems);
        Assert.Contains("sem.fnOccupancyInventoryAsOf", one.Items[0].SemanticObjects);
        await Assert.ThrowsAsync<ApiException>(() => svc.LineageAsync("AAA-999", CancellationToken.None));
    }

    [Fact]
    public async Task A_mapping_that_overlaps_an_approved_one_is_refused_until_the_first_is_ended()
    {
        var (svc, store, audit) = Make();
        var request = new MappingCreateRequest("status", "syn-lease", "ACTIVE", "LIVE", new DateOnly(2026, 1, 1));
        await Assert.ThrowsAsync<ApiException>(() => svc.CreateMappingAsync(Admin, request, CancellationToken.None));
        var first = store.Mappings[0].MappingId;
        await svc.EndMappingAsync(Admin, first, new MappingEndRequest(new DateOnly(2025, 12, 31)), CancellationToken.None);
        var created = await svc.CreateMappingAsync(Admin, request, CancellationToken.None);
        Assert.Equal("LIVE", created.TargetCode);
        Assert.True(created.InEffect);
        var list = await svc.MappingsAsync("STATUS", new DateOnly(2025, 6, 1), CancellationToken.None);
        Assert.Equal("EXECUTED", list.Items.Single(m => m.InEffect).TargetCode);   // as of mid 2025 the first applies
        Assert.Contains("MAPPING_ENDED", audit.Types);
    }

    [Fact]
    public async Task Glossary_and_assumptions_validate_input()
    {
        var (svc, _, audit) = Make();
        Assert.Single((await svc.GlossaryAsync("space", CancellationToken.None)).Items);
        await Assert.ThrowsAsync<ApiException>(() => svc.GlossaryAsync(new string('x', 81), CancellationToken.None));
        await Assert.ThrowsAsync<ApiException>(() => svc.SetAssumptionAsync(Admin, "ASM-001", new AssumptionUpdateRequest("MAYBE"), CancellationToken.None));
        await Assert.ThrowsAsync<ApiException>(() => svc.SetAssumptionAsync(Admin, "ASM-999", new AssumptionUpdateRequest("VERIFIED"), CancellationToken.None));
        await svc.SetAssumptionAsync(Admin, "asm-001", new AssumptionUpdateRequest("verified"), CancellationToken.None);
        Assert.Contains("ASSUMPTION_REVIEWED", audit.Types);
    }

    [Fact]
    public async Task The_scorecard_counts_a_property_with_one_domain_as_partial()
    {
        var (svc, _, _) = Make();
        var card = await svc.ScorecardAsync(new DateOnly(2026, 12, 7), CancellationToken.None);
        Assert.Equal("PARTIAL", card.Properties[0].StatusCode);
        Assert.Equal(1, card.Properties[0].DomainsCovered);
        await Assert.ThrowsAsync<ApiException>(() => svc.ScorecardAsync(new DateOnly(2027, 1, 1), CancellationToken.None));
    }
}
