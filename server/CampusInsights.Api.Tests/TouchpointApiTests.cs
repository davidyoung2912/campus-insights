using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>
/// Campus Living CL4: a resident reads and answers their own touchpoints, and cannot reach anyone else's. Runs the real pipeline over an in-memory store holding two residents' items.
/// </summary>
public class TouchpointApiTests : IClassFixture<ApiFactory>
{
    private const string Resident = "demo.living.daily";
    private readonly ApiFactory _factory;

    public TouchpointApiTests(ApiFactory factory)
    {
        _factory = factory;
        factory.Touchpoints.Reset(); // a new instance runs for every test, and the fixture is shared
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

    private static Task<HttpResponseMessage> Respond(HttpClient c, Guid id, object body) => c.PostAsJsonAsync($"/api/v1/living/touchpoints/{id}/respond", body);

    [Fact]
    public async Task A_resident_lists_only_their_own_touchpoints_with_what_waits_on_them_first()
    {
        var c = await As(Resident);
        var list = await Data(await c.GetAsync("/api/v1/living/touchpoints"));
        var items = list.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(6, items.Count);
        Assert.DoesNotContain(items, i => i.GetProperty("id").GetGuid() == FakeTouchpointStore.Foreign);
        Assert.Equal(3, list.GetProperty("counts").GetProperty("needsYou").GetInt32()); // the request, the acknowledgement and the pulse
        // Things waiting on the resident come first, the soonest due first.
        Assert.Equal(FakeTouchpointStore.Permission, items[0].GetProperty("id").GetGuid());
        Assert.True(items.Take(3).All(i => i.GetProperty("needsYou").GetBoolean()));
        Assert.True(items.Skip(3).All(i => !i.GetProperty("needsYou").GetBoolean()));
        var raw = list.GetRawText();
        Assert.DoesNotContain("Key\"", raw);
        Assert.DoesNotContain("residentId", raw, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task The_list_filters_by_kind_and_view_and_refuses_an_unknown_one()
    {
        var c = await As(Resident);
        var requests = (await Data(await c.GetAsync("/api/v1/living/touchpoints?kind=REQUEST"))).GetProperty("items").EnumerateArray().ToList();
        Assert.Single(requests);
        var done = (await Data(await c.GetAsync("/api/v1/living/touchpoints?view=done"))).GetProperty("items").EnumerateArray().ToList();
        Assert.Single(done);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/living/touchpoints?kind=NOPE")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/living/touchpoints?view=NOPE")).StatusCode);
    }

    [Fact]
    public async Task The_summary_counts_what_needs_the_resident_and_what_is_unopened()
    {
        var c = await As(Resident);
        var s = await Data(await c.GetAsync("/api/v1/living/touchpoints/summary"));
        Assert.Equal(3, s.GetProperty("needsYou").GetInt32());
        Assert.Equal(4, s.GetProperty("unseen").GetInt32()); // repair, permission, pulse and fire-alarm are still unopened
        Assert.Equal(3, s.GetProperty("top").GetArrayLength());
    }

    [Fact]
    public async Task Another_residents_touchpoint_and_an_unknown_one_are_both_not_found()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/living/touchpoints/{FakeTouchpointStore.Foreign}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/living/touchpoints/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Respond(c, FakeTouchpointStore.Foreign, new { action = "COMPLETE" })).StatusCode);
    }

    [Fact]
    public async Task An_acknowledgement_shows_its_exact_wording_and_version()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync($"/api/v1/living/touchpoints/{FakeTouchpointStore.Fire}"));
        Assert.Equal("1", d.GetProperty("ack").GetProperty("version").GetString());
        Assert.Contains("fire-alarm test", d.GetProperty("ack").GetProperty("text").GetString());
        Assert.Equal(["SEE", "ACKNOWLEDGE", "DISPUTE"], d.GetProperty("item").GetProperty("allowed").EnumerateArray().Select(a => a.GetString()).ToList());
    }

    [Fact]
    public async Task Opening_marks_an_item_seen_and_never_acknowledged_and_opening_twice_is_harmless()
    {
        var c = await As(Resident);
        var seen = await Data(await Respond(c, FakeTouchpointStore.Fire, new { action = "SEE" }));
        Assert.Equal("SEEN", seen.GetProperty("item").GetProperty("status").GetString());
        Assert.True(seen.GetProperty("item").GetProperty("needsYou").GetBoolean());
        var again = await Data(await Respond(c, FakeTouchpointStore.Fire, new { action = "SEE" }));
        Assert.Equal("SEEN", again.GetProperty("item").GetProperty("status").GetString());
        Assert.Equal(3, again.GetProperty("events").GetArrayLength()); // created, delivered, seen
    }

    [Fact]
    public async Task Acknowledging_needs_a_tick_and_the_version_that_was_shown_and_works_once()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.BadRequest, (await Respond(c, FakeTouchpointStore.Fire, new { action = "ACKNOWLEDGE", ackVersion = "1" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Respond(c, FakeTouchpointStore.Fire, new { action = "ACKNOWLEDGE", ackVersion = "1", confirmed = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Respond(c, FakeTouchpointStore.Fire, new { action = "ACKNOWLEDGE", ackVersion = "0", confirmed = true })).StatusCode);
        Assert.Equal("DELIVERED", (await Data(await c.GetAsync($"/api/v1/living/touchpoints/{FakeTouchpointStore.Fire}"))).GetProperty("item").GetProperty("status").GetString());
        var done = await Data(await Respond(c, FakeTouchpointStore.Fire, new { action = "ACKNOWLEDGE", ackVersion = "1", confirmed = true }));
        Assert.Equal("ACKNOWLEDGED", done.GetProperty("item").GetProperty("status").GetString());
        Assert.False(done.GetProperty("item").GetProperty("needsYou").GetBoolean());
        Assert.Equal("RESIDENT", done.GetProperty("events").EnumerateArray().Last().GetProperty("actor").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Respond(c, FakeTouchpointStore.Fire, new { action = "ACKNOWLEDGE", ackVersion = "1", confirmed = true })).StatusCode);
    }

    [Fact]
    public async Task A_dispute_needs_a_reason_and_leaves_the_item_open_for_staff()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.BadRequest, (await Respond(c, FakeTouchpointStore.Fire, new { action = "DISPUTE" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Respond(c, FakeTouchpointStore.Fire, new { action = "DISPUTE", reason = "no" })).StatusCode);
        var d = await Data(await Respond(c, FakeTouchpointStore.Fire, new { action = "DISPUTE", reason = "I was away that day." }));
        Assert.Equal("DISPUTED", d.GetProperty("item").GetProperty("status").GetString());
        Assert.Equal("I was away that day.", d.GetProperty("responseText").GetString());
        Assert.False(d.GetProperty("item").GetProperty("needsYou").GetBoolean());
        Assert.Empty(d.GetProperty("item").GetProperty("allowed").EnumerateArray());
        // It cannot now be acknowledged over the top: it waits on staff.
        Assert.Equal(HttpStatusCode.Conflict, (await Respond(c, FakeTouchpointStore.Fire, new { action = "ACKNOWLEDGE", ackVersion = "1", confirmed = true })).StatusCode);
    }

    [Fact]
    public async Task A_request_can_be_completed_declined_or_given_more_time_once()
    {
        var c = await As(Resident);
        var before = await Data(await c.GetAsync($"/api/v1/living/touchpoints/{FakeTouchpointStore.Permission}"));
        var extended = await Data(await Respond(c, FakeTouchpointStore.Permission, new { action = "EXTEND" }));
        Assert.Equal(before.GetProperty("item").GetProperty("daysToDue").GetInt32() + 7, extended.GetProperty("item").GetProperty("daysToDue").GetInt32());
        Assert.Equal("DELIVERED", extended.GetProperty("item").GetProperty("status").GetString());
        Assert.DoesNotContain(extended.GetProperty("item").GetProperty("allowed").EnumerateArray().Select(a => a.GetString()), a => a == "EXTEND");
        Assert.Equal(HttpStatusCode.Conflict, (await Respond(c, FakeTouchpointStore.Permission, new { action = "EXTEND" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Respond(c, FakeTouchpointStore.Permission, new { action = "DECLINE" })).StatusCode);
        var done = await Data(await Respond(c, FakeTouchpointStore.Permission, new { action = "COMPLETE" }));
        Assert.Equal("ACTIONED", done.GetProperty("item").GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await Respond(c, FakeTouchpointStore.Permission, new { action = "DECLINE", reason = "Changed my mind." })).StatusCode);
    }

    [Fact]
    public async Task A_pulse_takes_a_rating_from_one_to_five_or_is_skipped_and_a_notice_is_dismissed()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.BadRequest, (await Respond(c, FakeTouchpointStore.Pulse, new { action = "ANSWER" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Respond(c, FakeTouchpointStore.Pulse, new { action = "ANSWER", rating = 6 })).StatusCode);
        var answered = await Data(await Respond(c, FakeTouchpointStore.Pulse, new { action = "ANSWER", rating = 4 }));
        Assert.Equal("ANSWERED", answered.GetProperty("item").GetProperty("status").GetString());
        Assert.Equal(4, answered.GetProperty("rating").GetInt32());
        var dismissed = await Data(await Respond(c, FakeTouchpointStore.Outage, new { action = "DISMISS" }));
        Assert.Equal("CLOSED", dismissed.GetProperty("item").GetProperty("status").GetString());
        // A request cannot be dismissed, and an unknown action is refused.
        Assert.Equal(HttpStatusCode.Conflict, (await Respond(c, FakeTouchpointStore.Permission, new { action = "DISMISS" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Respond(c, FakeTouchpointStore.Permission, new { action = "WITHDRAW" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Respond(c, FakeTouchpointStore.Permission, new { action = "" })).StatusCode);
    }

    [Fact]
    public async Task Notification_choices_start_at_the_defaults_and_urgent_cannot_be_muted()
    {
        var c = await As(Resident);
        var start = await Data(await c.GetAsync("/api/v1/living/notification-preferences"));
        Assert.Equal(1320, start.GetProperty("quietStartMinute").GetInt32());
        Assert.Equal(420, start.GetProperty("quietEndMinute").GetInt32());
        Assert.Equal(20, start.GetProperty("preferences").GetArrayLength());
        var everythingOff = start.GetProperty("preferences").EnumerateArray()
            .Select(p => new { category = p.GetProperty("category").GetString(), channel = p.GetProperty("channel").GetString(), on = false }).ToList();
        var saved = await Data(await c.PutAsJsonAsync("/api/v1/living/notification-preferences", new { preferences = everythingOff, quietStartMinute = 1380, quietEndMinute = 480 }));
        var prefs = saved.GetProperty("preferences").EnumerateArray().ToList();
        Assert.All(prefs.Where(p => p.GetProperty("category").GetString() == "URGENT"), p => { Assert.True(p.GetProperty("on").GetBoolean()); Assert.True(p.GetProperty("locked").GetBoolean()); });
        Assert.False(prefs.Single(p => p.GetProperty("category").GetString() == "SERVICE" && p.GetProperty("channel").GetString() == "PUSH").GetProperty("on").GetBoolean());
        Assert.Equal(1380, saved.GetProperty("quietStartMinute").GetInt32());
        var read = await Data(await c.GetAsync("/api/v1/living/notification-preferences"));
        Assert.Equal(480, read.GetProperty("quietEndMinute").GetInt32());
    }

    [Fact]
    public async Task Notification_choices_refuse_an_unknown_category_or_channel_and_bad_quiet_hours()
    {
        var c = await As(Resident);
        var bad = await c.PutAsJsonAsync("/api/v1/living/notification-preferences", new { preferences = new[] { new { category = "NOPE", channel = "PUSH", on = true } }, quietStartMinute = 0, quietEndMinute = 60 });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var minutes = await c.PutAsJsonAsync("/api/v1/living/notification-preferences", new { preferences = Array.Empty<object>(), quietStartMinute = 1500, quietEndMinute = 60 });
        Assert.Equal(HttpStatusCode.BadRequest, minutes.StatusCode);
    }

    [Fact]
    public async Task The_delivery_log_says_what_would_have_been_sent_and_that_nothing_is()
    {
        var c = await As(Resident);
        var log = await Data(await c.GetAsync("/api/v1/living/delivery-log"));
        Assert.Contains("Nothing is sent", log.GetProperty("note").GetString());
        var entries = log.GetProperty("entries").EnumerateArray().ToList();
        Assert.Equal(6 * 4, entries.Count);
        Assert.All(entries.Where(e => e.GetProperty("channel").GetString() != "IN_APP"), e => Assert.True(e.GetProperty("simulated").GetBoolean()));
        // The urgent notice is sent on every channel, in or out of quiet hours.
        Assert.All(entries.Where(e => e.GetProperty("category").GetString() == "URGENT"), e => Assert.Equal("SENT", e.GetProperty("outcome").GetString()));
    }

    [Fact]
    public async Task Staff_cannot_reach_a_residents_touchpoints_and_a_sign_in_is_needed()
    {
        var staff = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/living/touchpoints")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync($"/api/v1/living/touchpoints/{FakeTouchpointStore.Repair}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Respond(staff, FakeTouchpointStore.Repair, new { action = "SEE" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/living/notification-preferences")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/living/touchpoints")).StatusCode);
    }
}
