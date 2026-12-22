using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL9 over the real pipeline with in-memory stores: balance, requests, parcels, guest passes and amenities, and who may reach them.</summary>
public class DailyApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Resident = "demo.living.daily";

    private async Task<HttpClient> As(string who)
    {
        factory.Daily.Reset();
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

    private static JsonContent Request(string description = "The bedroom heater clicks but stays cold.", string category = "HEATING_COOLING") =>
        JsonContent.Create(new { category, description, permissionToEnter = true, hasPets = false, photoCode = (string?)null });

    [Fact]
    public async Task The_balance_adds_open_charges_by_status_and_never_counts_a_paid_one()
    {
        var c = await As(Resident);
        var b = await Data(await c.GetAsync("/api/v1/living/balance"));
        Assert.Equal(1000m, b.GetProperty("overdue").GetDecimal());
        Assert.Equal(1020m, b.GetProperty("due").GetDecimal()); // 1000 overdue + 20 open on the charge due today
        Assert.Equal(1000m, b.GetProperty("upcoming").GetDecimal());
        var lines = b.GetProperty("lines").EnumerateArray().ToList();
        Assert.Equal(4, lines.Count);
        Assert.Equal(0m, lines.Single(l => l.GetProperty("status").GetString() == "PAID").GetProperty("open").GetDecimal());
        Assert.False(string.IsNullOrWhiteSpace(b.GetProperty("handOffNote").GetString()));
    }

    [Fact]
    public async Task A_request_is_checked_saved_and_listed_with_an_estimated_window()
    {
        var c = await As(Resident);
        var bad = await c.PostAsync("/api/v1/living/requests", Request("short"));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var ok = await Data(await c.PostAsync("/api/v1/living/requests", Request()));
        var item = ok.GetProperty("items").EnumerateArray().Single();
        Assert.Equal("RECEIVED", item.GetProperty("status").GetString());
        Assert.NotEqual(item.GetProperty("windowFrom").GetString(), item.GetProperty("created").GetString());
        Assert.Single(ok.GetProperty("suggestions").EnumerateArray());
        Assert.Equal(8, ok.GetProperty("categories").GetArrayLength());
    }

    [Fact]
    public async Task A_request_moves_along_and_can_be_rated_once_only_when_done()
    {
        var c = await As(Resident);
        var made = await Data(await c.PostAsync("/api/v1/living/requests", Request()));
        var id = made.GetProperty("items")[0].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"/api/v1/living/requests/{id}/rate", new { rating = 5, note = (string?)null })).StatusCode);
        for (var i = 0; i < 3; i++) await Data(await c.PostAsync($"/api/v1/living/requests/{id}/advance", null));
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/v1/living/requests/{id}/advance", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"/api/v1/living/requests/{id}/rate", new { rating = 9, note = (string?)null })).StatusCode);
        var rated = await Data(await c.PostAsJsonAsync($"/api/v1/living/requests/{id}/rate", new { rating = 2, note = "Took longer than said" }));
        var item = rated.GetProperty("items")[0];
        Assert.Equal(2, item.GetProperty("rating").GetInt32());
        Assert.True(item.GetProperty("followUp").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"/api/v1/living/requests/{id}/rate", new { rating = 5, note = (string?)null })).StatusCode);
    }

    [Fact]
    public async Task An_unknown_request_is_not_found()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync($"/api/v1/living/requests/{Guid.NewGuid()}/advance", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync($"/api/v1/living/requests/{Guid.NewGuid()}/rate", new { rating = 5, note = (string?)null })).StatusCode);
    }

    [Fact]
    public async Task A_waiting_parcel_shows_its_code_and_a_collected_one_does_not()
    {
        var c = await As(Resident);
        var list = await Data(await c.GetAsync("/api/v1/living/packages"));
        Assert.Equal(2, list.GetProperty("waiting").GetInt32());
        var old = list.GetProperty("items").EnumerateArray().Single(p => p.GetProperty("id").GetString() == FakeDailyStore.OldParcel.ToString());
        Assert.True(old.GetProperty("collectSoon").GetBoolean());
        Assert.Equal("PK-BBBBBB", old.GetProperty("pickupCode").GetString());
        var after = await Data(await c.PostAsync($"/api/v1/living/packages/{FakeDailyStore.OldParcel}/collect", null));
        Assert.Equal(1, after.GetProperty("waiting").GetInt32());
        var done = after.GetProperty("items").EnumerateArray().Single(p => p.GetProperty("id").GetString() == FakeDailyStore.OldParcel.ToString());
        Assert.Equal("COLLECTED", done.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, done.GetProperty("pickupCode").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync($"/api/v1/living/packages/{FakeDailyStore.OldParcel}/collect", null)).StatusCode);
    }

    [Fact]
    public async Task Guest_passes_stop_at_three_active_and_a_cancelled_pass_frees_a_place()
    {
        var c = await As(Resident);
        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        string? first = null;
        for (var i = 0; i < 3; i++)
        {
            var g = await Data(await c.PostAsJsonAsync("/api/v1/living/guests", new { guestName = "Dana", visitDate = today, nights = 1 }));
            first ??= g.GetProperty("items")[0].GetProperty("id").GetString();
        }
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/v1/living/guests", new { guestName = "Dana", visitDate = today, nights = 1 })).StatusCode);
        var left = await Data(await c.DeleteAsync($"/api/v1/living/guests/{first}"));
        Assert.Equal(2, left.GetProperty("active").GetInt32());
        await Data(await c.PostAsJsonAsync("/api/v1/living/guests", new { guestName = "Leo", visitDate = today, nights = 2 }));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/living/guests", new { guestName = "Leo", visitDate = today, nights = 3 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync($"/api/v1/living/guests/{first}")).StatusCode);
    }

    private static string Soon(int days) => DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days).ToString("yyyy-MM-dd");

    [Fact]
    public async Task An_amenity_slot_books_once_a_day_fills_up_and_is_cancelled_by_its_public_id()
    {
        var c = await As(Resident);
        var listed = await Data(await c.GetAsync("/api/v1/living/amenities"));
        Assert.Equal(2, listed.GetProperty("amenities").GetArrayLength());
        Assert.Equal(8, listed.GetProperty("amenities")[0].GetProperty("days").GetArrayLength());

        var booked = await Data(await c.PostAsJsonAsync("/api/v1/living/amenities/bookings", new { amenityId = FakeDailyStore.StudyRoom, date = Soon(2), startMinute = 600 }));
        var mine = booked.GetProperty("bookings").EnumerateArray().Single();
        Assert.Equal("BOOKED", mine.GetProperty("status").GetString());
        Assert.Equal(660, mine.GetProperty("endMinute").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/v1/living/amenities/bookings", new { amenityId = FakeDailyStore.StudyRoom, date = Soon(2), startMinute = 660 })).StatusCode); // same amenity, same day
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/api/v1/living/amenities/bookings", new { amenityId = FakeDailyStore.StudyRoom, date = Soon(3), startMinute = 30 })).StatusCode); // not a slot
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/living/amenities/bookings", new { amenityId = FakeDailyStore.Gym, date = Soon(9), startMinute = 600 })).StatusCode); // too far ahead

        var cancelled = await Data(await c.DeleteAsync($"/api/v1/living/amenities/bookings/{mine.GetProperty("id").GetString()}"));
        Assert.Equal("CANCELLED", cancelled.GetProperty("bookings").EnumerateArray().Single().GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await c.DeleteAsync($"/api/v1/living/amenities/bookings/{mine.GetProperty("id").GetString()}")).StatusCode);
    }

    [Fact]
    public async Task At_most_three_upcoming_bookings_are_held()
    {
        var c = await As(Resident);
        for (var d = 1; d <= 3; d++) await Data(await c.PostAsJsonAsync("/api/v1/living/amenities/bookings", new { amenityId = FakeDailyStore.Gym, date = Soon(d), startMinute = 600 }));
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/v1/living/amenities/bookings", new { amenityId = FakeDailyStore.Gym, date = Soon(4), startMinute = 600 })).StatusCode);
    }

    [Fact]
    public async Task Staff_are_turned_away_and_a_signed_out_caller_is_not_let_in_and_no_internal_key_leaks()
    {
        var staff = await As("demo.analyst");
        foreach (var route in new[] { "balance", "requests", "packages", "guests", "amenities" })
            Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync($"/api/v1/living/{route}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/v1/living/balance")).StatusCode);

        var c = await As(Resident);
        await c.PostAsync("/api/v1/living/requests", Request());
        var all = string.Concat(await Task.WhenAll(new[] { "balance", "requests", "packages", "guests", "amenities" }.Select(async r => await (await c.GetAsync($"/api/v1/living/{r}")).Content.ReadAsStringAsync())));
        foreach (var banned in new[] { "Key\"", "profileKey", "accountKey", "residentProfile" }) Assert.DoesNotContain(banned, all, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_request_keeps_urgency_and_takes_notes_and_one_still_not_fixed()
    {
        var c = await As(Resident);
        var made = await Data(await c.PostAsJsonAsync("/api/v1/living/requests", new { category = "PLUMBING", description = "The bathroom tap will not stop dripping.", permissionToEnter = true, hasPets = false, urgency = "SOON", location = "BATHROOM", contact = "EMAIL" }));
        var item = made.GetProperty("items")[0];
        var id = item.GetProperty("id").GetString();
        Assert.Equal("Bathroom", item.GetProperty("locationLabel").GetString());
        Assert.Equal("By email", item.GetProperty("contactLabel").GetString());
        var noted = await Data(await c.PostAsJsonAsync($"/api/v1/living/requests/{id}/notes", new { kind = "CLARIFY", text = "It is the cold tap." }));
        Assert.Single(noted.GetProperty("items")[0].GetProperty("notes").EnumerateArray());
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"/api/v1/living/requests/{id}/still-not-fixed", new { reason = "It still drips all night." })).StatusCode);
        for (var i = 0; i < 3; i++) await Data(await c.PostAsync($"/api/v1/living/requests/{id}/advance", null));
        var reopened = await Data(await c.PostAsJsonAsync($"/api/v1/living/requests/{id}/still-not-fixed", new { reason = "It still drips all night." }));
        Assert.Equal("OPEN", reopened.GetProperty("items")[0].GetProperty("recovery").GetProperty("status").GetString());
        Assert.False(reopened.GetProperty("items")[0].GetProperty("canReopen").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"/api/v1/living/requests/{id}/still-not-fixed", new { reason = "It still drips all night." })).StatusCode);
    }

    [Fact]
    public async Task A_parcel_problem_is_reported_once_while_it_is_open()
    {
        var c = await As(Resident);
        var path = $"/api/v1/living/packages/{FakeDailyStore.Parcel}/issue";
        var data = await Data(await c.PostAsJsonAsync(path, new { code = "DAMAGED", note = "One corner is crushed." }));
        Assert.Contains(data.GetProperty("items").EnumerateArray(), p => p.GetProperty("issue").ValueKind == JsonValueKind.Object && !p.GetProperty("canReport").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync(path, new { code = "MISSING" })).StatusCode);
    }
}
