using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Tests;

/// <summary>Mycroft findings over the API (M3): who may read, that a person sees only their own audience and only what their permissions allow, acknowledgement, and the administrator's lists.</summary>
public class MycroftFindingApiTests : IClassFixture<ApiFactory>
{
    private static readonly Regex InternalKey = new(@"""\w+Key""\s*:", RegexOptions.Compiled);
    private readonly ApiFactory _factory;

    public MycroftFindingApiTests(ApiFactory factory)
    {
        _factory = factory;
        var r = _factory.MycroftFindings;
        r.ByUser.Clear(); r.Acknowledged.Clear();
        var facilities = _factory.Users.Get("demo.facilities").Id;
        var coo = _factory.Users.Get("demo.coo").Id;
        // The facilities lead was sent a work order finding and, wrongly, a leasing one (an audience row made before a role changed): the leasing evidence needs LEASING.READ, which they lack.
        r.ByUser[facilities] = [FakeFindingReader.Row(FakeFindingReader.WorkOrderId, "OPS-001", "OPS001_CRITICAL_WORK_ORDER"), FakeFindingReader.Row(FakeFindingReader.LeasingId, "LEAS-001", "LEAS001_STAGE_AGING", cls: "INFORM")];
        r.ByUser[coo] = [FakeFindingReader.Row(FakeFindingReader.LeasingId, "LEAS-001", "LEAS001_STAGE_AGING", "CRITICAL", cls: "ESCALATE")];
    }

    private async Task<HttpClient> As(string who)
    {
        var c = _factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();

    [Fact]
    public async Task A_person_without_the_read_permission_or_signed_out_gets_nothing()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.cfo")).GetAsync("/api/v1/mycroft/findings")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/mycroft/findings")).StatusCode);
    }

    [Fact]
    public async Task A_person_sees_the_findings_addressed_to_them_and_only_those_their_permissions_cover()
    {
        var http = await As("demo.facilities");
        var res = await http.GetAsync("/api/v1/mycroft/findings");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = await res.Content.ReadAsStringAsync();
        Assert.False(InternalKey.IsMatch(text), "an internal key is exposed");
        var items = JsonDocument.Parse(text).RootElement.GetProperty("data").GetProperty("items");
        var only = Assert.Single(items.EnumerateArray()); // the leasing finding needs LEASING.READ, which the facilities lead lacks
        Assert.Equal("OPS-001", only.GetProperty("ruleCode").GetString());
        Assert.Equal(FakeFindingReader.WorkOrderId, only.GetProperty("id").GetGuid());
        Assert.Equal("P-001", only.GetProperty("propertyCode").GetString());

        var coo = await (await As("demo.coo")).GetAsync("/api/v1/mycroft/findings");
        Assert.Equal("CRITICAL", (await Data(coo)).GetProperty("items")[0].GetProperty("severity").GetString());
    }

    [Fact]
    public async Task A_finding_that_is_not_theirs_or_that_needs_a_permission_they_lack_is_not_found()
    {
        var http = await As("demo.facilities");
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/v1/mycroft/findings/{FakeFindingReader.LeasingId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/v1/mycroft/findings/{FakeFindingReader.LeasingId}/evidence")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsync($"/api/v1/mycroft/findings/{FakeFindingReader.LeasingId}/acknowledgements", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/v1/mycroft/findings/{Guid.NewGuid()}")).StatusCode);
        // The COO is in the leasing finding's audience and holds LEASING.READ, but the facilities finding is not addressed to them.
        Assert.Equal(HttpStatusCode.NotFound, (await (await As("demo.coo")).GetAsync($"/api/v1/mycroft/findings/{FakeFindingReader.WorkOrderId}")).StatusCode);
    }

    [Fact]
    public async Task A_finding_has_evidence_and_history_and_no_internal_key()
    {
        var res = await (await As("demo.facilities")).GetAsync($"/api/v1/mycroft/findings/{FakeFindingReader.WorkOrderId}");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = await res.Content.ReadAsStringAsync();
        Assert.False(InternalKey.IsMatch(text), "an internal key is exposed");
        var d = JsonDocument.Parse(text).RootElement.GetProperty("data");
        Assert.Equal("Days open", d.GetProperty("evidence")[0].GetProperty("label").GetString());
        Assert.Equal(5m, d.GetProperty("evidence")[0].GetProperty("actual").GetDecimal());
        Assert.Equal("BREACH_DETECTED", d.GetProperty("history")[0].GetProperty("reason").GetString());
        var ev = await (await As("demo.facilities")).GetAsync($"/api/v1/mycroft/findings/{FakeFindingReader.WorkOrderId}/evidence");
        Assert.Single((await Data(ev)).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Acknowledging_moves_an_owned_finding_once_and_the_second_call_says_it_was_already_done()
    {
        var http = await As("demo.facilities");
        var first = await http.PostAsync($"/api/v1/mycroft/findings/{FakeFindingReader.WorkOrderId}/acknowledgements", null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var a = await Data(first);
        Assert.Equal(("ACKNOWLEDGED", false), (a.GetProperty("state").GetString(), a.GetProperty("alreadyAcknowledged").GetBoolean()));
        var second = await Data(await http.PostAsync($"/api/v1/mycroft/findings/{FakeFindingReader.WorkOrderId}/acknowledgements", null));
        Assert.True(second.GetProperty("alreadyAcknowledged").GetBoolean());
        Assert.Single(_factory.MycroftFindings.Acknowledged);
    }

    [Theory]
    [InlineData("scope=nonsense")]
    [InlineData("severity=HUGE")]
    public async Task A_filter_that_is_not_one_of_the_allowed_values_is_a_bad_request(string query) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await (await As("demo.facilities")).GetAsync($"/api/v1/mycroft/findings?{query}")).StatusCode);

    [Fact]
    public async Task The_data_administrator_reads_every_finding_and_the_rule_registry_and_nobody_else_does()
    {
        var admin = await As("demo.dataadmin");
        var list = await admin.GetAsync("/api/v1/admin/mycroft/findings");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var text = await list.Content.ReadAsStringAsync();
        Assert.False(InternalKey.IsMatch(text), "an internal key is exposed");
        var items = JsonDocument.Parse(text).RootElement.GetProperty("data").GetProperty("items");
        Assert.Equal(2, items.GetArrayLength()); // both findings, whoever they were addressed to
        Assert.Equal(2, items[0].GetProperty("audienceCount").GetInt32());

        var rules = await admin.GetAsync("/api/v1/admin/mycroft/rules");
        Assert.Equal(HttpStatusCode.OK, rules.StatusCode);
        var rulesText = await rules.Content.ReadAsStringAsync();
        Assert.False(InternalKey.IsMatch(rulesText), "an internal key is exposed");
        var rows = JsonDocument.Parse(rulesText).RootElement.GetProperty("data").GetProperty("items").EnumerateArray().ToList();
        Assert.True(rows.Single(r => r.GetProperty("ruleCode").GetString() == "LEAS-001").GetProperty("evaluating").GetBoolean());
        Assert.False(rows.Single(r => r.GetProperty("ruleCode").GetString() == "LEAS-004").GetProperty("evaluating").GetBoolean()); // no evaluator is built for it yet

        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/v1/admin/mycroft/findings?ruleCode=LEAS-001")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/v1/admin/mycroft/findings?ruleCode=drop")).StatusCode);
        foreach (var who in new[] { "demo.analyst", "demo.coo", "demo.cfo" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/admin/mycroft/findings")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/admin/mycroft/rules")).StatusCode);
        }
    }
}
