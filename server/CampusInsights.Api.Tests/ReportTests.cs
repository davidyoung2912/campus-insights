using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusInsights.Api.Tests;

/// <summary>The CSV writer and the export rules, with no server.</summary>
public class CsvWriterTests
{
    [Theory]
    [InlineData("=SUM(A1:A9)", "'=SUM(A1:A9)")]
    [InlineData("+1", "'+1")]
    [InlineData("-1+2", "'-1+2")]
    [InlineData("@cmd", "'@cmd")]
    [InlineData("\tx", "'\tx")]
    [InlineData("plain", "plain")]
    public void Text_that_a_spreadsheet_could_read_as_a_formula_stays_text(string input, string expected) => Assert.Equal(expected, CsvWriter.Cell(input));

    [Fact]
    public void Real_numbers_keep_their_sign_and_are_not_guarded()
    {
        Assert.Equal("-12.5", CsvWriter.Cell(-12.5m));
        Assert.Equal("-3", CsvWriter.Cell(-3));
        Assert.Equal("0.925", CsvWriter.Cell(0.925));
        Assert.Equal("", CsvWriter.Cell(null));
        Assert.Equal("2026-12-06", CsvWriter.Cell(new DateOnly(2026, 12, 6)));
    }

    [Fact]
    public void Cells_with_commas_quotes_or_line_breaks_are_quoted()
    {
        Assert.Equal("\"a,b\"", CsvWriter.Cell("a,b"));
        Assert.Equal("\"say \"\"hi\"\"\"", CsvWriter.Cell("say \"hi\""));
        Assert.Equal("\"=1,2\"", CsvWriter.Cell("=1,2").Replace("'", ""));
        Assert.StartsWith("\"'=", CsvWriter.Cell("=1,2"));
        Assert.Equal("\"a\nb\"", CsvWriter.Cell("a\nb"));
    }

    [Fact]
    public void A_note_cannot_start_a_new_row()
    {
        Assert.Equal("# one two", CsvWriter.Comment("one\r\ntwo").Replace("  ", " "));
        var text = CsvWriter.Write(["note\nstill the note"], ["A", "=B"], [["x", -1m]]);
        var lines = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(["# note still the note", "A,'=B", "x,-1"], lines);
    }
}

public class ExportRulesTests
{
    private static JsonElement J(string json) => JsonDocument.Parse(json).RootElement.Clone();

    [Fact]
    public void A_valid_definition_parses_and_overrides_win()
    {
        var (spec, problem) = ExportSpec.Parse(J("""{"dashboard":"finance","widget":"property-noi","filters":{"asOfDate":"2026-12-06","termType":"FALL"}}"""),
            new Dictionary<string, string> { ["asOfDate"] = "2026-11-30" });
        Assert.Null(problem);
        Assert.Equal(("finance", "property-noi", "2026-11-30", "FALL"), (spec!.Dashboard, spec.Widget, spec.Filters["asOfDate"], spec.Filters["termType"]));
    }

    [Theory]
    [InlineData("""{"dashboard":"nope","widget":"x"}""")]
    [InlineData("""{"dashboard":"finance","widget":"Bad Key"}""")]
    [InlineData("""{"dashboard":"finance","widget":"x","filters":{"propertyKey":"5"}}""")]
    [InlineData("""{"dashboard":"finance","widget":"x","filters":{"propertyId":"5"}}""")]
    [InlineData("""{"dashboard":"finance","widget":"x","filters":{"asOfDate":"06/12/2026"}}""")]
    [InlineData("""{"dashboard":"finance","widget":"x","filters":{"regionId":42}}""")]
    [InlineData("""[1]""")]
    public void A_bad_definition_is_refused(string json) => Assert.NotNull(ExportSpec.Parse(J(json)).Problem);

    [Fact]
    public void Every_exportable_dashboard_needs_the_export_permission_as_well()
    {
        foreach (var d in ExportCatalog.Dashboards.Keys) Assert.Contains("REPORTS.EXPORT", ExportCatalog.Required(d));
        Assert.Contains("FINANCE.READ", ExportCatalog.Required("finance"));
    }

    [Fact]
    public void Saved_view_rules_check_name_and_module()
    {
        Assert.NotNull(SavedViewRules.ValidateName("  "));
        Assert.NotNull(SavedViewRules.ValidateName(new string('x', 121)));
        Assert.Null(SavedViewRules.ValidateName("East pace"));
        Assert.Null(SavedViewRules.ValidateModule("LEASING"));
        Assert.NotNull(SavedViewRules.ValidateModule("SECRETS"));
    }
}

/// <summary>Saved views, table exports, reports and export jobs through the real pipeline over in-memory stores.</summary>
public class ReportApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Period = "asOfDate=2026-12-06&fromDate=2026-09-07&toDate=2026-12-06";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    private static StringContent Body(string json) => new(json, Encoding.UTF8, "application/json");

    [Fact]
    public async Task Saved_views_belong_to_their_owner_and_shared_ones_are_read_only_to_others()
    {
        var owner = await As("demo.marketing");
        var created = await owner.PostAsync("/api/v1/saved-views", Body($$"""{"viewName":"East channels","moduleCode":"MARKETING","filter":{"regionId":"{{Guid.NewGuid()}}","termType":"FALL"},"isShared":true}"""));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var view = (await Json(created)).GetProperty("data");
        var id = view.GetProperty("savedViewId").GetGuid();
        Assert.True(view.GetProperty("isOwner").GetBoolean());
        Assert.Equal("FALL", view.GetProperty("filter").GetProperty("termType").GetString());

        var other = await As("demo.coo");
        var seen = await Json(await other.GetAsync($"/api/v1/saved-views/{id}"));
        Assert.False(seen.GetProperty("data").GetProperty("isOwner").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await other.PatchAsync($"/api/v1/saved-views/{id}", Body("""{"viewName":"mine now"}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/v1/saved-views/{id}")).StatusCode);

        var renamed = await owner.PatchAsync($"/api/v1/saved-views/{id}", Body("""{"viewName":"Renamed","isShared":false}"""));
        Assert.Equal("Renamed", (await Json(renamed)).GetProperty("data").GetProperty("viewName").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/v1/saved-views/{id}")).StatusCode);
        var list = (await Json(await owner.GetAsync("/api/v1/saved-views?moduleCode=MARKETING"))).GetProperty("data").GetProperty("items");
        Assert.Contains(list.EnumerateArray(), v => v.GetProperty("savedViewId").GetGuid() == id);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync($"/api/v1/saved-views/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync($"/api/v1/saved-views/{id}")).StatusCode);
    }

    [Fact]
    public async Task A_saved_view_refuses_internal_keys_unknown_filters_and_bad_modules()
    {
        var c = await As("demo.marketing");
        foreach (var json in new[]
        {
            """{"viewName":"x","moduleCode":"MARKETING","filter":{"propertyKey":"5"}}""",
            """{"viewName":"x","moduleCode":"MARKETING","filter":{"propertyId":"5"}}""",
            """{"viewName":"x","moduleCode":"NOPE","filter":{}}""",
            """{"viewName":"  ","moduleCode":"MARKETING","filter":{}}""",
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/v1/saved-views", Body(json))).StatusCode);
    }

    [Fact]
    public async Task The_table_export_is_a_csv_with_metadata_and_the_hand_calculated_row()
    {
        var c = await As("demo.marketing");
        var r = await c.GetAsync($"/api/v1/exports/table?dashboard=marketing&widget=marketing-channels&{Period}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.StartsWith("text/csv", r.Content.Headers.ContentType!.ToString());
        Assert.Contains("attachment", r.Content.Headers.ContentDisposition!.ToString());
        Assert.Contains("no-store", r.Headers.CacheControl!.ToString());
        var text = Encoding.UTF8.GetString(await r.Content.ReadAsByteArrayAsync()).TrimStart('﻿');
        Assert.StartsWith("# Campus Insights export. Every property, figure and user is fictional", text);
        Assert.Contains("# As of: 2026-12-06.", text);
        Assert.Contains("Channel,Group,Spend,Prospects,Cost per lead", text);
        Assert.Contains("Website,DIGITAL,1500", text);
    }

    [Fact]
    public async Task An_export_needs_the_export_permission_and_the_dashboards_own()
    {
        foreach (var who in new[] { "demo.facilities", "demo.cfo", "demo.dataadmin" })
        {
            var c = await As(who);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/exports/table?dashboard=marketing&widget=marketing-channels&{Period}")).StatusCode);
        }
        var marketing = await As("demo.marketing");
        Assert.Equal(HttpStatusCode.Forbidden, (await marketing.GetAsync($"/api/v1/exports/table?dashboard=finance&widget=property-noi&{Period}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await marketing.GetAsync("/api/v1/exports/table?dashboard=nope&widget=x")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await marketing.GetAsync($"/api/v1/exports/table?dashboard=marketing&widget=no-such-widget&{Period}")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await marketing.GetAsync($"/api/v1/exports/table?dashboard=marketing&widget=marketing-basis&{Period}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await marketing.GetAsync($"/api/v1/exports/table?dashboard=marketing&widget=marketing-channels&{Period}&propertyId={Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task A_report_runs_as_a_job_and_downloads_only_for_its_owner()
    {
        var c = await As("demo.marketing");
        var report = await c.PostAsync("/api/v1/reports", Body($$"""
            {"reportName":"Weekly channels","moduleCode":"MARKETING","definition":{"dashboard":"marketing","widget":"marketing-channels","filters":{"asOfDate":"2026-12-06","fromDate":"2026-09-07","toDate":"2026-12-06"}}}
            """));
        Assert.Equal(HttpStatusCode.Created, report.StatusCode);
        var reportId = (await Json(report)).GetProperty("data").GetProperty("reportId").GetGuid();

        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync($"/api/v1/reports/{reportId}/exports", Body("""{"format":"PDF"}"""))).StatusCode);
        var queued = await c.PostAsync($"/api/v1/reports/{reportId}/exports", Body("""{"format":"CSV"}"""));
        Assert.Equal(HttpStatusCode.Accepted, queued.StatusCode);
        var jobId = (await Json(queued)).GetProperty("data").GetProperty("jobId").GetGuid();
        Assert.Equal("QUEUED", (await Json(await c.GetAsync($"/api/v1/jobs/{jobId}"))).GetProperty("data").GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await c.GetAsync($"/api/v1/jobs/{jobId}/download")).StatusCode);

        var runner = new ExportJobRunner(factory.Services.GetRequiredService<IServiceScopeFactory>(), factory.Services.GetRequiredService<IClock>(), NullLogger<ExportJobRunner>.Instance);
        Assert.Equal(1, await runner.RunOnceAsync(CancellationToken.None));

        var job = (await Json(await c.GetAsync($"/api/v1/jobs/{jobId}"))).GetProperty("data");
        Assert.Equal("SUCCEEDED", job.GetProperty("status").GetString());
        Assert.Equal($"/api/v1/jobs/{jobId}/download", job.GetProperty("downloadUrl").GetString());
        var file = await c.GetAsync($"/api/v1/jobs/{jobId}/download");
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Contains("Website,DIGITAL,1500", await file.Content.ReadAsStringAsync());

        var other = await As("demo.coo");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/v1/jobs/{jobId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/v1/jobs/{jobId}/download")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/v1/reports/{reportId}")).StatusCode);
    }

    [Fact]
    public async Task A_report_cannot_be_defined_over_a_dashboard_the_author_may_not_export_or_for_an_outside_audience()
    {
        var c = await As("demo.marketing");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync("/api/v1/reports", Body("""{"reportName":"NOI","moduleCode":"FINANCE","definition":{"dashboard":"finance","widget":"property-noi"}}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync("/api/v1/reports", Body("""{"reportName":"Out","moduleCode":"MARKETING","audienceCode":"INVESTOR","definition":{"dashboard":"marketing","widget":"marketing-channels"}}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/v1/reports", Body("""{"reportName":"Out","moduleCode":"MARKETING","audienceCode":"PUBLIC","definition":{"dashboard":"marketing","widget":"marketing-channels"}}"""))).StatusCode);
        var facilities = await As("demo.facilities");
        Assert.Equal(HttpStatusCode.Forbidden, (await facilities.PostAsync("/api/v1/reports", Body("""{"reportName":"x","moduleCode":"FACILITIES","definition":{"dashboard":"facilities","widget":"priority-sla"}}"""))).StatusCode);
    }

    [Fact]
    public async Task A_job_whose_owner_lost_access_fails_instead_of_exporting()
    {
        // Created while allowed, then run for a user key whose fixture scope is empty: the run re-checks scope and finds nothing to show.
        var c = await As("demo.marketing");
        var reportId = (await Json(await c.PostAsync("/api/v1/reports", Body("""{"reportName":"r","moduleCode":"MARKETING","definition":{"dashboard":"marketing","widget":"marketing-channels","filters":{"asOfDate":"2026-12-06"}}}"""))))
            .GetProperty("data").GetProperty("reportId").GetGuid();
        var queued = await c.PostAsync($"/api/v1/reports/{reportId}/exports", Body("""{"format":"CSV","filters":{"propertyId":"%PROP%"}}""".Replace("%PROP%", Guid.NewGuid().ToString())));
        var jobId = (await Json(queued)).GetProperty("data").GetProperty("jobId").GetGuid();
        var runner = new ExportJobRunner(factory.Services.GetRequiredService<IServiceScopeFactory>(), factory.Services.GetRequiredService<IClock>(), NullLogger<ExportJobRunner>.Instance);
        await runner.RunOnceAsync(CancellationToken.None);
        var job = (await Json(await c.GetAsync($"/api/v1/jobs/{jobId}"))).GetProperty("data");
        Assert.Equal("FAILED", job.GetProperty("status").GetString());
        Assert.Equal("NOT_FOUND", job.GetProperty("failureCode").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await c.GetAsync($"/api/v1/jobs/{jobId}/download")).StatusCode);
    }
}
