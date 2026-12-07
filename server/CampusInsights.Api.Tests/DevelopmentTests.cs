using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated capital project fixture (docs/kpi-fixtures.md section 16). As-of 2026-12-06.</summary>
public static class DevelopmentFixtures
{
    public static readonly DateOnly AsOf = new(2026, 12, 6);
    public static readonly Guid Alpha = Guid.Parse("a1000000-0000-0000-0000-0000000000a1");
    public static readonly Guid Bravo = Guid.Parse("b2000000-0000-0000-0000-0000000000b2");
    public static readonly Guid Charlie = Guid.Parse("c3000000-0000-0000-0000-0000000000c3");
    public static readonly Guid PropA = Guid.Parse("a0000000-0000-0000-0000-00000000000a");

    public static readonly DevelopmentFacts Facts = new(
    [
        new(Alpha, "PRJ-A", "Alpha", PropA, "FX-A", "Fixture A", "RENOVATION", "IN_PROGRESS", new DateOnly(2026, 1, 1), new DateOnly(2027, 6, 1), 1_000_000m, 300_000m, 500_000m, 50_000m, "USD"),
        new(Bravo, "PRJ-B", "Bravo", null, "", "", "DEVELOPMENT", "IN_PROGRESS", new DateOnly(2025, 1, 1), new DateOnly(2027, 9, 1), 2_000_000m, 900_000m, 1_300_000m, 0m, "USD"),
        new(Charlie, "PRJ-C", "Charlie", null, "", "", "STABILIZATION", "AT_RISK", null, null, 500_000m, 100_000m, 0m, 0m, "USD"),
    ],
    [
        new(Alpha, "DESIGN", "Design complete", new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 1), "COMPLETE", true),
        new(Alpha, "PERMIT", "Permits approved", new DateOnly(2026, 6, 1), new DateOnly(2026, 6, 13), null, "IN_PROGRESS", true),
        new(Alpha, "LEASEUP", "Stabilization", new DateOnly(2027, 1, 1), new DateOnly(2027, 3, 1), null, "IN_PROGRESS", false),
        new(Bravo, "SUBSTANTIAL", "Substantial completion", new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1), null, "AT_RISK", true),
    ]);
}

public sealed class FixtureDevelopmentStore : IDevelopmentStore
{
    /// <summary>Internal user keys holding a PROJECT grant; everyone else sees nothing, whatever else they may read.</summary>
    public HashSet<long> Granted { get; } = [];

    public Task<DevelopmentFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter filter, CancellationToken ct)
    {
        if (!Granted.Contains(userKey)) return Task.FromResult(new DevelopmentFacts([], []));
        var f = DevelopmentFixtures.Facts;
        var projects = f.Projects.Where(p => filter.PropertyId is null || p.PropertyId == filter.PropertyId).ToList();
        return Task.FromResult(new DevelopmentFacts(projects, f.Milestones.Where(m => projects.Any(p => p.ProjectId == m.ProjectId)).ToList()));
    }
}

public class DevelopmentCalculatorTests
{
    private static readonly IReadOnlyList<ProjectResult> Projects = DevelopmentCalculator.Projects(DevelopmentFixtures.Facts, DevelopmentFixtures.AsOf);

    [Fact]
    public void Projects_are_ordered_by_overrun_and_forecast_is_spent_plus_committed()
    {
        Assert.Equal(["Bravo", "Alpha", "Charlie"], Projects.Select(p => p.Project.ProjectName));
        Assert.Equal([2_200_000m, 800_000m, 100_000m], Projects.Select(p => p.ForecastAtCompletion));
        Assert.Equal([200_000m, -200_000m, -400_000m], Projects.Select(p => p.CostVariance));
    }

    [Fact]
    public void Ratios_are_of_the_projects_own_budget()
    {
        var bravo = Projects[0];
        Assert.Equal(0.10m, bravo.CostVarianceRatio);
        Assert.Equal(0.45m, bravo.PercentSpent);
        Assert.Equal(-0.8m, Projects[2].CostVarianceRatio);
    }

    [Fact]
    public void Schedule_variance_is_the_worst_critical_slip_and_a_project_without_one_has_no_value()
    {
        Assert.Equal(30m, Projects[0].ScheduleVariance.Value);   // Bravo, open and 30 days late
        Assert.Equal(12m, Projects[1].ScheduleVariance.Value);   // Alpha: design 0, permits 12; the late non-critical milestone (59) is ignored
        Assert.False(Projects[2].ScheduleVariance.HasValue);     // Charlie has no milestones
        Assert.Equal(UnavailableReason.NoData, Projects[2].ScheduleVariance.Reason);
    }

    [Fact]
    public void At_risk_is_a_risk_status_or_a_critical_slip_beyond_the_threshold()
    {
        Assert.Equal([true, false, true], Projects.Select(p => p.AtRisk));   // Bravo by slip 30 > 14, Alpha 12 is not, Charlie by status
    }

    [Fact]
    public void Open_milestones_past_their_forecast_are_overdue_and_complete_ones_never_are()
    {
        var alpha = Projects[1].Milestones;
        Assert.Equal([false, true, false], alpha.Select(m => m.IsOverdue));
        Assert.Equal([false, true, true], alpha.Select(m => m.IsOpen));
        Assert.Equal(59, alpha[2].SlipDays);
    }

    [Fact]
    public void Totals_add_amounts_and_the_ratio_is_a_ratio_of_sums()
    {
        var t = DevelopmentCalculator.Totals(Projects);
        Assert.Equal((3_500_000m, 1_300_000m, 1_800_000m, 50_000m, 3_100_000m), (t.Budget, t.Spent, t.Committed, t.PendingChange, t.ForecastAtCompletion));
        Assert.Equal(-400_000m, t.CostVariance.Value);
        Assert.Equal(-400_000m / 3_500_000m, t.CostVarianceRatio);
        Assert.Equal(30m, t.ScheduleVariance.Value);
        Assert.Equal((3, 2, 2), (t.ProjectCount, t.AtRiskCount, t.OverdueMilestones));
    }

    [Fact]
    public void No_projects_or_no_budget_means_no_value_never_zero()
    {
        var none = DevelopmentCalculator.Totals([]);
        Assert.False(none.CostVariance.HasValue);
        Assert.False(none.ScheduleVariance.HasValue);
        Assert.Null(none.CostVarianceRatio);
        var free = DevelopmentCalculator.Project(DevelopmentFixtures.Facts.Projects[0] with { ApprovedBudget = 0m }, [], DevelopmentFixtures.AsOf);
        Assert.Null(free.CostVarianceRatio);
        Assert.Null(free.PercentSpent);
    }

    [Fact]
    public void Amounts_in_two_currencies_are_never_added()
    {
        var mixed = DevelopmentCalculator.Totals([Projects[0], Projects[1] with { Project = Projects[1].Project with { CurrencyCode = "EUR" } }]);
        Assert.False(mixed.CostVariance.HasValue);
        Assert.Equal(0m, mixed.Budget);
    }
}

public class DevelopmentApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Query = "asOfDate=2026-12-06";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    [Fact]
    public async Task A_project_grant_shows_the_hand_calculated_figures()
    {
        var c = await As("demo.development");
        var r = await c.GetAsync($"/api/v1/development/projects?{Query}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var data = (await Json(r)).GetProperty("data");
        var totals = data.GetProperty("totals");
        Assert.Equal(3_100_000m, totals.GetProperty("forecastAtCompletion").GetDecimal());
        Assert.Equal(-400_000m, totals.GetProperty("costVariance").GetProperty("value").GetDecimal());
        Assert.Equal(30m, totals.GetProperty("scheduleVariance").GetProperty("value").GetDecimal());
        Assert.Equal(3, data.GetProperty("projects").GetArrayLength());
        Assert.Equal("Bravo", data.GetProperty("projects")[0].GetProperty("projectName").GetString());
    }

    [Fact]
    public async Task Financial_and_operational_access_without_a_project_grant_sees_no_project()
    {
        var c = await As("demo.asset");   // ASSET_MANAGER holds FINANCE.READ and OPERATIONS.READ but no PROJECT grant
        var data = (await Json(await c.GetAsync($"/api/v1/development/projects?{Query}"))).GetProperty("data");
        Assert.Equal(0, data.GetProperty("projects").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/development/projects/{DevelopmentFixtures.Alpha}?{Query}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/dashboards/development?{Query}&propertyId={DevelopmentFixtures.PropA}")).StatusCode);
    }

    [Fact]
    public async Task Both_permissions_are_needed()
    {
        foreach (var who in new[] { "demo.cfo", "demo.facilities", "demo.marketing", "demo.dataadmin" })
        {
            var c = await As(who);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/development/projects?{Query}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/dashboards/development?{Query}")).StatusCode);
        }
    }

    [Fact]
    public async Task The_detail_has_milestones_and_a_project_id_that_is_a_guid()
    {
        var c = await As("demo.development");
        var data = (await Json(await c.GetAsync($"/api/v1/development/projects/{DevelopmentFixtures.Alpha}?{Query}"))).GetProperty("data");
        Assert.Equal(3, data.GetProperty("milestones").GetArrayLength());
        Assert.Equal(DevelopmentFixtures.Alpha, data.GetProperty("project").GetProperty("projectId").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/development/projects/{Guid.NewGuid()}?{Query}")).StatusCode);
    }

    [Fact]
    public async Task The_dashboard_has_the_configured_widgets_and_is_exportable_as_a_table()
    {
        var c = await As("demo.development");
        var d = (await Json(await c.GetAsync($"/api/v1/dashboards/development?{Query}"))).GetProperty("data");
        Assert.Equal(["development-kpis", "development-basis", "capital-projects", "critical-milestones"], d.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()));
        var csv = await c.GetAsync($"/api/v1/exports/table?dashboard=development&widget=capital-projects&format=CSV&{Query}");
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        var text = await csv.Content.ReadAsStringAsync();
        Assert.Contains("Bravo,", text);
        Assert.Contains("Forecast at completion", text);
        var denied = await (await As("demo.marketing")).GetAsync($"/api/v1/exports/table?dashboard=development&widget=capital-projects&{Query}");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    [Fact]
    public async Task The_development_persona_opens_on_the_project_briefing()
    {
        var w = (await Json(await (await As("demo.development")).GetAsync("/api/v1/workspace"))).GetProperty("data");
        Assert.Equal("development", w.GetProperty("homeDashboard").GetString());
        Assert.Contains(w.GetProperty("navigation").EnumerateArray(), n => n.GetProperty("key").GetString() == "development");
    }
}
