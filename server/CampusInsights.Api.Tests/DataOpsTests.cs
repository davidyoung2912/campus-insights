using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Dataset health and the SCN-010 stale or partial feed and recovery (Phase 15a), against docs/kpi-fixtures.md section 25.</summary>
public class DataOpsTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    private static DatasetRefreshRow Dataset(string code, string status) => new()
    {
        DatasetCode = code, SourceCode = "SYN-PMS", SourceName = "Synthetic PMS", StatusCode = status, LastRefreshAtUtc = Now.AddDays(-6), NextExpectedAtUtc = Now.AddDays(-5), RowsLoaded = 100, DataVersion = "SYN-1.0",
    };

    private static DataQualityRow Rule(string code, string? status) => new() { RuleCode = code, DatasetCode = "INVENTORY", RuleName = code, SeverityCode = "CRITICAL", StatusCode = status };

    [Theory]
    [InlineData("CURRENT", 0)]
    [InlineData("UNCERTIFIED", 1)]
    [InlineData("PARTIAL", 2)]
    [InlineData("STALE", 3)]
    [InlineData("UNAVAILABLE", 4)]
    public void Statuses_rank_from_healthy_to_unavailable(string status, int rank) => Assert.Equal(rank, DataOps.Rank(status));

    [Fact]
    public void The_worst_status_wins_and_nothing_is_current()
    {
        Assert.Equal("STALE", DataOps.Worst(["CURRENT", "PARTIAL", "STALE", "CURRENT"]));
        Assert.Equal("UNAVAILABLE", DataOps.Worst(["STALE", "UNAVAILABLE"]));
        Assert.Equal("CURRENT", DataOps.Worst([]));
    }

    [Fact]
    public void Every_status_has_guidance_that_says_what_to_do()
    {
        foreach (var s in DataOps.Statuses) Assert.False(string.IsNullOrWhiteSpace(DataOps.Guidance(s)), s);
        Assert.Contains("reload", DataOps.Guidance("STALE"), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("stale", DataOpsAction.Stale)]
    [InlineData(" PARTIAL ", DataOpsAction.Partial)]
    [InlineData("Failed", DataOpsAction.Failed)]
    [InlineData("recover", DataOpsAction.Recover)]
    public void A_scenario_name_is_read_in_any_case(string text, DataOpsAction expected)
    {
        Assert.True(DataOps.TryParseAction(text, out var action));
        Assert.Equal(expected, action);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("DROP")]
    [InlineData("1")]
    public void An_unknown_scenario_is_refused(string? text) => Assert.False(DataOps.TryParseAction(text, out _));

    [Fact]
    public void A_fault_starts_only_on_a_healthy_feed_and_recovery_only_on_an_unhealthy_one()
    {
        foreach (var a in new[] { DataOpsAction.Stale, DataOpsAction.Partial, DataOpsAction.Failed })
        {
            Assert.Null(DataOps.Problem(a, "CURRENT"));
            Assert.NotNull(DataOps.Problem(a, "STALE"));
            Assert.NotNull(DataOps.Problem(a, "PARTIAL"));
        }
        Assert.NotNull(DataOps.Problem(DataOpsAction.Recover, "CURRENT"));
        foreach (var s in new[] { "STALE", "PARTIAL", "UNAVAILABLE", "UNCERTIFIED" }) Assert.Null(DataOps.Problem(DataOpsAction.Recover, s));
    }

    [Fact]
    public void A_stale_feed_keeps_its_last_refresh_and_is_overdue()
    {
        var p = DataOps.Plan(DataOpsAction.Stale, Now, 11_000);
        Assert.Equal("STALE", p.DatasetStatus);
        Assert.Equal("FAILED", p.RunStatus);
        Assert.False(p.TouchLastRefresh);
        Assert.True(p.NextExpectedAtUtc < Now);
        Assert.Equal(0, p.RowsWritten);
    }

    [Fact]
    public void A_partial_load_keeps_sixty_percent_and_rejects_the_rest()
    {
        var p = DataOps.Plan(DataOpsAction.Partial, Now, 11_000);
        Assert.Equal("PARTIAL", p.DatasetStatus);
        Assert.Equal("PARTIAL", p.RunStatus);
        Assert.Equal(11_000, p.RowsRead);
        Assert.Equal(6_600, p.RowsWritten);
        Assert.Equal(4_400, p.RowsRejected);
        Assert.Equal(p.RowsRead, p.RowsWritten + p.RowsRejected);
        Assert.Equal(4_400, p.QualityFailed);
        Assert.Equal("4,400 of 11,000 rows were rejected.", p.QualitySummary);
        Assert.True(p.TouchLastRefresh);
    }

    [Fact]
    public void A_failed_load_makes_the_dataset_unavailable()
    {
        var p = DataOps.Plan(DataOpsAction.Failed, Now, 11_000);
        Assert.Equal("UNAVAILABLE", p.DatasetStatus);
        Assert.Equal("FAIL", p.QualityStatus);
        Assert.False(p.TouchLastRefresh);
    }

    [Fact]
    public void Recovery_reloads_every_row_passes_quality_and_sets_tomorrow_as_the_next_refresh()
    {
        var p = DataOps.Plan(DataOpsAction.Recover, Now, 11_000);
        Assert.Equal("CURRENT", p.DatasetStatus);
        Assert.Equal("SUCCEEDED", p.RunStatus);
        Assert.Equal(11_000, p.RowsWritten);
        Assert.Equal(0, p.RowsRejected);
        Assert.Null(p.ErrorSummary);
        Assert.Equal("PASS", p.QualityStatus);
        Assert.Equal(Now.AddDays(1), p.NextExpectedAtUtc);
        Assert.True(p.TouchLastRefresh);
    }

    [Theory]
    [InlineData("INVENTORY", true)]
    [InlineData("FINANCIAL_ACTUALS", true)]
    [InlineData("inventory", false)]
    [InlineData("INVENTORY; DROP", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void A_dataset_code_is_capitals_digits_and_underscores(string? code, bool valid) => Assert.Equal(valid, DataOps.IsDatasetCode(code));

    [Fact]
    public void Pipeline_codes_say_whether_the_run_was_a_simulation_or_a_recovery()
    {
        Assert.Equal("SIMULATION-LEASING", DataOps.PipelineCode(DataOpsAction.Stale, "LEASING"));
        Assert.Equal("RECOVERY-LEASING", DataOps.PipelineCode(DataOpsAction.Recover, "LEASING"));
    }

    [Fact]
    public void Health_takes_the_worst_dataset_status_and_counts_quality_failures()
    {
        var h = DataOpsMapper.Health([Dataset("A", "CURRENT"), Dataset("B", "STALE"), Dataset("C", "PARTIAL"), Dataset("D", "CURRENT")], [Rule("R1", "PASS"), Rule("R2", "FAIL"), Rule("R3", null)], null);
        Assert.Equal("STALE", h.OverallStatus);
        Assert.True(h.NeedsAttention);
        Assert.Equal(new[] { "STALE", "PARTIAL", "CURRENT" }, h.DatasetCounts.Select(c => c.StatusCode).ToArray());
        Assert.Equal(new[] { 1, 1, 2 }, h.DatasetCounts.Select(c => c.Count).ToArray());
        Assert.Equal(3, h.QualityRules);
        Assert.Equal(1, h.QualityFailures);
        Assert.Equal("R2", Assert.Single(h.FailingRules).RuleCode);
        Assert.Equal(4, h.Datasets.Count);
    }

    [Fact]
    public void Healthy_data_needs_no_attention_but_a_failing_rule_alone_does()
    {
        var healthy = DataOpsMapper.Health([Dataset("A", "CURRENT")], [Rule("R1", "PASS")], null);
        Assert.Equal("CURRENT", healthy.OverallStatus);
        Assert.False(healthy.NeedsAttention);
        Assert.True(DataOpsMapper.Health([Dataset("A", "CURRENT")], [Rule("R1", "FAIL")], null).NeedsAttention);
        Assert.Equal("CURRENT", DataOpsMapper.Health([], [], null).OverallStatus);
    }

    private static MetricDefinition Def(string code, string certification, string version = "1.0") =>
        new(code, "Name", "OCCUPANCY", "definition", "formula", "PERCENT", "RATIO_OF_SUMS", "LEASING_MANAGER", certification, version);

    [Fact]
    public void A_certified_metric_that_matches_the_code_has_no_caveats()
    {
        var c = DataOpsMapper.Certification(Def(MetricRegistry.LeasedOccupancy, MetricRegistry.SyntheticCertified));
        Assert.True(c.IsCertified);
        Assert.True(c.Implemented);
        Assert.True(c.RegistryAgrees);
        Assert.Empty(c.Caveats);
    }

    [Fact]
    public void A_metric_whose_recorded_certification_differs_from_the_code_says_so()
    {
        var c = DataOpsMapper.Certification(Def(MetricRegistry.LeasedOccupancy, "UNCERTIFIED"));
        Assert.False(c.IsCertified);
        Assert.False(c.RegistryAgrees);
        Assert.Equal(MetricRegistry.SyntheticCertified, c.RegistryCertification);
        Assert.Single(c.Caveats);
    }

    [Fact]
    public void A_metric_the_api_does_not_calculate_is_flagged_as_documented_only()
    {
        var c = DataOpsMapper.Certification(Def("ZZZ-999", MetricRegistry.SyntheticCertified));
        Assert.False(c.Implemented);
        Assert.False(c.RegistryAgrees);
        Assert.Contains("does not calculate", Assert.Single(c.Caveats));
    }
}
