using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living TA1: the resident's tools. The hand-worked cases are in docs/tool-fixtures.md.</summary>
public class LivingToolTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly DateOnly Today = new(2026, 3, 2);

    private async Task<HttpClient> As(string who)
    {
        factory.Daily.Reset();
        factory.Touchpoints.Reset();
        factory.MoveOut.Reset();
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static Task<HttpResponseMessage> Run(HttpClient c, string code) => c.PostAsJsonAsync($"/api/v1/living/tools/{code}/run", new { });

    [Fact]
    public async Task Every_resident_tool_runs_as_the_resident_and_gives_no_identifier_in_its_text()
    {
        var c = await As("demo.living.daily");
        foreach (var tool in AppToolCatalog.For(AppToolAudiences.Living))
        {
            var r = await Run(c, tool.Code);
            Assert.True(r.StatusCode == HttpStatusCode.OK, $"{tool.Code}: {r.StatusCode}");
            var data = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data");
            Assert.Equal(tool.Code, data.GetProperty("code").GetString());
            var draft = data.TryGetProperty("draft", out var d) ? d.GetString() : null;
            Assert.False(draft is not null && System.Text.RegularExpressions.Regex.IsMatch(draft, "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-"), $"{tool.Code} writes an identifier");
        }
    }

    [Fact]
    public async Task Staff_are_refused_and_an_unknown_tool_is_not_found()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await Run(await As("demo.coo"), "living-my-week")).StatusCode);
        var c = await As("demo.living.daily");
        Assert.Equal(HttpStatusCode.NotFound, (await Run(c, "monthly-cost")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Run(c, "pace-target")).StatusCode);
    }

    private static decimal? Value(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    private static ChargeLineData Charge(string type, int inDays, decimal open, string status) => new(type, type, Today.AddDays(inDays), open, 0m, open, status, "");

    [Fact]
    public void Due_by_a_date_adds_what_is_open_up_to_that_day()
    {
        var balance = new BalanceData(Today, 0m, 0m, 0m, [Charge("RENT", -3, 800m, "OVERDUE"), Charge("UTILITY", 10, 45.50m, "UPCOMING"), Charge("RENT", 20, 800m, "UPCOMING")], "");
        var r = ToolCalculators.LivingDueBy(Today, balance, null);
        Assert.Equal(845.50m, Value(r, "total"));
        Assert.Equal(800m, Value(r, "overdue"));
        Assert.Equal(2m, Value(r, "charges"));
    }

    [Fact]
    public void Leave_by_takes_the_journey_and_spare_time_off_the_booked_time()
    {
        var arrival = new ArrivalData(Today.AddDays(10), 10, Today, 30, new ArrivalBookingData(Guid.Empty, Today.AddDays(10), 9 * 60, 10 * 60, "X", 9 * 60 + 30), [], "");
        Assert.Equal("Leave by 07:00 on 12 Mar 2026.", ToolCalculators.LivingLeaveBy(arrival, 90, 30).Summary);
        Assert.Null(Value(ToolCalculators.LivingLeaveBy(arrival with { Booking = null }, 90, 30), "days"));
    }

    [Fact]
    public void Safety_words_point_to_emergency_services_before_any_category()
    {
        var r = ToolCalculators.LivingSuggestCategory("I smell gas by the oven");
        Assert.Equal(RequestDetailRules.EmergencyNote, r.Summary);
        Assert.Equal("Internet or cable, routine. You choose in the form.", ToolCalculators.LivingSuggestCategory("The wifi keeps dropping").Summary);
    }

    [Fact]
    public void Overlaps_are_counted_and_touching_times_are_not()
    {
        var r = ToolCalculators.LivingClashCheck([new(Today, 600, 660, "A"), new(Today, 630, 690, "B"), new(Today, 690, 720, "C")]);
        Assert.Equal(1m, Value(r, "clashes"));
    }

    [Fact]
    public void The_calendar_file_escapes_its_text()
    {
        var r = ToolCalculators.LivingCalendarFile([new(Today, 9 * 60, 10 * 60, "Tea, cake")], new DateTime(2026, 3, 2, 8, 0, 0, DateTimeKind.Utc));
        Assert.Contains("DTSTART:20260302T090000", r.Draft);
        Assert.Contains(@"SUMMARY:Tea\, cake", r.Draft);
    }

    [Theory]
    [InlineData(23 * 60, true)]
    [InlineData(6 * 60, true)]
    [InlineData(7 * 60, false)]
    [InlineData(12 * 60, false)]
    public void Quiet_hours_may_run_over_midnight(int minute, bool quiet) => Assert.Equal(quiet, ToolCalculators.InQuietHours(minute, 22 * 60, 7 * 60));

    [Fact]
    public void Settle_up_messages_name_nobody()
    {
        var bills = new BillsData(true, [], [], [new BillTransferData("Priya", "Sam", 12.5m, true, false)], 25m, [], 2000m, 60, "");
        var r = ToolCalculators.LivingSettleUp(bills);
        Assert.Equal(12.5m, Value(r, "iOwe"));
        Assert.DoesNotContain("Sam", r.Draft);
    }
}
