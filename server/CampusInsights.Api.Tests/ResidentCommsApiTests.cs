using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>
/// Campus Living CL7 over the real pipeline with an in-memory store: who may read and send, the second-person rule, the audience a send reaches and the withdrawal of an item.
/// </summary>
public class ResidentCommsApiTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ResidentCommsApiTests(ApiFactory factory)
    {
        _factory = factory;
        factory.ResidentComms.Reset(); // a new instance runs for every test, and the fixture is shared
    }

    private async Task<HttpClient> As(string who)
    {
        var c = _factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();
    }

    private static object Send(string template, string kind, string? code = null, object? onDate = null, Guid? property = null) =>
        new { templateCode = template, propertyId = property ?? FakeResidentCommsStore.Property, audienceKind = kind, audienceCode = code, onDate };

    [Fact]
    public async Task Only_people_with_the_read_permission_see_the_page_and_a_resident_never_does()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.analyst")).GetAsync("/api/v1/resident-comms")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.living.daily")).GetAsync("/api/v1/resident-comms")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await As("demo.commsread")).GetAsync("/api/v1/resident-comms")).StatusCode);
    }

    [Fact]
    public async Task The_page_lists_counts_rates_and_the_oldest_open_item_by_code_and_never_by_name()
    {
        var d = await Data(await (await As("demo.comms1")).GetAsync("/api/v1/resident-comms"));
        // 4 + 4 + 4 issued; acknowledgements 4 issued and 1 acknowledged: 25.0 percent, as a ratio of sums.
        Assert.Equal(12, d.GetProperty("total").GetProperty("issued").GetInt32());
        Assert.Equal(25.0m, d.GetProperty("total").GetProperty("acknowledgementRatePercent").GetDecimal());
        Assert.Equal(3, d.GetProperty("byPhase").GetArrayLength());
        var open = d.GetProperty("oldestOpen")[0];
        Assert.Equal("RA-E-001-00006", open.GetProperty("accountCode").GetString());
        Assert.Equal("U-203", open.GetProperty("unitCode").GetString());
        Assert.True(d.GetProperty("canSend").GetBoolean());
        Assert.True(d.GetProperty("templates").GetArrayLength() > 10);
        Assert.DoesNotContain("Key\"", d.GetRawText());
    }

    [Fact]
    public async Task A_reader_sees_the_page_without_templates_and_cannot_send_or_withdraw()
    {
        var c = await As("demo.commsread");
        var d = await Data(await c.GetAsync("/api/v1/resident-comms"));
        Assert.False(d.GetProperty("canSend").GetBoolean());
        Assert.Equal(0, d.GetProperty("templates").GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync("/api/v1/resident-comms/send", Send("NOTICE_EVENT", "UNIT", "U-103"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync($"/api/v1/resident-comms/touchpoints/{FakeResidentCommsStore.OpenItem}/withdraw", null)).StatusCode);
    }

    [Fact]
    public async Task A_small_send_goes_at_once_with_the_fixed_words_and_the_residents_current_phase()
    {
        var c = await As("demo.comms1");
        var r = await Data(await c.PostAsJsonAsync("/api/v1/resident-comms/send", Send("NOTICE_EVENT", "UNIT", "U-103", DateTime.UtcNow.Date.AddDays(3).ToString("yyyy-MM-dd"))));
        Assert.Equal("SENT", r.GetProperty("status").GetString());
        Assert.Equal(1, r.GetProperty("sent").GetInt32());
        var (request, receivers) = Assert.Single(_factory.ResidentComms.Deliveries);
        Assert.Equal(1, receivers);
        Assert.Equal("NOTICE", request.Kind);
        Assert.Equal("COMMUNITY", request.Category);
        Assert.Contains(" On ", request.Body);
        Assert.Contains(_factory.ResidentComms.Broadcasts, b => b.StatusCode == "SENT" && b.AudienceKind == "UNIT");
    }

    [Fact]
    public async Task An_acknowledgement_is_sent_with_the_newest_wording_version()
    {
        var c = await As("demo.comms1");
        await Data(await c.PostAsJsonAsync("/api/v1/resident-comms/send", Send("ACK_FIRE_ALARM_TEST", "ACCOUNT", "RA-E-001-00003")));
        var (request, _) = Assert.Single(_factory.ResidentComms.Deliveries);
        Assert.Equal("FIRE_ALARM_TEST", request.AckCode);
        Assert.Equal("1", request.AckVersion);
        Assert.Equal(7, request.DueDays);
    }

    [Fact]
    public async Task A_large_send_waits_for_a_second_person_who_is_not_the_sender()
    {
        var first = await As("demo.comms1");
        var asked = await Data(await first.PostAsJsonAsync("/api/v1/resident-comms/send", Send("NOTICE_EVENT", "PROPERTY")));
        // Four of the six residents are in a phase this notice applies to; two are in pre-arrival and move-out and are left out.
        Assert.Equal("PENDING", asked.GetProperty("status").GetString());
        Assert.Equal(4, asked.GetProperty("audience").GetInt32());
        Assert.Equal(2, asked.GetProperty("notInPhase").GetInt32());
        Assert.Empty(_factory.ResidentComms.Deliveries);
        var id = asked.GetProperty("broadcastId").GetGuid();

        Assert.Equal(HttpStatusCode.Forbidden, (await first.PostAsJsonAsync($"/api/v1/resident-comms/broadcasts/{id}/decision", new { decision = "APPROVE" })).StatusCode);
        Assert.Empty(_factory.ResidentComms.Deliveries);

        var second = await As("demo.comms2");
        var page = await Data(await second.GetAsync("/api/v1/resident-comms"));
        Assert.True(page.GetProperty("broadcasts")[0].GetProperty("canDecide").GetBoolean());
        var approved = await Data(await second.PostAsJsonAsync($"/api/v1/resident-comms/broadcasts/{id}/decision", new { decision = "APPROVE" }));
        Assert.Equal("APPROVED", approved.GetProperty("status").GetString());
        Assert.Equal(4, approved.GetProperty("sent").GetInt32());
        Assert.Equal(4, Assert.Single(_factory.ResidentComms.Deliveries).Receivers);
        Assert.Equal(HttpStatusCode.Conflict, (await second.PostAsJsonAsync($"/api/v1/resident-comms/broadcasts/{id}/decision", new { decision = "APPROVE" })).StatusCode);
    }

    [Fact]
    public async Task A_rejected_send_delivers_nothing()
    {
        var first = await As("demo.comms1");
        var id = (await Data(await first.PostAsJsonAsync("/api/v1/resident-comms/send", Send("NOTICE_EVENT", "PROPERTY")))).GetProperty("broadcastId").GetGuid();
        var rejected = await Data(await (await As("demo.comms2")).PostAsJsonAsync($"/api/v1/resident-comms/broadcasts/{id}/decision", new { decision = "REJECT" }));
        Assert.Equal("REJECTED", rejected.GetProperty("status").GetString());
        Assert.Empty(_factory.ResidentComms.Deliveries);
    }

    [Fact]
    public async Task A_preview_says_what_would_happen_and_writes_nothing()
    {
        var c = await As("demo.comms1");
        var r = await Data(await c.PostAsJsonAsync("/api/v1/resident-comms/preview", Send("NOTICE_EVENT", "PROPERTY")));
        Assert.Equal("WOULD_WAIT", r.GetProperty("status").GetString());
        Assert.Equal(3, r.GetProperty("approvalThreshold").GetInt32());
        var small = await Data(await c.PostAsJsonAsync("/api/v1/resident-comms/preview", Send("NOTICE_EVENT", "BUILDING", "B-2")));
        Assert.Equal("WOULD_SEND", small.GetProperty("status").GetString());
        Assert.Empty(_factory.ResidentComms.Deliveries);
        Assert.Empty(_factory.ResidentComms.Broadcasts);
    }

    [Fact]
    public async Task A_send_nobody_can_receive_or_that_is_not_valid_is_refused()
    {
        var c = await As("demo.comms1");
        // Insurance is a pre-arrival request: the daily-routine resident is not in that phase.
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/v1/resident-comms/send", Send("REQ_INSURANCE", "UNIT", "U-103"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/resident-comms/send", Send("STATUS_REPAIR", "UNIT", "U-103"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/resident-comms/send", Send("NOTICE_EVENT", "UNIT", null))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/api/v1/resident-comms/send", Send("NOTICE_EVENT", "PROPERTY", null, null, FakeResidentCommsStore.Foreign))).StatusCode);
        Assert.Empty(_factory.ResidentComms.Deliveries);
    }

    [Fact]
    public async Task An_open_item_can_be_withdrawn_a_finished_one_cannot_and_an_unknown_one_is_not_found()
    {
        var c = await As("demo.comms1");
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsync($"/api/v1/resident-comms/touchpoints/{FakeResidentCommsStore.OpenItem}/withdraw", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/v1/resident-comms/touchpoints/{FakeResidentCommsStore.DoneItem}/withdraw", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync($"/api/v1/resident-comms/touchpoints/{Guid.NewGuid()}/withdraw", null)).StatusCode);
    }

    [Fact]
    public async Task A_property_out_of_scope_is_not_found()
    {
        var c = await As("demo.comms1");
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/resident-comms?propertyId={FakeResidentCommsStore.Foreign}")).StatusCode);
    }
}
