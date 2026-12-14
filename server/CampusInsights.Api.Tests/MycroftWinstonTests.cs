using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services.Ai;

namespace CampusInsights.Api.Tests;

/// <summary>Winston and the briefing know about Mycroft findings (M5): the briefing item, the finding_lookup plan and the tool, read as the signed-in person.</summary>
public class MycroftWinstonTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Guid Id = Guid.Parse("f0000000-0000-0000-0000-000000000009");

    // ---- the briefing ----

    [Fact]
    public void A_live_finding_becomes_a_briefing_item_that_opens_its_screen_and_the_severity_is_in_the_code()
    {
        var items = WinstonBriefingRules.FromSignals(new BriefingSignals(Findings: [new BriefingFinding(Id, "CRITICAL", "Application APP-1 has waited 9 days", "Test Hall")]));
        var item = Assert.Single(items);
        Assert.Equal($"FINDING:{Id}:CRITICAL", item.Code);
        Assert.Equal("CRITICAL", item.Severity);
        Assert.Equal($"/findings/{Id}", item.Route);
        Assert.Contains("Mycroft found:", item.Text);
        Assert.Contains("Test Hall", item.Text); // the property is named when the title does not
        Assert.False(string.IsNullOrWhiteSpace(item.Rule));
        Assert.Null(item.Proposal);
    }

    [Fact]
    public void The_property_is_not_repeated_when_the_title_already_names_it()
    {
        var item = Assert.Single(WinstonBriefingRules.FromSignals(new BriefingSignals(Findings: [new BriefingFinding(Id, "HIGH", "Test Hall has a critical work order open", "Test Hall")])));
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(item.Text, "Test Hall"));
        Assert.Equal("HIGH", item.Severity);
    }

    [Fact]
    public void Only_the_first_few_findings_get_an_item_and_none_without_findings()
    {
        var many = Enumerable.Range(0, 5).Select(i => new BriefingFinding(Guid.NewGuid(), "HIGH", $"Finding {i}", null)).ToList();
        Assert.Equal(WinstonBriefingParameters.FindingItems, WinstonBriefingRules.FromSignals(new BriefingSignals(Findings: many)).Count);
        Assert.Empty(WinstonBriefingRules.FromSignals(new BriefingSignals(Findings: [])));
        Assert.Empty(WinstonBriefingRules.FromSignals(new BriefingSignals()));
    }

    // ---- the plan for a question on a finding's page ----

    private static WinstonPage FindingPage => WinstonPageCatalogue.All.Single(p => p.Key == "finding");

    [Theory]
    [InlineData("What is this finding?")]
    [InlineData("Why was this raised?")]
    [InlineData("How serious is it?")]
    [InlineData("Explain the evidence")]
    public void A_question_about_the_finding_reads_the_finding_with_the_id_the_page_was_opened_with(string question)
    {
        var plan = OfflineAiModel.PlanFinding(question, FindingPage, Id);
        var step = Assert.Single(plan);
        Assert.Equal(AiToolNames.FindingLookup, step.Tool);
        Assert.Equal(Id.ToString(), step.Args["findingId"]);
    }

    [Theory]
    [InlineData("How do I acknowledge this?")]
    [InlineData("What can you do?")]
    [InlineData("Show me the SQL for this finding")]
    [InlineData("What is the weather?")]
    public void Guidance_and_refused_and_unrelated_questions_do_not_read_a_finding(string question) => Assert.Empty(OfflineAiModel.PlanFinding(question, FindingPage, Id));

    [Fact]
    public void Without_the_finding_page_or_an_id_nothing_is_read()
    {
        Assert.Empty(OfflineAiModel.PlanFinding("What is this finding?", WinstonPageCatalogue.All.Single(p => p.Key == "home"), Id));
        Assert.Empty(OfflineAiModel.PlanFinding("What is this finding?", FindingPage, null));
        Assert.Empty(OfflineAiModel.PlanFinding("What is this finding?", null, Id));
    }

    [Fact]
    public void The_finding_tool_takes_one_public_id_and_nothing_else()
    {
        var spec = AiToolbox.All.Single(t => t.Name == AiToolNames.FindingLookup);
        using var doc = JsonDocument.Parse(spec.InputSchemaJson);
        var props = doc.RootElement.GetProperty("properties").EnumerateObject().ToList();
        var only = Assert.Single(props);
        Assert.Equal("findingId", only.Name);
        Assert.Equal("uuid", only.Value.GetProperty("format").GetString());
        Assert.False(doc.RootElement.GetProperty("additionalProperties").GetBoolean());
    }

    [Fact]
    public void The_finding_page_is_in_the_catalogue_for_people_who_may_read_findings_only()
    {
        Assert.Equal("/findings/:findingId", FindingPage.Route);
        Assert.Equal(new[] { PermissionCodes.MycroftRead }, FindingPage.Permissions);
    }

    // ---- the tool, through the API, as the signed-in person ----

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task Asking_on_a_finding_page_reads_that_finding_and_never_the_comments_written_by_people()
    {
        var reader = factory.MycroftFindings;
        reader.ByUser.Clear(); reader.Comments.Clear();
        var analyst = factory.Users.Get("demo.analyst").Id;
        reader.ByUser[analyst] = [FakeFindingReader.Row(Id, "LEAS-001", "LEAS001_STAGE_AGING")];
        reader.Comments.Add((analyst, Id, "PRIVATE-NOTE-MARKER"));

        var http = await As("demo.analyst");
        var res = await http.PostAsJsonAsync("/api/v1/ai/ask", new { question = "What is this finding?", context = new { page = new { pageCode = "finding", findingId = Id } } });
        Assert.Equal(System.Net.HttpStatusCode.OK, res.StatusCode);
        var body = await res.Content.ReadAsStringAsync();
        var data = JsonDocument.Parse(body).RootElement.GetProperty("data");
        Assert.Contains(data.GetProperty("toolsUsed").EnumerateArray(), t => t.GetString() == "finding_lookup");
        Assert.DoesNotContain("PRIVATE-NOTE-MARKER", body);
        Assert.DoesNotMatch("\"\\w+Key\"\\s*:", body);
    }

    [Fact]
    public async Task A_finding_that_is_not_addressed_to_the_person_is_not_read_even_with_its_id()
    {
        var reader = factory.MycroftFindings;
        reader.ByUser.Clear(); reader.Comments.Clear();
        var http = await As("demo.analyst");
        var res = await http.PostAsJsonAsync("/api/v1/ai/ask", new { question = "What is this finding?", context = new { page = new { pageCode = "finding", findingId = Id } } });
        Assert.Equal(System.Net.HttpStatusCode.OK, res.StatusCode);
        var text = await res.Content.ReadAsStringAsync();
        Assert.DoesNotContain("A finding", text); // the fixture finding's title never appears
    }
}
