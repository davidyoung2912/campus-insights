using System.Text.RegularExpressions;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The registry in code, the seeded <c>ops.MetricDefinition</c> rows and the KPI dictionary are three copies of one definition; these tests stop them drifting.</summary>
public class MetricRegistryTests
{
    private static readonly string[] Occupancy = ["OCC-001", "OCC-002", "OCC-003", "OCC-004", "OCC-005", "OCC-006", "OCC-007"];

    // LEA-003 (tours completed) is not modelled: the seed records tour bookings only. LEA-014 and 016..020 are not in Phase 3.
    private static readonly string[] Leasing =
        ["LEA-001", "LEA-002", "LEA-003", "LEA-004", "LEA-005", "LEA-006", "LEA-007", "LEA-008", "LEA-009", "LEA-010", "LEA-011", "LEA-012", "LEA-013", "LEA-015"];

    // Phase 9. FIN-015 (operating cash flow) and REV-001..006, 009, 011, 012 are not built; REV-006 is the basis of FIN-001. FIN-014, 016, 017 and 018 (run rate, forecast accuracy, bias, actualized share) were added in the Phase 12 close-out, with AST-001 (NOI growth). AST-002..006 (underwriting variance, asset plan, return on capital, cap rate, DSCR) run on synthetic asset data added in the same close-out.
    private static readonly string[] Finance =
        ["FIN-001", "FIN-002", "FIN-003", "FIN-004", "FIN-005", "FIN-006", "FIN-007", "FIN-008", "FIN-009", "FIN-010", "FIN-011", "FIN-012", "FIN-013", "REV-007", "REV-008", "REV-010", "FIN-014", "FIN-016", "FIN-017", "FIN-018", "AST-001", "AST-002", "AST-003", "AST-004", "AST-005", "AST-006"];

    // Phase 10. MNT-005 (preventive maintenance), MNT-009, MNT-010 and MKT-006..008 are not built; OCC-012 is the future availability exposure.
    private static readonly string[] Facilities = ["MNT-001", "MNT-002", "MNT-003", "MNT-004", "MNT-006", "MNT-007", "MNT-008", "OCC-012"];

    private static readonly string[] Marketing = ["MKT-001", "MKT-002", "MKT-003", "MKT-004", "MKT-005"];

    // Phase 12. DEV-003 (cost per delivered bed) and DEV-004 (contingency remaining) have no source: there is no delivered-bed count and no contingency line.
    private static readonly string[] Development = ["DEV-001", "DEV-002"];

    // Phase 12. P3-002 (partner report on-time rate) is not built: delivery and acceptance are not recorded separately.
    private static readonly string[] Partnership = ["P3-001"];

    // Phase 12 part 4. INV-001 (report reconciliation status) is a status, not a number, and is not built.
    private static readonly string[] InvestorAndLegal = ["INV-002", "INV-003", "LEG-001"];

    // Phase 12.5 part A. REN-007 (renewal rent change) and REN-008 (retention) are not built: nothing links a renewal to the lease it replaces, and the cohort has no separate retention policy.
    // REV-004..006, 009, 011 and 012 need the ledger and receipts and wait for part D.
    private static readonly string[] RenewalsAndRent =
        ["REN-001", "REN-002", "REN-003", "REN-004", "REN-005", "REN-006", "REN-009", "LEA-016", "LEA-017", "LEA-018", "REV-001", "REV-002", "REV-003"];

    // Phase 12.5 part B. OCC-009 (vacancy days) is not built: bed allocations are not sequenced per bed, so there is no move-out to next move-in gap to measure.
    private static readonly string[] Pipeline = ["OCC-008", "OCC-010", "OCC-011", "OCC-013", "LEA-014", "LEA-019", "LEA-020"];

    // Phase 12.5 part C.
    private static readonly string[] Enterprise = ["ENT-001", "ENT-002", "ENT-003", "ENT-004"];

    // Phase 12.5 part D, and EXP-002 once purchase orders and invoices existed. EXP-001, 004, 005, 007 and 009 are not built as measures.
    private static readonly string[] Expenses = ["EXP-002", "EXP-003", "EXP-006", "EXP-008", "EXP-010"];

    // Phase 13a. Baseline forecasts and their backtest error.
    private static readonly string[] Forecast = ["FCT-001", "FCT-002", "FCT-003"];

    // CRW6b. Campus Crew performance, in the FACILITIES domain.
    private static readonly string[] Crew = ["CRW-001", "CRW-002", "CRW-003", "CRW-004", "CRW-005", "CRW-006", "CRW-007"];

    [Fact]
    public void Registry_holds_the_occupancy_leasing_finance_facilities_and_marketing_metrics_with_unique_codes()
    {
        Assert.Equal(Occupancy.Concat(Leasing).Concat(Finance).Concat(Facilities).Concat(Marketing).Concat(Development).Concat(Partnership).Concat(InvestorAndLegal).Concat(RenewalsAndRent).Concat(Pipeline).Concat(Enterprise).Concat(Expenses).Concat(Forecast).Concat(Crew), MetricRegistry.All.Select(m => m.Code));
        Assert.Equal(MetricRegistry.All.Count, MetricRegistry.All.Select(m => m.Code).Distinct().Count());
    }

    [Fact]
    public void Every_definition_is_complete_and_every_ratio_is_a_ratio_of_sums()
    {
        foreach (var m in MetricRegistry.All)
        {
            Assert.All(new[] { m.Name, m.Definition, m.Formula, m.UnitCode, m.AggregationRule, m.OwnerRoleCode, m.DateBasis, m.ZeroDenominatorBehavior }, text => Assert.False(string.IsNullOrWhiteSpace(text), m.Code));
            if (m.UnitCode == "PERCENT")
            {
                Assert.Equal("RATIO_OF_SUMS", m.AggregationRule);
                Assert.Contains("UNAVAILABLE", m.ZeroDenominatorBehavior);
            }
        }
    }

    [Fact]
    public void Names_match_the_kpi_dictionary_headings()
    {
        var dictionary = RepoFiles.Read("docs/02_KPI_and_Financial_Calculation_Dictionary.md");
        foreach (var m in MetricRegistry.All)
            Assert.Contains($"## {m.Code} — {m.Name}", dictionary);
    }

    [Fact]
    public void Registry_equals_the_seeded_metric_definition_rows()
    {
        var seed = RepoFiles.Read("db/seed/01-synthetic-seed.sql");
        foreach (var m in MetricRegistry.All)
        {
            var row = Regex.Match(seed, @"\(N'" + m.Code + @"',(?<rest>.*)\)[,;]\s*$", RegexOptions.Multiline);
            Assert.True(row.Success, $"{m.Code} is not seeded into ops.MetricDefinition.");
            var expected = string.Join(",", new[] { m.Name, m.DomainCode, m.Definition, m.Formula, m.UnitCode, m.AggregationRule, m.OwnerRoleCode, m.CertificationStatusCode, m.Version }
                .Select(v => "N'" + v.Replace("'", "''") + "'"));
            Assert.Equal(expected, row.Groups["rest"].Value);
        }
    }

    [Fact]
    public void Unknown_metric_is_an_error_not_a_default()
    {
        Assert.Throws<KeyNotFoundException>(() => MetricRegistry.Get("NOPE-001"));
        Assert.False(MetricRegistry.TryGet("NOPE-001", out _));
    }
}
