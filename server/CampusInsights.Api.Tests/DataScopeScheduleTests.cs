using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusInsights.Api.Tests;

public class SavedAddressTests
{
    [Fact]
    public void An_address_is_read_as_the_screen_reads_it()
    {
        var spec = SavedRules.ToSpec("d=WORK&m=ORDERS%2CDAYS&r=PROPERTY&c=PRIORITY&f=%21CATEGORY%7EPLUMBING%7EHVAC&k=ORDERS%7E5%7E&from=2026-01-01&s=DAYS%3AASC&v=chart")!;
        Assert.Equal("WORK", spec.Dataset);
        Assert.Equal(["ORDERS", "DAYS"], spec.Measures!);
        Assert.Equal(["PROPERTY"], spec.Rows!);
        Assert.Equal(["PRIORITY"], spec.Columns!);
        var filter = Assert.Single(spec.Filters!);
        Assert.True(filter.Exclude);
        Assert.Equal(["PLUMBING", "HVAC"], filter.Values!);
        Assert.Equal(new SpecKeep("ORDERS", 5m, null), Assert.Single(spec.Keep!));
        Assert.Equal(new DateOnly(2026, 1, 1), spec.Period!.From);
        Assert.Null(spec.Period.To);
        Assert.Equal(new SpecSort("DAYS", "ASC"), spec.Sort);
    }

    [Theory]
    [InlineData("d=WORK&m=ORDERS&x=COMPARE")]
    [InlineData("d=NOPE&m=ORDERS")]
    [InlineData(null)]
    public void A_method_view_or_anything_else_has_no_file(string? address) => Assert.Null(SavedRules.ToSpec(address));
}

public class DataScopeScheduleTests(ApiFactory factory) : IClassFixture<ApiFactory>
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

    private static async Task<Guid> Save(HttpClient c, string address) =>
        (await Json(await c.PostAsJsonAsync("/api/v1/datascope/analyses", new { name = "Orders by property", address }))).GetProperty("data").GetProperty("analysisId").GetGuid();

    private static object Report(Guid analysisId, bool confirmed = false)
    {
        var filters = new Dictionary<string, string> { ["analysisId"] = analysisId.ToString("D") };
        if (confirmed) filters["fixedPeriod"] = "CONFIRMED";
        return new { reportName = "Orders each week", moduleCode = "PORTFOLIO", definition = new { dashboard = "datascope", widget = "analysis", filters } };
    }

    private Task<int> RunJobs() =>
        new ExportJobRunner(factory.Services.GetRequiredService<IServiceScopeFactory>(), factory.Services.GetRequiredService<IClock>(), NullLogger<ExportJobRunner>.Instance)
            .RunOnceAsync(CancellationToken.None);

    private static async Task<(Guid Report, Guid Job)> Run(HttpClient c, object report)
    {
        var id = (await Json(await c.PostAsJsonAsync("/api/v1/reports", report))).GetProperty("data").GetProperty("reportId").GetGuid();
        var job = (await Json(await c.PostAsJsonAsync($"/api/v1/reports/{id}/exports", new { format = "CSV" }))).GetProperty("data").GetProperty("jobId").GetGuid();
        return (id, job);
    }

    [Fact]
    public async Task A_saved_analysis_runs_as_a_report_and_says_which_arrangement_ran()
    {
        var c = await As("demo.analyst");
        var analysis = await Save(c, "d=WORK&m=ORDERS&r=PROPERTY");
        var (report, job) = await Run(c, Report(analysis));
        await RunJobs();

        Assert.Equal("SUCCEEDED", (await Json(await c.GetAsync($"/api/v1/jobs/{job}"))).GetProperty("data").GetProperty("status").GetString());
        var text = await (await c.GetAsync($"/api/v1/jobs/{job}/download")).Content.ReadAsStringAsync();
        Assert.Contains("Saved analysis: Orders by property.", text);
        Assert.Contains("reads up to the current date", text);

        async Task<string?> Format(string body)
        {
            var r = await c.PutAsync($"/api/v1/reports/{report}/schedule", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));
            return (await Json(r)).GetProperty("data").GetProperty("format").GetString();
        }
        Assert.Equal("PDF", await Format("""{"frequencyCode":"WEEKLY","timeZoneCode":"America/Denver","format":"PDF"}"""));
        Assert.Equal("PDF", await Format("""{"frequencyCode":"MONTHLY","timeZoneCode":"America/Denver"}"""));
    }

    [Fact]
    public async Task Chosen_dates_are_only_repeated_when_confirmed()
    {
        var c = await As("demo.analyst");
        var analysis = await Save(c, "d=WORK&m=ORDERS&from=2026-11-01&to=2026-11-30");
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/v1/reports", Report(analysis))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await c.PostAsJsonAsync("/api/v1/reports", Report(analysis, confirmed: true))).StatusCode);
    }

    [Fact]
    public async Task A_method_view_or_somebody_elses_private_analysis_cannot_be_scheduled()
    {
        var c = await As("demo.analyst");
        var method = await Save(c, "d=WORK&m=ORDERS&x=COMPARE");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync("/api/v1/reports", Report(method))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/api/v1/reports", Report(Guid.NewGuid()))).StatusCode);
    }

    [Fact]
    public async Task A_removed_analysis_makes_no_file_and_tells_the_owner()
    {
        var c = await As("demo.analyst");
        var analysis = await Save(c, "d=WORK&m=ORDERS");
        var (report, job) = await Run(c, Report(analysis));
        await c.DeleteAsync($"/api/v1/datascope/analyses/{analysis}");
        await RunJobs();

        var data = (await Json(await c.GetAsync($"/api/v1/jobs/{job}"))).GetProperty("data");
        Assert.Equal("FAILED", data.GetProperty("status").GetString());
        Assert.Equal("NOT_FOUND", data.GetProperty("failureCode").GetString());
        Assert.Contains(factory.Reports.Notices, n => n.Type == "EXPORT_FAILED" && n.Related == report);
    }
}
