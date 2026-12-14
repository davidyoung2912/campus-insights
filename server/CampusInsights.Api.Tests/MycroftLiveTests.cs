using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Data;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Live;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace CampusInsights.Api.Tests;

/// <summary>The pure rules of Mycroft's live layer (M5): the opaque cursor, the hint payloads, who may connect and what a person may do on a finding.</summary>
public class MycroftLiveRuleTests
{
    [Theory]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(987_654_321L)]
    public void A_cursor_round_trips_and_does_not_look_like_a_number(long position)
    {
        var cursor = ChangeCursor.Encode(position);
        Assert.True(ChangeCursor.TryDecode(cursor, out var back));
        Assert.Equal(position, back);
        Assert.False(long.TryParse(cursor, out _));
        Assert.Matches("^[A-Za-z0-9_-]+$", cursor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("42")]
    [InlineData("not a cursor")]
    public void A_value_the_server_did_not_issue_is_refused(string? cursor) => Assert.False(ChangeCursor.TryDecode(cursor, out _));

    [Fact]
    public void A_cursor_that_is_far_too_long_is_refused() => Assert.False(ChangeCursor.TryDecode(new string('A', 200), out _));

    [Fact]
    public void Every_hint_carries_only_a_public_id_and_fixed_codes()
    {
        var hints = new[] { typeof(FindingHint), typeof(ActivityHint), typeof(EmptyHint) };
        var allowed = new[] { typeof(Guid), typeof(Guid?), typeof(string) };
        foreach (var type in hints)
            foreach (var p in type.GetProperties())
            {
                Assert.Contains(p.PropertyType, allowed);
                Assert.DoesNotContain("Key", p.Name); // an internal key is never a hint field
            }
        var text = JsonSerializer.Serialize(new FindingHint(Guid.NewGuid(), ChangeKinds.Opened), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.DoesNotMatch(new Regex("\"\\w+Key\"|\"text\"|\"title\"", RegexOptions.IgnoreCase), text);
    }

    [Fact]
    public void The_hint_names_and_change_kinds_are_the_fixed_lists_and_only_new_and_assigned_findings_make_a_bell_item()
    {
        Assert.Equal(new[] { "findingChanged", "notificationCreated", "briefingChanged", "adminActivity" }, HubHints.All);
        Assert.Equal(6, ChangeKinds.All.Count);
        Assert.Equal(ChangeKinds.All.Count, ChangeKinds.All.Distinct().Count());
        Assert.Equal(new[] { ChangeKinds.Opened, ChangeKinds.Assigned }, ChangeKinds.All.Where(ChangeKinds.MakesBellItem).ToArray());
    }

    [Fact]
    public void A_resident_never_connects_and_staff_need_findings_or_data_administration()
    {
        var reader = new HashSet<string> { "MYCROFT.READ" };
        var admin = new HashSet<string> { "ADMIN.DATA" };
        Assert.True(LiveAccess.MayConnect(false, reader));
        Assert.True(LiveAccess.MayConnect(false, admin));
        Assert.False(LiveAccess.MayConnect(true, reader));
        Assert.False(LiveAccess.MayConnect(true, admin));
        Assert.False(LiveAccess.MayConnect(false, new HashSet<string> { "PORTFOLIO.READ" }));
        Assert.True(LiveAccess.IsAdministrator(admin));
        Assert.False(LiveAccess.IsAdministrator(reader));
    }

    [Theory]
    [InlineData("OWNER", true)]
    [InlineData("ACTION", true)]
    [InlineData("ESCALATE", true)]
    [InlineData("INFORM", false)]
    [InlineData(null, false)]
    public void Only_someone_who_owns_or_acts_on_a_finding_can_hand_it_on(string? cls, bool can) => Assert.Equal(can, FindingWorkflow.CanAssign(cls));

    [Fact]
    public void Text_must_be_present_when_required_short_and_free_of_control_characters()
    {
        Assert.NotNull(FindingWorkflow.TextProblem(null, true));
        Assert.NotNull(FindingWorkflow.TextProblem("   ", true));
        Assert.Null(FindingWorkflow.TextProblem(null, false));
        Assert.Null(FindingWorkflow.TextProblem("Called the vendor; back Tuesday.", true));
        Assert.Null(FindingWorkflow.TextProblem(new string('x', FindingWorkflow.MaxTextChars), true));
        Assert.NotNull(FindingWorkflow.TextProblem(new string('x', FindingWorkflow.MaxTextChars + 1), true));
        Assert.NotNull(FindingWorkflow.TextProblem("bad\atext", true));
        Assert.Null(FindingWorkflow.TextProblem("two\nlines", true));
    }

    [Theory]
    [InlineData("ACTIVE", "IN_PROGRESS")]
    [InlineData("ACKNOWLEDGED", "IN_PROGRESS")]
    [InlineData("REOPENED", "IN_PROGRESS")]
    [InlineData("QUALIFIED", "QUALIFIED")]
    [InlineData("MONITORING_RECOVERY", "MONITORING_RECOVERY")]
    [InlineData("RECOVERED", "RECOVERED")]
    public void Handing_a_finding_on_starts_the_work_only_where_that_makes_sense(string from, string to) => Assert.Equal(to, FindingWorkflow.StateAfterAssignment(from));

    private sealed class FakeCaller(string id, string user) : HubCallerContext
    {
        public bool Aborted { get; private set; }
        public override string ConnectionId { get; } = id;
        public override string? UserIdentifier { get; } = user;
        public override ClaimsPrincipal? User => null;
        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
        public override Microsoft.AspNetCore.Http.Features.IFeatureCollection Features { get; } = new Microsoft.AspNetCore.Http.Features.FeatureCollection();
        public override CancellationToken ConnectionAborted => CancellationToken.None;
        public override void Abort() => Aborted = true;
    }

    [Fact]
    public void A_connection_is_closed_when_its_token_ends_and_a_signed_out_person_loses_every_connection()
    {
        var registry = new MycroftConnections();
        var anna = Guid.NewGuid();
        var ben = Guid.NewGuid();
        var now = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
        var expired = new FakeCaller("c1", anna.ToString());
        var live = new FakeCaller("c2", anna.ToString());
        var other = new FakeCaller("c3", ben.ToString());
        registry.Add(expired, now.AddMinutes(-1));
        registry.Add(live, now.AddMinutes(10));
        registry.Add(other, now.AddMinutes(10));
        Assert.Equal(3, registry.Count);

        Assert.Equal(1, registry.AbortExpired(now));
        Assert.True(expired.Aborted);
        Assert.False(live.Aborted);
        Assert.Equal(2, registry.Count);

        Assert.Equal(1, registry.AbortUser(anna));
        Assert.True(live.Aborted);
        Assert.False(other.Aborted);
        registry.Remove("c3");
        Assert.Equal(0, registry.Count);
    }
}

/// <summary>Mycroft's finding workflow and change cursor over the API, and the hub's sign-in and addressing (M5).</summary>
public class MycroftLiveApiTests : IClassFixture<ApiFactory>
{
    private static readonly Regex InternalKey = new("\"\\w+Key\"\\s*:", RegexOptions.Compiled);
    private readonly ApiFactory _factory;
    private readonly Guid _colleague = Guid.Parse("c0000000-0000-0000-0000-0000000000c1");

    public MycroftLiveApiTests(ApiFactory factory)
    {
        _factory = factory;
        var r = _factory.MycroftFindings;
        r.ByUser.Clear(); r.Acknowledged.Clear(); r.Comments.Clear(); r.Assigned.Clear(); r.Colleagues.Clear();
        _factory.MycroftChanges.Rows.Clear();
        var facilities = _factory.Users.Get("demo.facilities").Id;
        var coo = _factory.Users.Get("demo.coo").Id;
        r.ByUser[facilities] = [FakeFindingReader.Row(FakeFindingReader.WorkOrderId, "OPS-001", "OPS001_CRITICAL_WORK_ORDER")];
        r.ByUser[coo] = [FakeFindingReader.Row(FakeFindingReader.LeasingId, "LEAS-001", "LEAS001_STAGE_AGING", "CRITICAL", cls: "INFORM")];
        r.Colleagues.Add(new MycroftPerson(_colleague, "A Colleague", "PROPERTY_MANAGER", "ACTION"));
    }

    private async Task<(HttpClient Http, string Token)> As(string who)
    {
        var c = _factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (c, token);
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();

    private static readonly Guid Own = FakeFindingReader.WorkOrderId;

    // ---- the finding screen's data ----

    [Fact]
    public async Task The_detail_says_how_the_finding_stands_for_the_reader_and_lists_colleagues_only_to_someone_who_can_hand_it_on()
    {
        var owner = await Data(await (await As("demo.facilities")).Http.GetAsync($"/api/v1/mycroft/findings/{Own}"));
        Assert.Equal("OWNER", owner.GetProperty("you").GetProperty("audienceClass").GetString());
        Assert.True(owner.GetProperty("you").GetProperty("canAssign").GetBoolean());
        Assert.Equal(_colleague, Assert.Single(owner.GetProperty("people").EnumerateArray()).GetProperty("userId").GetGuid());

        var informed = await Data(await (await As("demo.coo")).Http.GetAsync($"/api/v1/mycroft/findings/{FakeFindingReader.LeasingId}"));
        Assert.False(informed.GetProperty("you").GetProperty("canAssign").GetBoolean());
        Assert.Empty(informed.GetProperty("people").EnumerateArray());
    }

    [Fact]
    public async Task A_comment_is_saved_for_the_audience_and_an_empty_or_long_one_is_refused()
    {
        var http = (await As("demo.facilities")).Http;
        var ok = await http.PostAsJsonAsync($"/api/v1/mycroft/findings/{Own}/comments", new { text = "  Vendor called; back Tuesday.  " });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var saved = _factory.MycroftFindings.Comments.Single();
        Assert.Equal((Own, "Vendor called; back Tuesday."), (saved.Id, saved.Text));
        var detail = await Data(await http.GetAsync($"/api/v1/mycroft/findings/{Own}"));
        Assert.Equal("Vendor called; back Tuesday.", Assert.Single(detail.GetProperty("notes").EnumerateArray()).GetProperty("text").GetString());

        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync($"/api/v1/mycroft/findings/{Own}/comments", new { text = "   " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync($"/api/v1/mycroft/findings/{Own}/comments", new { text = new string('x', 501) })).StatusCode);
        Assert.Single(_factory.MycroftFindings.Comments);
    }

    [Fact]
    public async Task A_finding_that_is_not_theirs_cannot_be_commented_on_or_assigned()
    {
        var http = (await As("demo.facilities")).Http;
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsJsonAsync($"/api/v1/mycroft/findings/{FakeFindingReader.LeasingId}/comments", new { text = "hello" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsJsonAsync($"/api/v1/mycroft/findings/{FakeFindingReader.LeasingId}/assignments", new { assigneeId = _colleague })).StatusCode);
        Assert.Empty(_factory.MycroftFindings.Comments);
        Assert.Empty(_factory.MycroftFindings.Assigned);
    }

    [Fact]
    public async Task An_owner_hands_a_finding_to_someone_who_can_already_see_it_and_the_work_starts()
    {
        var http = (await As("demo.facilities")).Http;
        var res = await http.PostAsJsonAsync($"/api/v1/mycroft/findings/{Own}/assignments", new { assigneeId = _colleague, note = "Please chase the vendor." });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("IN_PROGRESS", (await Data(res)).GetProperty("state").GetString());
        Assert.Equal("Please chase the vendor.", _factory.MycroftFindings.Assigned.Single().Note);
    }

    [Fact]
    public async Task Handing_a_finding_to_a_person_outside_its_audience_or_naming_nobody_is_refused()
    {
        var http = (await As("demo.facilities")).Http;
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync($"/api/v1/mycroft/findings/{Own}/assignments", new { assigneeId = Guid.NewGuid() })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync($"/api/v1/mycroft/findings/{Own}/assignments", new { })).StatusCode);
        Assert.Empty(_factory.MycroftFindings.Assigned);
    }

    [Fact]
    public async Task Someone_who_is_only_informed_cannot_hand_a_finding_on()
    {
        var http = (await As("demo.coo")).Http;
        Assert.Equal(HttpStatusCode.Forbidden, (await http.PostAsJsonAsync($"/api/v1/mycroft/findings/{FakeFindingReader.LeasingId}/assignments", new { assigneeId = _colleague })).StatusCode);
    }

    [Fact]
    public async Task The_workflow_needs_the_read_permission()
    {
        var cfo = (await As("demo.cfo")).Http;
        Assert.Equal(HttpStatusCode.Forbidden, (await cfo.PostAsJsonAsync($"/api/v1/mycroft/findings/{Own}/comments", new { text = "hi" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cfo.PostAsJsonAsync($"/api/v1/mycroft/findings/{Own}/assignments", new { assigneeId = _colleague })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cfo.GetAsync("/api/v1/mycroft/changes")).StatusCode);
    }

    // ---- the change cursor ----

    [Fact]
    public async Task With_no_cursor_the_feed_is_empty_and_hands_back_a_starting_cursor()
    {
        var facilities = _factory.Users.Get("demo.facilities");
        _factory.MycroftChanges.Add(facilities.Id, facilities.PublicId, ChangeKinds.Opened, Own); // before the first look: not replayed
        var first = await (await As("demo.facilities")).Http.GetAsync("/api/v1/mycroft/changes");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var d = await Data(first);
        Assert.Empty(d.GetProperty("items").EnumerateArray());
        Assert.False(d.GetProperty("more").GetBoolean());
        Assert.True(ChangeCursor.TryDecode(d.GetProperty("cursor").GetString(), out var position));
        Assert.Equal(1, position);
    }

    [Fact]
    public async Task A_cursor_read_returns_only_the_callers_changes_since_the_cursor_and_loses_nothing_after_a_gap()
    {
        var facilities = _factory.Users.Get("demo.facilities");
        var coo = _factory.Users.Get("demo.coo");
        var http = (await As("demo.facilities")).Http;
        var start = (await Data(await http.GetAsync("/api/v1/mycroft/changes"))).GetProperty("cursor").GetString()!;

        // The connection was down while three things happened, one of them to someone else.
        _factory.MycroftChanges.Add(facilities.Id, facilities.PublicId, ChangeKinds.Opened, Own);
        _factory.MycroftChanges.Add(coo.Id, coo.PublicId, ChangeKinds.Opened, FakeFindingReader.LeasingId);
        _factory.MycroftChanges.Add(facilities.Id, facilities.PublicId, ChangeKinds.Worsened, Own);

        var res = await http.GetAsync($"/api/v1/mycroft/changes?after={Uri.EscapeDataString(start)}");
        var text = await res.Content.ReadAsStringAsync();
        Assert.False(InternalKey.IsMatch(text), "an internal key is exposed");
        var d = JsonDocument.Parse(text).RootElement.GetProperty("data");
        var items = d.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(new[] { ChangeKinds.Opened, ChangeKinds.Worsened }, items.Select(i => i.GetProperty("kind").GetString()).ToArray());
        Assert.All(items, i => Assert.Equal(Own, i.GetProperty("findingId").GetGuid()));

        // Asking again from the new cursor returns nothing new, and the cursor does not move.
        var next = d.GetProperty("cursor").GetString()!;
        var again = await Data(await http.GetAsync($"/api/v1/mycroft/changes?after={Uri.EscapeDataString(next)}"));
        Assert.Empty(again.GetProperty("items").EnumerateArray());
        Assert.Equal(next, again.GetProperty("cursor").GetString());
    }

    [Fact]
    public async Task A_large_backlog_is_returned_in_pages()
    {
        var facilities = _factory.Users.Get("demo.facilities");
        var http = (await As("demo.facilities")).Http;
        var start = (await Data(await http.GetAsync("/api/v1/mycroft/changes"))).GetProperty("cursor").GetString()!;
        for (var i = 0; i < 130; i++) _factory.MycroftChanges.Add(facilities.Id, facilities.PublicId, ChangeKinds.Updated, Own);
        var page1 = await Data(await http.GetAsync($"/api/v1/mycroft/changes?after={Uri.EscapeDataString(start)}"));
        Assert.Equal(100, page1.GetProperty("items").GetArrayLength());
        Assert.True(page1.GetProperty("more").GetBoolean());
        var page2 = await Data(await http.GetAsync($"/api/v1/mycroft/changes?after={Uri.EscapeDataString(page1.GetProperty("cursor").GetString()!)}"));
        Assert.Equal(30, page2.GetProperty("items").GetArrayLength());
        Assert.False(page2.GetProperty("more").GetBoolean());
    }

    [Theory]
    [InlineData("42")]
    [InlineData("garbage")]
    public async Task A_cursor_the_server_did_not_issue_is_a_bad_request(string cursor) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await (await As("demo.facilities")).Http.GetAsync($"/api/v1/mycroft/changes?after={cursor}")).StatusCode);

    // ---- the hub ----

    [Fact]
    public async Task The_hub_needs_a_token_and_accepts_it_in_the_query_string_only_for_hubs()
    {
        var anonymous = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync("/hubs/mycroft/negotiate?negotiateVersion=1", null)).StatusCode);

        var (_, token) = await As("demo.facilities");
        var res = await anonymous.PostAsync($"/hubs/mycroft/negotiate?negotiateVersion=1&access_token={Uri.EscapeDataString(token)}", null);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        // The query string works nowhere else: a normal endpoint still wants the header.
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync($"/api/v1/mycroft/changes?access_token={Uri.EscapeDataString(token)}")).StatusCode);
    }

    private HubConnection Connect(string token) => new HubConnectionBuilder()
        .WithUrl(new Uri(_factory.Server.BaseAddress, "/hubs/mycroft"), o =>
        {
            o.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            o.Transports = HttpTransportType.LongPolling;
            o.AccessTokenProvider = () => Task.FromResult<string?>(token);
        }).Build();

    [Fact]
    public async Task A_hint_reaches_the_person_it_is_for_and_nobody_else()
    {
        var facilities = _factory.Users.Get("demo.facilities");
        var (_, facilitiesToken) = await As("demo.facilities");
        var (_, cooToken) = await As("demo.coo");
        await using var mine = Connect(facilitiesToken);
        await using var theirs = Connect(cooToken);
        var received = new TaskCompletionSource<FindingHint>(TaskCreationOptions.RunContinuationsAsynchronously);
        var wrongPerson = 0;
        mine.On<FindingHint>(HubHints.FindingChanged, h => received.TrySetResult(h));
        theirs.On<FindingHint>(HubHints.FindingChanged, _ => Interlocked.Increment(ref wrongPerson));
        await mine.StartAsync();
        await theirs.StartAsync();

        var hub = _factory.Services.GetRequiredService<IHubContext<MycroftHub>>();
        await HintPusher.PushAsync(hub, [new ChangeRow { Key = 1, UserId = facilities.PublicId, Kind = ChangeKinds.Opened, FindingId = Own }], CancellationToken.None);

        var got = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal((Own, ChangeKinds.Opened), (got.FindingId, got.Kind));
        await Task.Delay(500);
        Assert.Equal(0, wrongPerson);
    }

    [Fact]
    public async Task The_data_administrator_hears_that_something_happened_and_an_ordinary_reader_does_not()
    {
        var facilities = _factory.Users.Get("demo.facilities");
        var (_, adminToken) = await As("demo.dataadmin");
        var (_, readerToken) = await As("demo.facilities");
        await using var admin = Connect(adminToken);
        await using var reader = Connect(readerToken);
        var adminHeard = new TaskCompletionSource<ActivityHint>(TaskCreationOptions.RunContinuationsAsynchronously);
        var readerHeard = 0;
        admin.On<ActivityHint>(HubHints.AdminActivity, h => adminHeard.TrySetResult(h));
        reader.On<ActivityHint>(HubHints.AdminActivity, _ => Interlocked.Increment(ref readerHeard));
        await admin.StartAsync();
        await reader.StartAsync();

        var hub = _factory.Services.GetRequiredService<IHubContext<MycroftHub>>();
        await HintPusher.PushAsync(hub, [new ChangeRow { Key = 1, UserId = facilities.PublicId, Kind = ChangeKinds.Worsened, FindingId = Own }], CancellationToken.None);

        Assert.Equal(ChangeKinds.Worsened, (await adminHeard.Task.WaitAsync(TimeSpan.FromSeconds(10))).Kind);
        await Task.Delay(500);
        Assert.Equal(0, readerHeard);
    }

    [Fact]
    public async Task A_resident_and_a_person_with_no_findings_access_are_closed_at_once()
    {
        foreach (var who in new[] { "demo.living.daily", "demo.cfo" })
        {
            var (_, token) = await As(who);
            await using var connection = Connect(token);
            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            connection.Closed += _ => { closed.TrySetResult(); return Task.CompletedTask; };
            try { await connection.StartAsync(); } catch (Exception) { closed.TrySetResult(); }
            await closed.Task.WaitAsync(TimeSpan.FromSeconds(10));
        }
    }
}
