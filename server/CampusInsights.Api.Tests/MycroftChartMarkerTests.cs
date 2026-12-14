using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Data;
using CampusInsights.Api.Mycroft.Findings;

namespace CampusInsights.Api.Tests;

/// <summary>Phase 27 C4: findings drawn on a chart. The rules are pure; the endpoint is checked for permission, scope of evidence and the absence of internal keys.</summary>
public class MycroftChartMarkerTests : IClassFixture<ApiFactory>
{
    private static readonly DateTime Opened = new(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);
    private readonly ApiFactory _factory;

    public MycroftChartMarkerTests(ApiFactory factory)
    {
        _factory = factory;
        factory.MycroftFindings.ChartRows.Clear();
    }

    private static ChartMarkerRow Row(string state, DateTime? closed = null, string evaluator = "LEAS004_PACE_SHORTFALL") => new()
    {
        Id = Guid.NewGuid(), EvaluatorCode = evaluator, Title = "Pace shortfall", Severity = "HIGH", State = state, PropertyId = FakeFindingReader.PropertyId, PropertyName = "Test Hall", OpenedAtUtc = Opened, ClosedAtUtc = closed,
    };

    [Theory]
    [InlineData("LEA-012", true)]
    [InlineData("FIN-001", true)]
    [InlineData("lea-012", false)]
    [InlineData("LEA-12", false)]
    [InlineData("LEA-012; DROP", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_a_registry_code_is_accepted(string? code, bool ok) => Assert.Equal(ok, ChartMarkerRules.ValidMetricCode(code));

    [Fact]
    public void An_open_finding_has_one_mark_and_a_recovered_one_has_two_in_time_order()
    {
        var open = Row("ACTIVE");
        var done = Row("RECOVERED", Opened.AddDays(20));
        var marks = ChartMarkerRules.Build([open, done]);
        Assert.Equal(3, marks.Count);
        Assert.Equal([ChartMarkerRules.Opened, ChartMarkerRules.Opened, ChartMarkerRules.Recovered], marks.Select(m => m.Kind));
        Assert.Equal(done.Id, marks[^1].FindingId);
        Assert.Equal(marks.OrderBy(m => m.AtUtc), marks);
    }

    [Fact]
    public void A_recovery_date_on_a_finding_that_is_not_closed_or_that_precedes_its_opening_is_ignored()
    {
        Assert.Single(ChartMarkerRules.Build([Row("ACTIVE", Opened.AddDays(3))]));
        Assert.Single(ChartMarkerRules.Build([Row("RECOVERED", Opened.AddDays(-1))]));
    }

    [Fact]
    public void A_chart_never_gets_more_than_the_cap()
    {
        var rows = Enumerable.Range(0, 50).Select(_ => Row("ACTIVE"));
        Assert.Equal(ChartMarkerRules.MaxMarkers, ChartMarkerRules.Build(rows).Count);
    }

    private async Task<HttpClient> As(string who)
    {
        var c = _factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task A_person_with_the_permissions_gets_marks_and_the_query_carries_only_a_code_and_a_public_id()
    {
        _factory.MycroftFindings.ChartRows.Add(Row("RECOVERED", Opened.AddDays(9)));
        var res = await (await As("demo.coo")).GetAsync($"/api/v1/mycroft/chart-markers?metricCode=LEA-012&propertyId={FakeFindingReader.PropertyId}");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = await res.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Key\"", text);
        var data = JsonDocument.Parse(text).RootElement.GetProperty("data");
        Assert.Equal("LEA-012", data.GetProperty("metricCode").GetString());
        Assert.Equal(2, data.GetProperty("items").GetArrayLength());
        Assert.Equal(("LEA-012", (Guid?)FakeFindingReader.PropertyId), _factory.MycroftFindings.LastChartQuery);
    }

    [Fact]
    public async Task A_finding_whose_evidence_the_person_may_not_read_is_not_marked()
    {
        _factory.MycroftFindings.ChartRows.Add(Row("ACTIVE")); // LEASING.READ, which the facilities lead lacks
        var data = JsonDocument.Parse(await (await (await As("demo.facilities")).GetAsync("/api/v1/mycroft/chart-markers?metricCode=LEA-012")).Content.ReadAsStringAsync()).RootElement.GetProperty("data");
        Assert.Equal(0, data.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Without_the_read_permission_signed_out_or_with_a_bad_code_the_answer_is_refused()
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.cfo")).GetAsync("/api/v1/mycroft/chart-markers?metricCode=LEA-012")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/mycroft/chart-markers?metricCode=LEA-012")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await (await As("demo.coo")).GetAsync("/api/v1/mycroft/chart-markers?metricCode=nope")).StatusCode);
    }
}
