using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Tests;

/// <summary>The demonstration questions, read with no model and no key (docs/datascope-plan.md, DS7).</summary>
public class DataScopeAskTests
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    private static readonly IReadOnlyList<AskMember> Members =
        [new("CATEGORY", "HVAC", "HVAC"), new("CATEGORY", "PLUMBING", "PLUMBING"), new("PROPERTY", "a1a1a1a1-0000-0000-0000-000000000001", "Alder House")];

    private static AskResult Ask(string question, AnalysisSpec? current = null) =>
        QuestionReader.Parse(question, DataScopeRegistry.Datasets, DataScopeRegistry.Datasets.ToDictionary(d => d.Code, _ => Members), current, Today);

    [Theory]
    [InlineData("Work orders by vendor, only HVAC, since June", "WORK", "ORDERS", "VENDOR")]
    [InlineData("Operating expense by account against budget", "RESULTS", "EXPENSE", "ACCOUNT")]
    [InlineData("NOI by property against budget", "RESULTS", "NOI", "PROPERTY")]
    [InlineData("Top 5 vendors by cost", "WORK", "COST", "VENDOR")]
    [InlineData("Days to turn by property over the last 6 months", "TURNS", "DAYS", "PROPERTY")]
    [InlineData("Leased so far by lead source", "FUNNEL", "LEASE_RATE", "SOURCE")]
    [InlineData("Physical occupancy by region", "OCCUPANCY", "PHYSICAL", "REGION")]
    [InlineData("Past due by age of balance", "RECEIVABLES", "PAST_DUE", "AGING")]
    [InlineData("Repeat visit rate by trade", "WORK", "REPEAT_RATE", "CATEGORY")]
    [InlineData("Cost per prospect by lead source in 2025", "MARKETING", "COST_PER_LEAD", "SOURCE")]
    public void A_demonstration_question_is_read_and_runs(string question, string dataset, string measure, string row)
    {
        var spec = Ask(question).Spec!;
        Assert.Equal(dataset, spec.Dataset);
        Assert.Equal(measure, spec.Measures![0]);
        Assert.Equal(row, spec.Rows![0]);
        SpecValidator.Validate(spec, Today);
    }

    [Fact]
    public void Members_periods_comparisons_and_ranks_are_read()
    {
        var hvac = Ask("work orders by vendor, only HVAC, since June").Spec!;
        var filter = Assert.Single(hvac.Filters!);
        Assert.Equal(("CATEGORY", "HVAC"), (filter.Dimension, Assert.Single(filter.Values!)));
        Assert.Equal(new DateOnly(2026, 6, 1), hvac.Period!.From);

        Assert.Equal("BUDGET", Ask("NOI by property against budget").Spec!.Compare);
        var top = Ask("top 5 vendors by cost");
        Assert.Equal(5, top.Spec!.Top);
        Assert.Contains(top.Choices, c => c.Spec.Measures![0] == "COST_PER_ORDER");
        var year = Ask("cost per prospect by lead source in 2025").Spec!.Period!;
        Assert.Equal((new DateOnly(2025, 1, 1), new DateOnly(2025, 12, 31)), (year.From!.Value, year.To!.Value));
    }

    [Fact]
    public void A_word_two_datasets_share_is_asked_back()
    {
        var read = Ask("renewal rate by property");
        Assert.Contains(read.Choices, c => c.Spec.Dataset != read.Spec!.Dataset);
    }

    [Fact]
    public void A_question_with_no_figure_refines_what_is_on_screen()
    {
        var current = new AnalysisSpec("WORK", null, ["VENDOR"], [], ["COST"], null, null, null, null, null);
        var spec = Ask("only plumbing since June", current).Spec!;
        Assert.Equal(["COST"], spec.Measures!);
        Assert.Equal(["VENDOR"], spec.Rows!);
        Assert.Equal("CATEGORY", Assert.Single(spec.Filters!).Dimension);
    }

    [Fact]
    public void Unknown_words_are_listed_and_never_guessed()
    {
        var read = Ask("payroll by shoe size");
        Assert.Null(read.Spec);
        Assert.NotNull(read.Message);
        Assert.Contains("payroll", read.NotUnderstood);
    }

    [Fact]
    public void A_model_draft_with_an_unknown_code_or_name_is_refused()
    {
        var members = new Dictionary<string, IReadOnlyList<AskMember>> { ["WORK"] = Members };
        AskResult? Draft(string json) => QuestionReader.FromDraft(JsonDocument.Parse(json).RootElement, DataScopeRegistry.Datasets, members, Today);

        Assert.NotNull(Draft("""{"dataset":"WORK","measures":["ORDERS"],"rows":["VENDOR"],"filters":[{"field":"CATEGORY","values":["hvac"]}]}"""));
        Assert.Null(Draft("""{"dataset":"WORK","measures":["SUM(1)"]}"""));
        Assert.Null(Draft("""{"dataset":"WORK","measures":["ORDERS"],"filters":[{"field":"CATEGORY","values":["DROP TABLE"]}]}"""));
    }

    private static ResultRow Row(int depth, decimal value, params string[] path) =>
        new(depth, path.Select(p => new Member(p, p)).ToList(), false, [], [new Cell(value)]);

    [Fact]
    public void Where_to_look_finds_the_far_member_and_the_longest_run()
    {
        var orders = DataScopeRegistry.Work.Measure("ORDERS")!;
        var gap = Looks.Gap(orders, [Row(1, 10, "A"), Row(1, 11, "B"), Row(1, 30, "C")])!;
        Assert.Equal(("C", 30m, 11m, "UP"), (gap.Key, gap.Value, gap.Other, gap.Direction));

        var run = Looks.Run(orders, [Row(2, 1, "A", "2026-07"), Row(2, 2, "A", "2026-08"), Row(2, 3, "A", "2026-09"), Row(2, 5, "A", "2026-10"), Row(2, 1, "A", "2026-11")])!;
        Assert.Equal((3, "2026-07", "2026-10"), (run.Months!.Value, run.FromMonth, run.ToMonth));
        // A missing month ends a run.
        Assert.Null(Looks.Run(orders, [Row(2, 1, "A", "2026-07"), Row(2, 2, "A", "2026-08"), Row(2, 3, "A", "2026-10"), Row(2, 4, "A", "2026-11")]));
    }
}

public class DataScopeAskApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    [Fact]
    public async Task A_result_is_summarised_without_a_key_and_only_for_data_the_person_may_read()
    {
        var spec = new { dataset = "WORK", rows = new[] { "CATEGORY" }, measures = new[] { "ORDERS" } };
        var summary = (await Json(await (await As("demo.analyst")).PostAsJsonAsync("/api/v1/datascope/summary", spec))).GetProperty("data");
        Assert.Equal("RULES", summary.GetProperty("mode").GetString());
        Assert.NotEqual(0, summary.GetProperty("sentences").GetArrayLength());

        var theirs = await (await As("demo.marketing")).PostAsJsonAsync("/api/v1/datascope/summary", spec);
        Assert.False(theirs.IsSuccessStatusCode);
    }

    [Fact]
    public async Task A_question_is_read_without_a_key_and_stays_within_permissions()
    {
        var draft = (await Json(await (await As("demo.analyst")).PostAsJsonAsync("/api/v1/datascope/draft", new { question = "work orders by trade" }))).GetProperty("data");
        Assert.Equal("GRAMMAR", draft.GetProperty("mode").GetString());
        Assert.Equal("WORK", draft.GetProperty("spec").GetProperty("dataset").GetString());

        // Marketing cannot read maintenance work, so the words are not read as it.
        var theirs = (await Json(await (await As("demo.marketing")).PostAsJsonAsync("/api/v1/datascope/draft", new { question = "work orders by trade" }))).GetProperty("data");
        Assert.False(theirs.TryGetProperty("spec", out var spec) && spec.ValueKind == JsonValueKind.Object && spec.GetProperty("dataset").GetString() == "WORK");
    }
}
