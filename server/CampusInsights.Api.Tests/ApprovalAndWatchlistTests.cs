using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusInsights.Api.Tests;

public class ReportApprovalRuleTests
{
    [Fact]
    public void Internal_reports_need_no_approval_but_outside_audiences_do()
    {
        Assert.True(ReportApproval.MayExport("INTERNAL", "DRAFT"));
        Assert.False(ReportApproval.MayExport("INVESTOR", "DRAFT"));
        Assert.False(ReportApproval.MayExport("PARTNER", "PENDING_APPROVAL"));
        Assert.False(ReportApproval.MayExport("PARTNER", "REJECTED"));
        Assert.True(ReportApproval.MayExport("INVESTOR", "APPROVED"));
    }

    [Fact]
    public void Only_draft_or_rejected_outside_reports_can_be_submitted()
    {
        Assert.True(ReportApproval.CanSubmit("INVESTOR", "DRAFT"));
        Assert.True(ReportApproval.CanSubmit("PARTNER", "REJECTED"));
        Assert.False(ReportApproval.CanSubmit("INVESTOR", "APPROVED"));
        Assert.False(ReportApproval.CanSubmit("INVESTOR", "PENDING_APPROVAL"));
        Assert.False(ReportApproval.CanSubmit("INTERNAL", "DRAFT"));
    }

    [Fact]
    public void An_outside_report_can_be_edited_only_while_draft_or_rejected_and_an_internal_one_always()
    {
        Assert.True(ReportApproval.CanEdit("INTERNAL", "DRAFT"));
        Assert.True(ReportApproval.CanEdit("INTERNAL", "APPROVED"));
        Assert.True(ReportApproval.CanEdit("INVESTOR", "DRAFT"));
        Assert.True(ReportApproval.CanEdit("PARTNER", "REJECTED"));
        Assert.False(ReportApproval.CanEdit("INVESTOR", "PENDING_APPROVAL"));
        Assert.False(ReportApproval.CanEdit("PARTNER", "APPROVED"));
    }

    [Fact]
    public void An_author_never_decides_their_own_report_and_only_pending_reports_are_decided()
    {
        Assert.NotNull(ReportApproval.DecisionProblem("PENDING_APPROVAL", approverIsAuthor: true));
        Assert.NotNull(ReportApproval.DecisionProblem("APPROVED", approverIsAuthor: false));
        Assert.Null(ReportApproval.DecisionProblem("PENDING_APPROVAL", approverIsAuthor: false));
    }
}

public class AssetWatchlistTests
{
    private static MetricValue M(string code, decimal? v) => new(code, v);
    private static FinancePropertyResult P(string name, bool data, decimal? noi, decimal? pct) =>
        new(new FinanceProperty(Guid.NewGuid(), name[..3].ToUpperInvariant(), name), data, M("FIN-001", 100m), M("FIN-003", noi), M("FIN-004", null), new Variance(noi, null, null, M("FIN-0xx", pct), "UNKNOWN"));

    [Fact]
    public void A_property_more_than_five_percent_below_budget_or_with_negative_noi_is_listed_worst_first()
    {
        var list = AssetWatchlist.Evaluate([
            P("Alder Court", true, 50m, -0.05m),   // exactly at the threshold: not below it
            P("Birch Hall", true, 40m, -0.0501m),
            P("Cedar Row", true, 40m, -0.20m),
            P("Dune Place", true, -5m, null),      // negative NOI, no budget comparison
            P("Elm House", false, null, null),     // no data: not judged
            P("Fir Lodge", true, 80m, 0.10m),
        ]);
        Assert.Equal(["Cedar Row", "Birch Hall", "Dune Place"], list.Select(e => e.Property.PropertyName));
        Assert.Equal([AssetWatchlist.NoiBelowBudget], list[0].Reasons);
        Assert.Equal([AssetWatchlist.NegativeNoi], list[2].Reasons);
    }

    [Fact]
    public void Both_reasons_can_apply_and_an_empty_input_gives_an_empty_list()
    {
        Assert.Equal([AssetWatchlist.NoiBelowBudget, AssetWatchlist.NegativeNoi], AssetWatchlist.Evaluate([P("Gum Court", true, -10m, -0.5m)]).Single().Reasons);
        Assert.Empty(AssetWatchlist.Evaluate([]));
    }
}

public class ApprovalApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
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

    private static async Task<Guid> InvestorReport(HttpClient c)
    {
        var r = await c.PostAsync("/api/v1/reports", Body("""{"reportName":"Owner pack","moduleCode":"FINANCE","audienceCode":"INVESTOR","definition":{"dashboard":"finance","widget":"property-noi"}}"""));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var data = (await Json(r)).GetProperty("data");
        Assert.Equal("DRAFT", data.GetProperty("approvalStatusCode").GetString());
        return data.GetProperty("reportId").GetGuid();
    }

    [Fact]
    public async Task An_investor_report_cannot_be_exported_until_someone_else_approves_it()
    {
        var author = await As("demo.owner");
        var id = await InvestorReport(author);

        Assert.Equal(HttpStatusCode.Conflict, (await author.PostAsync($"/api/v1/reports/{id}/exports", Body("""{"format":"CSV"}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await author.PostAsync($"/api/v1/reports/{id}/approve", Body("{}"))).StatusCode);

        Assert.Equal("PENDING_APPROVAL", (await Json(await author.PostAsync($"/api/v1/reports/{id}/submit", null))).GetProperty("data").GetProperty("approvalStatusCode").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await author.PostAsync($"/api/v1/reports/{id}/submit", null)).StatusCode);

        var approver = await As("demo.legal");
        var pending = (await Json(await approver.GetAsync("/api/v1/reports/approvals"))).GetProperty("data").GetProperty("items");
        Assert.Contains(pending.EnumerateArray(), r => r.GetProperty("reportId").GetGuid() == id);
        Assert.Equal(HttpStatusCode.Forbidden, (await author.GetAsync("/api/v1/reports/approvals")).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await approver.PostAsync($"/api/v1/reports/{id}/reject", Body("""{"reason":" "}"""))).StatusCode);
        Assert.Equal("REJECTED", (await Json(await approver.PostAsync($"/api/v1/reports/{id}/reject", Body("""{"reason":"Figures not yet reconciled."}""")))).GetProperty("data").GetProperty("approvalStatusCode").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await approver.PostAsync($"/api/v1/reports/{id}/approve", Body("{}"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await author.PostAsync($"/api/v1/reports/{id}/exports", Body("""{"format":"CSV"}"""))).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await author.PostAsync($"/api/v1/reports/{id}/submit", null)).StatusCode);
        Assert.Equal("APPROVED", (await Json(await approver.PostAsync($"/api/v1/reports/{id}/approve", Body("{}")))).GetProperty("data").GetProperty("approvalStatusCode").GetString());
        Assert.Equal(HttpStatusCode.Accepted, (await author.PostAsync($"/api/v1/reports/{id}/exports", Body("""{"format":"CSV"}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await author.PostAsync($"/api/v1/reports/{id}/submit", null)).StatusCode);
    }

    [Fact]
    public async Task A_report_can_be_renamed_while_a_draft_but_not_while_waiting_or_after_approval_and_only_by_its_author()
    {
        var author = await As("demo.owner");
        var id = await InvestorReport(author);

        var renamed = await author.PatchAsync($"/api/v1/reports/{id}", Body("""{"reportName":"Owner pack v2"}"""));
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal("Owner pack v2", (await Json(renamed)).GetProperty("data").GetProperty("reportName").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await author.PatchAsync($"/api/v1/reports/{id}", Body("{}"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await author.PatchAsync($"/api/v1/reports/{id}", Body("""{"reportName":" "}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await author.PatchAsync($"/api/v1/reports/{id}", Body("""{"audienceCode":"PUBLIC"}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await (await As("demo.cfo")).PatchAsync($"/api/v1/reports/{id}", Body("""{"reportName":"Mine now"}"""))).StatusCode);

        await author.PostAsync($"/api/v1/reports/{id}/submit", null);
        Assert.Equal(HttpStatusCode.Conflict, (await author.PatchAsync($"/api/v1/reports/{id}", Body("""{"reportName":"Changed while waiting"}"""))).StatusCode);

        await (await As("demo.legal")).PostAsync($"/api/v1/reports/{id}/approve", Body("{}"));
        Assert.Equal(HttpStatusCode.Conflict, (await author.PatchAsync($"/api/v1/reports/{id}", Body("""{"reportName":"Changed after approval"}"""))).StatusCode);
        Assert.Equal("Owner pack v2", (await Json(await author.GetAsync($"/api/v1/reports/{id}"))).GetProperty("data").GetProperty("reportName").GetString());
    }

    [Fact]
    public async Task Approval_is_a_separate_grant_and_other_users_cannot_see_the_report()
    {
        var author = await As("demo.owner");
        var id = await InvestorReport(author);
        await author.PostAsync($"/api/v1/reports/{id}/submit", null);
        foreach (var who in new[] { "demo.coo", "demo.marketing", "demo.cfo" })
        {
            var c = await As(who);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync($"/api/v1/reports/{id}/approve", Body("{}"))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/reports/{id}")).StatusCode);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await (await As("demo.legal")).PostAsync($"/api/v1/reports/{Guid.NewGuid()}/approve", Body("{}"))).StatusCode);
    }

    [Fact]
    public async Task An_approved_report_runs_as_a_job()
    {
        var author = await As("demo.owner");
        var id = await InvestorReport(author);
        await author.PostAsync($"/api/v1/reports/{id}/submit", null);
        await (await As("demo.legal")).PostAsync($"/api/v1/reports/{id}/approve", Body("{}"));
        var jobId = (await Json(await author.PostAsync($"/api/v1/reports/{id}/exports", Body("""{"format":"CSV"}""")))).GetProperty("data").GetProperty("jobId").GetGuid();

        // Queued under an approved report, the job runs. (The runner and download refuse a report that has since left APPROVED; the rule is covered by ReportApprovalRuleTests.)
        var runner = new ExportJobRunner(factory.Services.GetRequiredService<IServiceScopeFactory>(), factory.Services.GetRequiredService<IClock>(), NullLogger<ExportJobRunner>.Instance);
        await runner.RunOnceAsync(CancellationToken.None);
        Assert.Equal("SUCCEEDED", (await Json(await author.GetAsync($"/api/v1/jobs/{jobId}"))).GetProperty("data").GetProperty("status").GetString());
    }

    [Fact]
    public async Task The_watchlist_needs_finance_access_and_names_its_threshold()
    {
        var cfo = await As("demo.cfo");
        var r = await cfo.GetAsync("/api/v1/analytics/asset/watchlist?asOfDate=2026-12-06");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var data = (await Json(r)).GetProperty("data");
        Assert.Equal(0.05m, data.GetProperty("noiShortfall").GetDecimal());
        Assert.Equal(JsonValueKind.Array, data.GetProperty("items").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.marketing")).GetAsync("/api/v1/analytics/asset/watchlist")).StatusCode);
    }
}
