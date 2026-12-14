using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Rules;
using CampusInsights.Api.Mycroft.Simulator;

namespace CampusInsights.Api.Tests;

/// <summary>The Simulator's pure parts (M4): the scenario catalogue against the real rules and audience policy, request checks, and the activity timeline's merge and per-hour counts.</summary>
public class MycroftSimulatorRuleTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Fact]
    public void Each_card_names_the_severity_the_real_rule_gives_the_data_it_makes()
    {
        foreach (var s in SimulatorCatalog.All)
            Assert.Equal(s.ExpectedSeverity, SimulatorCatalog.ObservedSeverity(s, Now, Today));
    }

    [Fact]
    public void Who_should_hear_is_what_the_audience_policy_resolves_never_written_on_the_card()
    {
        var leasing = SimulatorCatalog.WhoHears(AudienceRules.Parse(FakeSimulatorStore.LeasingPolicy), SeverityLadder.High);
        // At HIGH: the two owners and the regional manager hear; the chief operating officer hears only at CRITICAL.
        Assert.Equal([("LEASING_MANAGER", "OWNER"), ("PROPERTY_MANAGER", "OWNER"), ("REGIONAL_MANAGER", "INFORM")], leasing);
        var workOrder = SimulatorCatalog.WhoHears(AudienceRules.Parse(FakeSimulatorStore.WorkOrderPolicy), SeverityLadder.Critical);
        Assert.Equal(["COO", "FACILITIES", "PROPERTY_MANAGER", "REGIONAL_MANAGER"], workOrder.Select(w => w.RoleCode).Order().ToArray());
        Assert.Equal("ESCALATE", workOrder.Single(w => w.RoleCode == "COO").ClassCode);
    }

    [Fact]
    public void A_policy_that_addresses_nobody_leaves_the_card_with_nobody_not_a_guess() =>
        Assert.Empty(SimulatorCatalog.WhoHears(AudienceRules.Parse("{}"), SeverityLadder.Critical));

    [Theory]
    [InlineData("STALL_APPLICATIONS", "P-001", 3, null)]
    [InlineData("STALL_APPLICATIONS", "P-001", null, null)]
    [InlineData("CRITICAL_WORK_ORDER", "P-014", null, null)]
    [InlineData("CRITICAL_WORK_ORDER", "P-014", 9, null)] // a count means nothing to this scenario: it is always one
    [InlineData("STALL_APPLICATIONS", "P-001", 4, "Choose one of the listed counts.")]
    [InlineData("STALL_APPLICATIONS", "P-001; DROP TABLE x", 1, "Choose a property from the list.")]
    [InlineData("STALL_APPLICATIONS", null, 1, "Choose a property from the list.")]
    [InlineData("RESET_EVERYTHING", "P-001", 1, "Choose one of the listed scenarios.")]
    public void A_request_names_a_listed_scenario_a_property_code_and_a_listed_count(string scenario, string? property, int? count, string? problem) =>
        Assert.Equal(problem, SimulatorRules.Check(scenario, property, count).Problem);

    [Fact]
    public void A_work_order_scenario_is_always_one_record()
    {
        var (_, _, n, problem) = SimulatorRules.Check("CRITICAL_WORK_ORDER", "P-001", 9);
        Assert.Null(problem);
        Assert.Equal(1, n);
    }

    [Fact]
    public void The_effect_sentence_holds_codes_and_counts_only()
    {
        var text = SimulatorRules.EffectText(SimulatorCatalog.Find("STALL_APPLICATIONS")!, "P-001", ["A1", "A2", "A3", "A4", "A5", "A6", "A7"], recovered: false);
        Assert.Contains("7 application(s) at P-001", text);
        Assert.Contains("and 2 more", text);
        Assert.DoesNotContain("A6", text);
    }

    [Fact]
    public void The_timeline_is_newest_first_limited_and_stable_for_equal_times()
    {
        var a = new MycroftActivityItem("FINDING", Now, "f", null, null, null, null);
        var b = new MycroftActivityItem("CAPTURE", Now, "c", null, null, null, null);
        var c = new MycroftActivityItem("ADMIN", Now.AddMinutes(-5), "x", null, null, null, null);
        var merged = MycroftActivityRules.Merge([[c, a], [b]], 2);
        Assert.Equal(["CAPTURE", "FINDING"], merged.Select(i => i.Kind).ToArray());
    }

    [Fact]
    public void Hourly_counts_run_oldest_to_newest_and_ignore_what_is_outside_the_day()
    {
        var counts = MycroftActivityRules.Buckets([Now.AddMinutes(-10), Now.AddMinutes(-20), Now.AddHours(-1).AddMinutes(-5), Now.AddHours(-24).AddMinutes(-1), Now.AddMinutes(5)], Now);
        Assert.Equal(24, counts.Count);
        Assert.Equal(2, counts[23]);
        Assert.Equal(1, counts[22]);
        Assert.Equal(3, counts.Sum());
    }

    [Theory]
    [InlineData(null, 24)]
    [InlineData(0, 24)]
    [InlineData(48, 48)]
    [InlineData(9999, 168)]
    public void The_window_is_a_day_unless_asked_and_never_more_than_a_week(int? asked, int expected) => Assert.Equal(expected, MycroftActivityRules.ClampWindow(asked));
}

/// <summary>The Simulator over the API (M4): who may read and run, that a run is audited and recoverable once, and that nothing internal leaves.</summary>
public class MycroftSimulatorApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Regex InternalKey = new(@"""w+Key""s*:", RegexOptions.Compiled);
    private const string Root = "/api/v1/admin/mycroft";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();

    [Theory]
    [InlineData("simulator")]
    [InlineData("activity")]
    [InlineData("activity/summary")]
    public async Task Only_the_data_administrator_reads_the_simulator_and_the_activity(string path)
    {
        var ok = await (await As("demo.dataadmin")).GetAsync($"{Root}/{path}");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.False(InternalKey.IsMatch(await ok.Content.ReadAsStringAsync()), "an internal key is exposed");
        foreach (var who in new[] { "demo.analyst", "demo.coo", "demo.cfo" })
            Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync($"{Root}/{path}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync($"{Root}/{path}")).StatusCode);
    }

    [Fact]
    public async Task Each_card_lists_who_hears_from_the_policy_and_the_properties_it_can_use()
    {
        var data = await Data(await (await As("demo.dataadmin")).GetAsync($"{Root}/simulator"));
        Assert.True(data.GetProperty("enabled").GetBoolean());
        var cards = data.GetProperty("scenarios");
        Assert.Equal(2, cards.GetArrayLength());
        var stall = cards[0];
        Assert.Equal("STALL_APPLICATIONS", stall.GetProperty("code").GetString());
        Assert.Equal("HIGH", stall.GetProperty("expectedSeverity").GetString());
        Assert.Contains(stall.GetProperty("whoHears").EnumerateArray(), w => w.GetProperty("roleCode").GetString() == "LEASING_MANAGER" && w.GetProperty("classCode").GetString() == "OWNER");
        Assert.DoesNotContain(stall.GetProperty("whoHears").EnumerateArray(), w => w.GetProperty("roleCode").GetString() == "COO");
        Assert.Equal("P-001", stall.GetProperty("properties")[0].GetProperty("propertyCode").GetString());
    }

    [Fact]
    public async Task A_run_is_applied_audited_and_recovered_once()
    {
        factory.Simulator.Calls.Clear();
        factory.MycroftAdmin.Audited.Clear();
        var http = await As("demo.dataadmin");
        var run = await http.PostAsJsonAsync($"{Root}/simulator/runs", new { scenarioCode = "STALL_APPLICATIONS", propertyCode = "P-001", count = 3 });
        Assert.Equal(HttpStatusCode.OK, run.StatusCode);
        var body = await run.Content.ReadAsStringAsync();
        Assert.False(InternalKey.IsMatch(body), "an internal key is exposed");
        var data = JsonDocument.Parse(body).RootElement.GetProperty("data");
        Assert.Equal("APPLIED", data.GetProperty("statusCode").GetString());
        Assert.True(data.GetProperty("canRecover").GetBoolean());
        Assert.Equal(3, data.GetProperty("count").GetInt32());
        Assert.Contains("3 application(s) at P-001", data.GetProperty("effectText").GetString());
        Assert.Contains("SIMULATOR_RUN", factory.MycroftAdmin.Audited);

        var id = data.GetProperty("id").GetGuid();
        var recovered = await http.PostAsync($"{Root}/simulator/runs/{id}/recover", null);
        Assert.Equal(HttpStatusCode.OK, recovered.StatusCode);
        var after = await Data(recovered);
        Assert.Equal("REVERTED", after.GetProperty("statusCode").GetString());
        Assert.False(after.GetProperty("canRecover").GetBoolean());
        Assert.Contains("SIMULATOR_RECOVER", factory.MycroftAdmin.Audited);

        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsync($"{Root}/simulator/runs/{id}/recover", null)).StatusCode);
        Assert.Equal(["apply STALL_APPLICATIONS P-001 3", "recover STALL_APPLICATIONS"], factory.Simulator.Calls);
    }

    [Theory]
    [InlineData("RESET_EVERYTHING", "P-001", 1)]
    [InlineData("STALL_APPLICATIONS", "P-001; DROP TABLE x", 1)]
    [InlineData("STALL_APPLICATIONS", "P-001", 4)]
    public async Task A_request_outside_the_lists_is_refused_before_anything_changes(string scenario, string property, int count)
    {
        factory.Simulator.Calls.Clear();
        var res = await (await As("demo.dataadmin")).PostAsJsonAsync($"{Root}/simulator/runs", new { scenarioCode = scenario, propertyCode = property, count });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Empty(factory.Simulator.Calls);
    }

    [Fact]
    public async Task A_refusal_from_the_procedure_marks_the_run_failed_and_says_why()
    {
        factory.Simulator.Refuse = true;
        try
        {
            var res = await (await As("demo.dataadmin")).PostAsJsonAsync($"{Root}/simulator/runs", new { scenarioCode = "STALL_APPLICATIONS", propertyCode = "P-002", count = 1 });
            Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
            Assert.Equal("FAILED", factory.Simulator.Runs.Last().StatusCode);
        }
        finally { factory.Simulator.Refuse = false; }
    }

    [Fact]
    public async Task Nobody_but_a_holder_of_the_simulate_permission_runs_a_scenario()
    {
        var res = await (await As("demo.analyst")).PostAsJsonAsync($"{Root}/simulator/runs", new { scenarioCode = "STALL_APPLICATIONS", propertyCode = "P-001", count = 1 });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task The_timeline_merges_kinds_newest_first_and_links_a_finding_by_its_public_id()
    {
        var data = await Data(await (await As("demo.dataadmin")).GetAsync($"{Root}/activity"));
        var items = data.GetProperty("items");
        Assert.Equal("FINDING", items[0].GetProperty("kind").GetString());
        Assert.Equal(FakeActivityStore.FindingId, items[0].GetProperty("findingId").GetGuid());
        Assert.Equal("CAPTURE", items[1].GetProperty("kind").GetString());
        Assert.Equal(24, data.GetProperty("windowHours").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await (await As("demo.dataadmin")).GetAsync($"{Root}/activity?kind=EVERYTHING")).StatusCode);
    }

    [Fact]
    public async Task The_summary_has_twenty_four_hourly_counts_for_each_series()
    {
        var data = await Data(await (await As("demo.dataadmin")).GetAsync($"{Root}/activity/summary"));
        Assert.Equal(24, data.GetProperty("changeBuckets").GetArrayLength());
        Assert.Equal(24, data.GetProperty("findingBuckets").GetArrayLength());
        Assert.Equal("CRITICAL", data.GetProperty("findings")[0].GetProperty("severityCode").GetString());
    }

    [Fact]
    public async Task The_winston_overview_names_the_mode_and_where_the_key_comes_from_never_the_key()
    {
        var res = await (await As("demo.dataadmin")).GetAsync("/api/v1/admin/winston/overview");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = await res.Content.ReadAsStringAsync();
        Assert.DoesNotMatch("sk-ant", text);
        var data = JsonDocument.Parse(text).RootElement.GetProperty("data");
        Assert.Contains(data.GetProperty("modeCode").GetString(), new[] { "MODEL", "OFFLINE" });
        Assert.Equal(8, data.GetProperty("tools").GetArrayLength());
        Assert.True(data.GetProperty("pageCount").GetInt32() > 20);
        Assert.NotEmpty(data.GetProperty("prohibitions").EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.coo")).GetAsync("/api/v1/admin/winston/overview")).StatusCode);
    }
}
