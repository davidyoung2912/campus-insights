using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL8 over the real pipeline with in-memory stores: the readiness checklist, arrival slots and the inspection, and who may reach them.</summary>
public class MoveInApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Resident = "demo.living.daily";

    private async Task<HttpClient> As(string who)
    {
        factory.MoveIn.Reset();
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.Equal(expected, r.StatusCode);
        return (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();
    }

    private static JsonContent Act(string action, string? reference = null) => JsonContent.Create(new { action, referenceCode = reference });

    [Fact]
    public async Task Readiness_starts_empty_and_progress_follows_each_action()
    {
        var c = await As(Resident);
        var first = await Data(await c.GetAsync("/api/v1/living/readiness"));
        Assert.Equal(0, first.GetProperty("progress").GetProperty("done").GetInt32());
        Assert.Equal(7, first.GetProperty("progress").GetProperty("total").GetInt32());
        Assert.Equal(3, first.GetProperty("groups").GetArrayLength());

        var done = await Data(await c.PostAsync("/api/v1/living/readiness/confirm-details/act", Act("COMPLETE")));
        Assert.Equal(1, done.GetProperty("progress").GetProperty("done").GetInt32());
        Assert.Equal(14, done.GetProperty("progress").GetProperty("percent").GetInt32());
    }

    [Fact]
    public async Task A_document_goes_out_and_comes_back_with_a_simulated_receipt()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync("/api/v1/living/readiness/lease-signature/act", Act("COMPLETE"))).StatusCode);
        await Data(await c.PostAsync("/api/v1/living/readiness/lease-signature/act", Act("START")));
        var back = await Data(await c.PostAsync("/api/v1/living/readiness/lease-signature/act", Act("COMPLETE")));
        var item = back.GetProperty("groups").EnumerateArray().SelectMany(g => g.GetProperty("items").EnumerateArray()).Single(i => i.GetProperty("code").GetString() == "lease-signature");
        Assert.Equal("SUBMITTED", item.GetProperty("status").GetString());
        Assert.StartsWith("SIM-", item.GetProperty("referenceCode").GetString());
    }

    [Fact]
    public async Task A_bad_reference_is_a_field_error_and_a_good_one_is_kept_upper_case()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/v1/living/readiness/renters-insurance/act", Act("REFERENCE", "no"))).StatusCode);
        var ok = await Data(await c.PostAsync("/api/v1/living/readiness/renters-insurance/act", Act("REFERENCE", "pol-998877")));
        var item = ok.GetProperty("groups").EnumerateArray().SelectMany(g => g.GetProperty("items").EnumerateArray()).Single(i => i.GetProperty("code").GetString() == "renters-insurance");
        Assert.Equal("POL-998877", item.GetProperty("referenceCode").GetString());
    }

    [Fact]
    public async Task Finishing_every_required_item_records_the_readiness_milestone_and_a_reset_takes_it_back()
    {
        var c = await As(Resident);
        foreach (var t in new[] { "confirm-details", "emergency-contact", "read-handbook" }) await Data(await c.PostAsync($"/api/v1/living/readiness/{t}/act", Act("COMPLETE")));
        foreach (var d in new[] { "lease-signature", "payment-setup" })
        {
            await Data(await c.PostAsync($"/api/v1/living/readiness/{d}/act", Act("START")));
            await Data(await c.PostAsync($"/api/v1/living/readiness/{d}/act", Act("COMPLETE")));
        }
        await Data(await c.PostAsync("/api/v1/living/readiness/renters-insurance/act", Act("REFERENCE", "POL-1234")));
        var all = await Data(await c.PostAsync("/api/v1/living/readiness/guarantor/act", Act("REFERENCE", "GR-1234")));
        Assert.True(all.GetProperty("progress").GetProperty("ready").GetBoolean());
        Assert.Contains("READINESS_COMPLETE", factory.MoveIn.Milestones);
        await Data(await c.PostAsync("/api/v1/living/readiness/guarantor/act", Act("RESET")));
        Assert.DoesNotContain("READINESS_COMPLETE", factory.MoveIn.Milestones);
    }

    [Fact]
    public async Task An_unknown_item_or_action_is_refused()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync("/api/v1/living/readiness/nope/act", Act("COMPLETE"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/v1/living/readiness/confirm-details/act", Act("DANCE"))).StatusCode);
    }

    [Fact]
    public async Task Arrival_lists_slots_with_room_and_books_one_with_a_pass_code()
    {
        var c = await As(Resident);
        var a = await Data(await c.GetAsync("/api/v1/living/arrival"));
        var slots = a.GetProperty("slots").EnumerateArray().ToList();
        Assert.Equal(2, slots.Count);   // the past slot is not offered
        var full = slots.Single(s => s.GetProperty("id").GetGuid() == FakeMoveInStore.FullSlot);
        Assert.True(full.GetProperty("full").GetBoolean());
        Assert.Equal(2, slots.Single(s => s.GetProperty("id").GetGuid() == FakeMoveInStore.Open).GetProperty("remaining").GetInt32());

        var booked = await Data(await c.PostAsJsonAsync("/api/v1/living/arrival/booking", new { slotId = FakeMoveInStore.Open }));
        Assert.Matches("^FP-[A-Z2-9]{6}$", booked.GetProperty("booking").GetProperty("passCode").GetString());
        Assert.Equal(1, booked.GetProperty("slots").EnumerateArray().Count(s => s.GetProperty("mine").GetBoolean()));
    }

    [Fact]
    public async Task A_full_a_past_and_an_unknown_slot_are_refused_and_a_booking_can_be_cancelled()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/v1/living/arrival/booking", new { slotId = FakeMoveInStore.FullSlot })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/v1/living/arrival/booking", new { slotId = FakeMoveInStore.Past })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/api/v1/living/arrival/booking", new { slotId = Guid.NewGuid() })).StatusCode);
        await Data(await c.PostAsJsonAsync("/api/v1/living/arrival/booking", new { slotId = FakeMoveInStore.Open }));
        var after = await Data(await c.DeleteAsync("/api/v1/living/arrival/booking"));
        Assert.Equal(JsonValueKind.Null, after.GetProperty("booking").ValueKind);
    }

    [Fact]
    public async Task Inspection_is_answered_by_area_and_submitted_only_when_complete_then_locked()
    {
        var c = await As(Resident);
        var empty = await Data(await c.GetAsync("/api/v1/living/inspection"));
        Assert.Equal(8, empty.GetProperty("total").GetInt32());
        Assert.False(empty.GetProperty("canSubmit").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/v1/living/inspection/submit", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync("/api/v1/living/inspection/kitchen", new { condition = "DEFECT" })).StatusCode);

        string[] areas = ["entry-door", "walls-floor", "windows", "bedroom", "bathroom", "kitchen", "appliances", "lights-power"];
        JsonElement last = default;
        foreach (var a in areas) last = await Data(await c.PutAsJsonAsync($"/api/v1/living/inspection/{a}", a == "kitchen" ? new { condition = "DEFECT", note = (string?)"Tap drips", photoCode = (string?)"SAMPLE-LEAK" } : new { condition = "OK", note = (string?)null, photoCode = (string?)null }));
        Assert.True(last.GetProperty("canSubmit").GetBoolean());
        Assert.Equal(1, last.GetProperty("defects").GetInt32());
        var done = await Data(await c.PostAsync("/api/v1/living/inspection/submit", null));
        Assert.True(done.GetProperty("submitted").GetBoolean());
        Assert.Contains("INSPECTION_SUBMITTED", factory.MoveIn.Milestones);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PutAsJsonAsync("/api/v1/living/inspection/kitchen", new { condition = "OK" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync("/api/v1/living/inspection/submit", null)).StatusCode);
    }

    [Fact]
    public async Task Staff_cannot_reach_any_move_in_route()
    {
        var c = await As("demo.analyst");
        foreach (var path in new[] { "/api/v1/living/readiness", "/api/v1/living/arrival", "/api/v1/living/inspection" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync("/api/v1/living/readiness/confirm-details/act", Act("COMPLETE"))).StatusCode);
    }

    [Fact]
    public async Task Responses_carry_no_internal_keys()
    {
        var c = await As(Resident);
        await Data(await c.PostAsJsonAsync("/api/v1/living/arrival/booking", new { slotId = FakeMoveInStore.Open }));
        foreach (var path in new[] { "/api/v1/living/readiness", "/api/v1/living/arrival", "/api/v1/living/inspection" })
        {
            var text = await (await c.GetAsync(path)).Content.ReadAsStringAsync();
            Assert.DoesNotContain("Key\"", text);
            Assert.DoesNotContain("residentProfile", text, StringComparison.OrdinalIgnoreCase);
        }
    }
}
