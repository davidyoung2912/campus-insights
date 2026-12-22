using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL10b over the real pipeline with in-memory stores: events, announcements, the board, clubs, the packing list and bill split, and who may reach them.</summary>
public class CommunityLifeApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Resident = "demo.living.daily";
    private const string Base = "/api/v1/living/community";

    private async Task<HttpClient> As(string who)
    {
        factory.Community.Reset();
        factory.CommunityLife.Reset();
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

    private static JsonElement Find(JsonElement list, string title) => list.EnumerateArray().First(x => x.GetProperty("title").GetString() == title);

    // ---- Events -------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Events_show_their_status_and_the_places_left()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync($"{Base}/events"));
        var items = d.GetProperty("items");
        Assert.Equal("OPEN", Find(items, "Welcome pizza night").GetProperty("status").GetString());
        Assert.Equal(15, Find(items, "Welcome pizza night").GetProperty("spotsLeft").GetInt32());
        Assert.Equal("FULL", Find(items, "Cooking class").GetProperty("status").GetString());
        Assert.Equal("PAST", Find(items, "Quiz night").GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, Find(items, "Filler 0").GetProperty("spotsLeft").ValueKind);
    }

    [Fact]
    public async Task An_rsvp_keeps_your_own_dietary_needs_and_can_be_changed_or_cancelled()
    {
        var c = await As(Resident);
        var id = factory.CommunityLife.OpenEvent;
        var d = await Data(await c.PostAsJsonAsync($"{Base}/events/{id}/rsvp", new { diet = new[] { "VEGAN" } }));
        var e = Find(d.GetProperty("items"), "Welcome pizza night");
        Assert.Equal("GOING", e.GetProperty("status").GetString());
        Assert.Equal("VEGAN", e.GetProperty("myDiet")[0].GetString());
        var changed = await Data(await c.PostAsJsonAsync($"{Base}/events/{id}/rsvp", new { diet = new[] { "HALAL", "NUT_FREE" } }));
        Assert.Equal(2, Find(changed.GetProperty("items"), "Welcome pizza night").GetProperty("myDiet").GetArrayLength());
        var back = await Data(await c.DeleteAsync($"{Base}/events/{id}/rsvp"));
        Assert.Equal("OPEN", Find(back.GetProperty("items"), "Welcome pizza night").GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync($"{Base}/events/{id}/rsvp")).StatusCode);
    }

    [Fact]
    public async Task A_full_or_past_event_cannot_be_joined_and_an_unknown_diet_is_refused()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"{Base}/events/{factory.CommunityLife.FullEvent}/rsvp", new { diet = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"{Base}/events/{factory.CommunityLife.PastEvent}/rsvp", new { diet = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PostAsJsonAsync($"{Base}/events/{factory.CommunityLife.OpenEvent}/rsvp", new { diet = new[] { "PALEO" } })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync($"{Base}/events/{Guid.NewGuid()}/rsvp", new { diet = Array.Empty<string>() })).StatusCode);
    }

    [Fact]
    public async Task Only_six_places_can_be_held_at_once()
    {
        var c = await As(Resident);
        foreach (var e in factory.CommunityLife.Events.Where(e => e.Title.StartsWith("Filler")))
            await Data(await c.PostAsJsonAsync($"{Base}/events/{e.Id}/rsvp", new { diet = Array.Empty<string>() }));
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"{Base}/events/{factory.CommunityLife.OpenEvent}/rsvp", new { diet = Array.Empty<string>() })).StatusCode);
    }

    // ---- Announcements ------------------------------------------------------------------------------------------

    [Fact]
    public async Task Announcements_mark_old_ones_as_earlier_but_never_a_pinned_one()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync($"{Base}/announcements"));
        Assert.Equal(1, d.GetProperty("earlier").GetInt32());
        Assert.False(Find(d.GetProperty("items"), "Fire drill").GetProperty("earlier").GetBoolean());
        Assert.True(Find(d.GetProperty("items"), "Old news").GetProperty("earlier").GetBoolean());
    }

    // ---- Board --------------------------------------------------------------------------------------------------

    [Fact]
    public async Task The_board_hides_posts_that_are_not_approved_and_never_names_an_author()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync($"{Base}/board"));
        Assert.Equal(1, d.GetProperty("items").GetArrayLength());
        Assert.DoesNotContain("Hidden", d.GetRawText());
        Assert.DoesNotContain("author", d.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_new_post_waits_for_the_property_team_until_a_demonstration_approval()
    {
        var c = await As(Resident);
        var d = await Data(await c.PostAsJsonAsync($"{Base}/board", new { category = "LOST", title = "Grey umbrella", body = "Lost near the bike store on Monday." }));
        var mine = Find(d.GetProperty("items"), "Grey umbrella");
        Assert.Equal("PENDING", mine.GetProperty("state").GetString());
        Assert.False(mine.GetProperty("canResolve").GetBoolean());
        Assert.True(mine.GetProperty("canDemoApprove").GetBoolean());
        var id = mine.GetProperty("id").GetString();
        var live = await Data(await c.PostAsync($"{Base}/board/{id}/demo-approve", null));
        Assert.Equal("PUBLISHED", Find(live.GetProperty("items"), "Grey umbrella").GetProperty("state").GetString());
        var done = await Data(await c.PostAsync($"{Base}/board/{id}/resolve", null));
        Assert.Equal("RESOLVED", Find(done.GetProperty("items"), "Grey umbrella").GetProperty("state").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync($"{Base}/board/{id}/resolve", null)).StatusCode);
    }

    [Theory]
    [InlineData("Email me at a@b.com about it")]
    [InlineData("Ring 555 123 4567 after six")]
    [InlineData("Hm")]
    public async Task A_post_with_an_address_or_a_number_or_too_little_is_refused_with_422(string body)
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PostAsJsonAsync($"{Base}/board", new { category = "ASK", title = "A question", body })).StatusCode);
    }

    [Fact]
    public async Task Only_three_posts_can_be_open_at_a_time()
    {
        var c = await As(Resident);
        for (var i = 0; i < 3; i++) await Data(await c.PostAsJsonAsync($"{Base}/board", new { category = "ASK", title = $"Question {i}", body = "Does anyone know the bin day?" }));
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"{Base}/board", new { category = "ASK", title = "One too many", body = "Does anyone know the bin day?" })).StatusCode);
    }

    [Fact]
    public async Task A_neighbours_post_can_be_reported_once_and_enough_reports_hold_it()
    {
        var c = await As(Resident);
        var id = factory.CommunityLife.NeighbourPost;
        var held = await Data(await c.PostAsJsonAsync($"{Base}/board/{id}/report", new { reason = "SPAM" }));
        Assert.Equal(0, held.GetProperty("items").GetArrayLength()); // held out of view straight away in the fixture (one other report)
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync($"{Base}/board/{id}/report", new { reason = "SPAM" })).StatusCode);
    }

    [Fact]
    public async Task A_report_needs_a_reason_from_the_list()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PostAsJsonAsync($"{Base}/board/{factory.CommunityLife.NeighbourPost}/report", new { reason = "BORING" })).StatusCode);
    }

    // ---- Clubs --------------------------------------------------------------------------------------------------

    [Fact]
    public async Task A_club_can_be_joined_once_and_left()
    {
        var c = await As(Resident);
        var id = factory.CommunityLife.Clubs[0].Id;
        var d = await Data(await c.PostAsync($"{Base}/clubs/{id}/join", null));
        Assert.Equal(1, d.GetProperty("joined").GetInt32());
        Assert.Equal(9, d.GetProperty("items").EnumerateArray().First(x => x.GetProperty("code").GetString() == "CHESS").GetProperty("members").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"{Base}/clubs/{id}/join", null)).StatusCode);
        var left = await Data(await c.DeleteAsync($"{Base}/clubs/{id}/join"));
        Assert.Equal(0, left.GetProperty("joined").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync($"{Base}/clubs/{id}/join")).StatusCode);
    }

    // ---- Packing list -------------------------------------------------------------------------------------------

    [Fact]
    public async Task The_packing_list_shows_who_claimed_what_and_a_claim_can_only_be_released_by_its_owner()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync("/api/v1/living/household/packing"));
        var kettle = d.GetProperty("items").EnumerateArray().First(x => x.GetProperty("code").GetString() == "KETTLE");
        Assert.Equal("Ines", kettle.GetProperty("claimedBy").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync("/api/v1/living/household/packing/KETTLE/claim", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.DeleteAsync("/api/v1/living/household/packing/KETTLE/claim")).StatusCode);

        var mine = await Data(await c.PostAsync("/api/v1/living/household/packing/VACUUM/claim", null));
        var vac = mine.GetProperty("items").EnumerateArray().First(x => x.GetProperty("code").GetString() == "VACUUM");
        Assert.True(vac.GetProperty("mine").GetBoolean());
        Assert.Equal("You", vac.GetProperty("claimedBy").GetString());
        var freed = await Data(await c.DeleteAsync("/api/v1/living/household/packing/VACUUM/claim"));
        Assert.Equal(JsonValueKind.Null, freed.GetProperty("items").EnumerateArray().First(x => x.GetProperty("code").GetString() == "VACUUM").GetProperty("claimedBy").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync("/api/v1/living/household/packing/NOPE/claim", null)).StatusCode);
    }

    // ---- Bills --------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Bills_split_equally_and_say_who_pays_whom_without_naming_a_roommate_who_has_not_shared()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync("/api/v1/living/household/bills"));
        Assert.Equal(60m, d.GetProperty("total").GetDecimal());
        var people = d.GetProperty("people").EnumerateArray().ToList();
        Assert.Equal(new[] { "You", "Ines", "Roommate 3" }, people.Select(p => p.GetProperty("name").GetString()).ToArray());
        Assert.Equal(40m, people[1].GetProperty("net").GetDecimal());
        Assert.Equal(-20m, people[0].GetProperty("net").GetDecimal());
        var settle = d.GetProperty("settle").EnumerateArray().ToList();
        Assert.Equal(2, settle.Count);
        Assert.True(settle[0].GetProperty("fromMe").GetBoolean());
        Assert.Equal("Ines", settle[0].GetProperty("to").GetString());
        Assert.DoesNotContain("Tess", d.GetRawText());
    }

    [Fact]
    public async Task Adding_a_bill_you_paid_changes_the_balances_and_you_can_remove_only_your_own()
    {
        var c = await As(Resident);
        var d = await Data(await c.PostAsJsonAsync("/api/v1/living/household/bills", new { kind = "GROCERIES", amount = 30.00m }));
        Assert.Equal(90m, d.GetProperty("total").GetDecimal());
        var mine = d.GetProperty("items").EnumerateArray().First(x => x.GetProperty("mine").GetBoolean());
        var theirs = d.GetProperty("items").EnumerateArray().First(x => !x.GetProperty("mine").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync($"/api/v1/living/household/bills/{theirs.GetProperty("id").GetString()}")).StatusCode);
        var after = await Data(await c.DeleteAsync($"/api/v1/living/household/bills/{mine.GetProperty("id").GetString()}"));
        Assert.Equal(60m, after.GetProperty("total").GetDecimal());
    }

    [Theory]
    [InlineData("INTERNET", 0)]
    [InlineData("INTERNET", -5)]
    [InlineData("INTERNET", 5000)]
    [InlineData("INTERNET", 10.001)]
    [InlineData("NOPE", 10)]
    public async Task A_bad_bill_is_refused_with_422(string kind, double amount)
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PostAsJsonAsync("/api/v1/living/household/bills", new { kind, amount })).StatusCode);
    }

    [Fact]
    public async Task A_bill_dated_in_the_future_is_refused()
    {
        var c = await As(Resident);
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(5).ToString("yyyy-MM-dd");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PostAsJsonAsync("/api/v1/living/household/bills", new { kind = "WATER", amount = 12.5m, date = tomorrow })).StatusCode);
    }

    // ---- Access -------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("/api/v1/living/community/events")]
    [InlineData("/api/v1/living/community/announcements")]
    [InlineData("/api/v1/living/community/board")]
    [InlineData("/api/v1/living/community/clubs")]
    [InlineData("/api/v1/living/household/packing")]
    [InlineData("/api/v1/living/household/bills")]
    public async Task A_staff_account_cannot_reach_community_life(string url)
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Nothing_here_carries_an_internal_key_or_an_author()
    {
        var c = await As(Resident);
        foreach (var url in new[] { $"{Base}/events", $"{Base}/announcements", $"{Base}/board", $"{Base}/clubs", "/api/v1/living/household/packing", "/api/v1/living/household/bills" })
        {
            var text = (await Data(await c.GetAsync(url))).GetRawText();
            Assert.DoesNotContain("Key\"", text);
            Assert.DoesNotContain("profile", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task Event_interests_are_saved_and_mark_matching_events_and_only_listed_kinds_are_taken()
    {
        var c = await As("demo.living.daily");
        var saved = await Data(await c.PutAsJsonAsync($"{Base}/interests", new { kinds = new[] { "FOOD" } }));
        Assert.All(saved.GetProperty("items").EnumerateArray(), e => Assert.Equal(e.GetProperty("kind").GetString() == "FOOD", e.GetProperty("interested").GetBoolean()));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"{Base}/interests", new { kinds = new[] { "SPORT" } })).StatusCode);
    }
}
