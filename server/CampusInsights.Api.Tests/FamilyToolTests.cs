using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Family TA3: the tools of the five relationships. The hand-worked cases are in docs/tool-fixtures.md.</summary>
public class FamilyToolTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Route = "/api/v1/family/tools";
    private static readonly DateOnly Today = new(2026, 3, 2);

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static Task<HttpResponseMessage> Run(HttpClient c, string code) => c.PostAsJsonAsync($"{Route}/{code}/run", new { });

    [Theory]
    [InlineData("demo.family.guarantor", FamilyToolSpecs.Guarantor)]
    [InlineData("demo.family.payer", FamilyToolSpecs.Payer)]
    [InlineData("demo.family.emergency", FamilyToolSpecs.Emergency)]
    [InlineData("demo.family.supporter", FamilyToolSpecs.Supporter)]
    [InlineData("demo.family.delegate", FamilyToolSpecs.Delegate)]
    public async Task Each_relationship_is_listed_its_own_tools_and_each_runs(string who, string role)
    {
        var c = await As(who);
        var list = await c.GetAsync(Route);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var codes = (await JsonDocument.ParseAsync(await list.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("items").EnumerateArray().Select(t => t.GetProperty("code").GetString()!).ToList();
        Assert.Equal(FamilyToolSpecs.All.Where(t => t.Personas.Contains(role)).Select(t => t.Code), codes);
        foreach (var code in codes)
        {
            var r = await Run(c, code);
            Assert.True(r.StatusCode == HttpStatusCode.OK, $"{code}: {r.StatusCode}");
            var data = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data");
            var draft = data.TryGetProperty("draft", out var d) ? d.GetString() : null;
            Assert.False(draft is not null && (draft.Contains(FakeFamilyDelegateStore.Code, StringComparison.Ordinal)
                || System.Text.RegularExpressions.Regex.IsMatch(draft, "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-")), $"{code} writes a code or identifier");
        }
    }

    [Fact]
    public async Task Another_relationships_tool_is_not_found_and_other_apps_are_refused()
    {
        var c = await As("demo.family.emergency");
        Assert.Equal(HttpStatusCode.NotFound, (await Run(c, "family-due-by")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Run(await As("demo.family.supporter"), "family-pickup-card")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.living.daily")).GetAsync(Route)).StatusCode);
    }

    private static decimal? Value(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    private static FamilyChargesData Charges(params (decimal Amount, int Days)[] open) => new("PAYER", "Authorized payer", "P", Today, "USD", 0m,
        open.Select(x => new FamilyChargeData(Guid.NewGuid(), "C", "Charge", "", x.Amount, Today.AddDays(x.Days), x.Days < 0 ? FamilyMoneyRules.Overdue : FamilyMoneyRules.Due, x.Days, null, null, true, null, null, null)).ToList(),
        "", new DateTime(2026, 3, 2));

    [Fact]
    public void An_amount_pays_whole_charges_in_due_order()
    {
        var r = ToolCalculators.FamilyAmountCovers(Charges((300m, 20), (100m, -3), (250m, 5)), 400m);
        Assert.Equal(2m, Value(r, "covered"));
        Assert.Equal(50m, Value(r, "left"));
        Assert.Equal(250m, Value(r, "short"));
    }

    [Fact]
    public void Working_days_leave_weekends_out()
    {
        Assert.Equal(5, ToolCalculators.WorkingDaysUntil(Today, new DateOnly(2026, 3, 9)));
        Assert.Equal(0, ToolCalculators.WorkingDaysUntil(Today, Today));
    }

    [Fact]
    public void A_delay_is_counted_from_the_booked_time()
    {
        var arrival = new FamilyDelegateArrivalData("P", [], true, new FamilyAppointmentData(Today.AddDays(2), 540), null, "");
        Assert.Equal(90m, Value(ToolCalculators.FamilyDelayCheck(arrival, Today, Today.AddDays(2), "10:30"), "late"));
        Assert.Null(Value(ToolCalculators.FamilyDelayCheck(arrival, Today, Today.AddDays(2), null), "late"));
    }

    [Fact]
    public void A_policy_that_ends_before_the_guaranty_leaves_a_gap()
    {
        var tasks = new FamilyTasksData("GUARANTOR", "Guarantor", "P", Today, [],
            [new FamilyDocumentData(Guid.NewGuid(), FamilyTaskRules.InsuranceProof, "Proof", "", "SUBMITTED", "Submitted", null, new DateOnly(2026, 6, 1), false, false, null, null, null, null)], "");
        var guaranty = new FamilyGuarantyData("MATCHED", "", "P", new FamilyGuarantyRecordData("S", "Rent", 100m, Today, new DateOnly(2026, 6, 11), "ACTIVE", "Active", ""), [], "");
        Assert.Equal(10m, Value(ToolCalculators.FamilyInsuranceCover(tasks, guaranty), "gap"));
    }

    [Fact]
    public void A_question_with_a_long_number_gives_no_note()
    {
        var r = ToolCalculators.FamilyQuestionBuilder(FamilySupporterRules.CaseTopics, "P", "MOVE_IN", "My card 4111 1111 1111 1111 failed");
        Assert.Null(r.Draft);
    }
}
