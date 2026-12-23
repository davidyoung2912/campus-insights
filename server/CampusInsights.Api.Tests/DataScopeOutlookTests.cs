using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>DS12: capital projects, staffing and safety datasets, the what-if and the outlook.</summary>
public class DataScopeOutlookTests
{
    [Fact]
    public void Projects_need_both_the_permissions_their_pages_ask_for()
    {
        foreach (var dataset in new[] { DataScopeRegistry.Projects, DataScopeRegistry.Milestones })
        {
            Assert.False(dataset.OpenTo(new HashSet<string> { PermissionCodes.FinanceRead }));
            Assert.False(dataset.OpenTo(new HashSet<string> { PermissionCodes.OperationsRead }));
            Assert.True(dataset.OpenTo(new HashSet<string> { PermissionCodes.FinanceRead, PermissionCodes.OperationsRead }));
        }
    }

    [Fact]
    public void Incidents_hide_small_groups_and_offer_no_comparison()
    {
        var incidents = DataScopeRegistry.Incidents;
        Assert.Equal(DataScopeRegistry.MinimumGroupSize, incidents.MinimumGroup);
        Assert.Empty(incidents.Compares);
        Assert.Empty(incidents.Lenses);
    }

    [Fact]
    public void A_what_if_shows_the_baseline_beside_it_and_says_it_is_hypothetical()
    {
        var result = new ScenarioResult(new ScenarioInput(2, 0, 0), "2027-28", new DateOnly(2027, 8, 15), "USD",
            [new ScenarioLine("leased-beds", "Net leased beds at term start", "BEDS", 900, 920), new ScenarioLine("leased-rate", "Share of target beds leased", "PERCENT", 0.90m, 0.92m)],
            1, MetricStatus.Current, null!, []);
        var output = DataScopeMethods.WhatIf(result);
        Assert.Equal(new decimal?[] { 900, 920, 20 }, output.Rows[0].Values);
        Assert.Equal("PERCENT", output.Rows[1].Unit);
        Assert.StartsWith("HYPOTHETICAL", output.Notes[0]);
    }

    [Fact]
    public void An_outlook_names_its_source_and_leaves_a_month_without_a_forecast_empty()
    {
        var data = new OccupancyForecastData("FCT-002", new DateOnly(2026, 11, 1), 0.93m, 2,
            [new(new DateOnly(2026, 12, 1), 1, 0.92m, 0.90m, 0.94m, null), new(new DateOnly(2027, 1, 1), 2, null, null, null, "NO_DATA")], new(0, null, null, []), "Method", "BASELINE", 1);
        var output = DataScopeMethods.Outlook(data, "BASELINE: worked out now.", ["Method"]);
        Assert.Equal(0.92m, output.Figures[1].Value);
        Assert.Null(output.Rows[1].Values[0]);
        Assert.Equal(["BASELINE: worked out now.", "Method"], output.Notes);
    }
}
