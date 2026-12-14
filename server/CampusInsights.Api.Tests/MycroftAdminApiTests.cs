using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft;
using CampusInsights.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Tests;

/// <summary>The data administrator's Mycroft endpoints (M2): who may read, what the payloads hold, and the audited pause and resume of the simulated agent.</summary>
public class MycroftAdminApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Regex InternalKey = new(@"""\w+Key""\s*:", RegexOptions.Compiled);
    private const string Root = "/api/v1/admin/mycroft";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Theory]
    [InlineData("overview")]
    [InlineData("sources")]
    [InlineData("events")]
    [InlineData("quarantine")]
    public async Task The_data_administrator_reads_and_nobody_else_does(string path)
    {
        var admin = await As("demo.dataadmin");
        var ok = await admin.GetAsync($"{Root}/{path}");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.False(InternalKey.IsMatch(await ok.Content.ReadAsStringAsync()), "an internal key is exposed");
        foreach (var who in new[] { "demo.analyst", "demo.coo", "demo.cfo" })
            Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync($"{Root}/{path}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync($"{Root}/{path}")).StatusCode);
    }

    [Fact]
    public async Task The_overview_says_which_capture_is_running_and_that_it_can_be_paused()
    {
        var body = await (await (await As("demo.dataadmin")).GetAsync($"{Root}/overview")).Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var data = doc.RootElement.GetProperty("data");
        var capture = data.GetProperty("capture");
        Assert.Equal("SIMULATED", capture.GetProperty("providerCode").GetString());
        Assert.Contains("Simulated capture", capture.GetProperty("providerLabel").GetString());
        Assert.True(capture.GetProperty("canPause").GetBoolean());
        Assert.Equal(9, data.GetProperty("sourcesTotal").GetInt32());
        Assert.Equal(12, data.GetProperty("eventsTotal").GetInt64());
    }

    [Fact]
    public async Task Sources_show_the_checkpoint_as_hex_and_each_captured_column_with_its_purpose()
    {
        var body = await (await (await As("demo.dataadmin")).GetAsync($"{Root}/sources")).Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var s = doc.RootElement.GetProperty("data").GetProperty("items")[0];
        Assert.Equal("dw.FactWorkOrder", s.GetProperty("tableName").GetString());
        Assert.Equal("0x" + new string('0', 18) + "4D", s.GetProperty("checkpoint").GetProperty("lsn").GetString());
        Assert.Equal("StatusCode", s.GetProperty("columns")[0].GetProperty("columnName").GetString());
    }

    [Fact]
    public async Task Events_name_the_entity_by_public_id_and_the_property_by_code()
    {
        var body = await (await (await As("demo.dataadmin")).GetAsync($"{Root}/events?limit=5")).Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        var e = doc.RootElement.GetProperty("data").GetProperty("items")[0];
        Assert.Equal("WorkOrder.Updated", e.GetProperty("typeCode").GetString());
        Assert.Equal("P-001", e.GetProperty("propertyCode").GetString());
        Assert.Equal(["StatusCode", "PriorityCode"], e.GetProperty("changedColumns").EnumerateArray().Select(x => x.GetString()!).ToArray());
    }

    [Theory]
    [InlineData("events?sourceCode=bad%20code")]
    [InlineData("events?categoryCode=Nonsense")]
    public async Task A_filter_that_is_not_a_known_code_is_refused(string path) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await (await As("demo.dataadmin")).GetAsync($"{Root}/{path}")).StatusCode);

    [Fact]
    public async Task Pausing_and_resuming_the_simulated_capture_is_audited()
    {
        var admin = await As("demo.dataadmin");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{Root}/capture/pause", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{Root}/capture/resume", null)).StatusCode);
        Assert.Equal([true, false], factory.MycroftControl.Pauses.TakeLast(2));
        Assert.Contains("CAPTURE_AGENT_PAUSED", factory.MycroftAdmin.Audited);
        Assert.Contains("CAPTURE_AGENT_RESUMED", factory.MycroftAdmin.Audited);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.analyst")).PostAsync($"{Root}/capture/pause", null)).StatusCode);
    }

    [Fact]
    public async Task Pausing_without_the_simulation_is_a_conflict_not_a_silent_no_op()
    {
        var svc = new MycroftAdminService(new FakeMycroftAdminStore(), new FakeHostStore(), new FakeCaptureProvider("i", ["c"]), Options.Create(new MycroftOptions()), new SystemClock(new DemoDate()),
            new NoAudit(), new ServiceCollection().BuildServiceProvider());
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.SetCapturePausedAsync(new UserRecord { PublicId = Guid.NewGuid(), ExternalSubject = "x" }, true, Guid.NewGuid(), default));
        Assert.Equal(409, ex.Status);
    }

    [Theory]
    [InlineData(null, 50)]
    [InlineData(0, 50)]
    [InlineData(-3, 50)]
    [InlineData(10, 10)]
    [InlineData(5000, 200)]
    public void A_page_size_is_clamped(int? asked, int expected) => Assert.Equal(expected, MycroftAdminService.ClampLimit(asked));
}
