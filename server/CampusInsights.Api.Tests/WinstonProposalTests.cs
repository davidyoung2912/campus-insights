using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>Winston's proposals (X2, X3) and their switches and use report (X7): what may be proposed, by whom, and what can never be.</summary>
public class WinstonProposalTests
{
    private static readonly IReadOnlySet<string> None = new HashSet<string>();
    private static readonly IReadOnlySet<string> Everything = new HashSet<string> { PermissionCodes.PortfolioRead, PermissionCodes.ActionsWrite, PermissionCodes.ReportsExport };

    [Fact]
    public void A_governed_decision_is_only_ever_navigation()
    {
        foreach (var k in WinstonProposalCatalogue.All)
        {
            if (k.Tier >= 3) Assert.Equal(ProposalEffects.Navigate, k.Effect);
            foreach (var verb in new[] { "APPROVE_", "REJECT", "PUBLISH", "CERTIFY", "RECOVER", "DELEGATE", "DELETE" }) Assert.DoesNotContain(verb, k.Code);
            Assert.False(string.IsNullOrWhiteSpace(k.WillNot));
        }
    }

    [Fact]
    public void Every_writing_kind_needs_a_permission()
    {
        Assert.All(WinstonProposalCatalogue.All.Where(k => k.Effect is ProposalEffects.Form or ProposalEffects.Write), k => Assert.NotEmpty(k.Permissions));
    }

    [Theory]
    [InlineData("home")]
    [InlineData("finance")]
    [InlineData("property")]
    [InlineData("work-action")]
    [InlineData("work-exception")]
    public void A_page_offers_only_what_the_person_may_do(string page)
    {
        Assert.All(WinstonProposalCatalogue.Offered(page, None, None), k => Assert.Equal(ProposalKinds.TableView, k));
        var offered = WinstonProposalCatalogue.Offered(page, Everything, None);
        Assert.NotEmpty(offered);
        Assert.All(offered, k => Assert.True(WinstonProposalCatalogue.TryGet(k, out _)));
    }

    [Fact]
    public void A_missing_permission_an_unknown_kind_and_a_switched_off_kind_are_refused_alike()
    {
        var p = new ProposalParams(ActionId: Guid.NewGuid(), Text: "Chased the vendor");
        var forbidden = WinstonProposalRules.Preview(ProposalKinds.CommentAction, p, None, None).Problem;
        var unknown = WinstonProposalRules.Preview("APPROVE_REPORT", p, Everything, None).Problem;
        var off = WinstonProposalRules.Preview(ProposalKinds.CommentAction, p, Everything, new HashSet<string> { ProposalKinds.CommentAction }).Problem;
        Assert.NotNull(forbidden);
        Assert.Equal(forbidden, unknown);
        Assert.Equal(forbidden, off);
    }

    [Fact]
    public void A_preview_says_what_will_happen_and_what_will_not()
    {
        var (preview, problem) = WinstonProposalRules.Preview(ProposalKinds.UpdateException, new ProposalParams(ExceptionId: Guid.NewGuid(), StatusCode: "RESOLVED"), Everything, None);
        Assert.Null(problem);
        Assert.Equal(ProposalEffects.Write, preview!.Effect);
        Assert.Contains("RESOLVED", preview.Lines[0]);
        Assert.False(string.IsNullOrWhiteSpace(preview.WillNot));
    }

    [Fact]
    public void Bad_fields_are_refused()
    {
        string? Problem(string kind, ProposalParams p) => WinstonProposalRules.Preview(kind, p, Everything, None).Problem;
        Assert.NotNull(Problem(ProposalKinds.CommentAction, new ProposalParams(Text: "no action")));
        Assert.NotNull(Problem(ProposalKinds.CommentAction, new ProposalParams(ActionId: Guid.NewGuid(), Text: "   ")));
        Assert.NotNull(Problem(ProposalKinds.UpdateException, new ProposalParams(ExceptionId: Guid.NewGuid(), StatusCode: "OPEN")));
        Assert.NotNull(Problem(ProposalKinds.OpenView, new ProposalParams(Route: "//elsewhere.example")));
        Assert.NotNull(Problem(ProposalKinds.OpenApproval, new ProposalParams(Route: "/finance")));
        Assert.NotNull(Problem(ProposalKinds.AddMeetingItem, new ProposalParams(Route: "/me/access", Title: "Access")));
        Assert.NotNull(Problem(ProposalKinds.Annotate, new ProposalParams(Text: "about nothing")));
    }

    [Fact]
    public void Exports_and_report_drafts_need_the_dashboards_own_permission()
    {
        var p = new ProposalParams(Dashboard: "finance", WidgetKey: "property-noi", Title: "Monthly NOI");
        Assert.NotNull(WinstonProposalRules.Preview(ProposalKinds.ExportTable, p, Everything, None).Problem);
        var finance = new HashSet<string>(Everything) { PermissionCodes.FinanceRead };
        Assert.Null(WinstonProposalRules.Preview(ProposalKinds.ExportTable, p, finance, None).Problem);
        Assert.Null(WinstonProposalRules.Preview(ProposalKinds.CreateReportDraft, p, finance, None).Problem);
        Assert.NotNull(WinstonProposalRules.Preview(ProposalKinds.CreateReportDraft, p with { Title = null }, finance, None).Problem);
        Assert.NotNull(WinstonProposalRules.Preview(ProposalKinds.ExportTable, p with { Dashboard = "payroll" }, finance, None).Problem);
        Assert.NotNull(WinstonProposalRules.Preview(ProposalKinds.ExportTable, p with { WidgetKey = "x; DROP" }, finance, None).Problem);
    }

    [Fact]
    public void A_saved_view_needs_a_name_and_a_known_module()
    {
        Assert.Null(WinstonProposalRules.Preview(ProposalKinds.SaveView, new ProposalParams(Title: "West region", ModuleCode: "LEASING"), Everything, None).Problem);
        Assert.NotNull(WinstonProposalRules.Preview(ProposalKinds.SaveView, new ProposalParams(Title: "West region", ModuleCode: "PAYROLL"), Everything, None).Problem);
        Assert.NotNull(WinstonProposalRules.Preview(ProposalKinds.SaveView, new ProposalParams(ModuleCode: "LEASING"), Everything, None).Problem);
    }

    [Fact]
    public void The_later_steps_check_their_own_fields()
    {
        var all = new HashSet<string>(Everything) { PermissionCodes.LeasingRead, PermissionCodes.ForecastManage, PermissionCodes.PartnerRead, PermissionCodes.FinanceRead, PermissionCodes.OperationsRead };
        string? Problem(string kind, ProposalParams p) => WinstonProposalRules.Preview(kind, p, all, None).Problem;
        var scenario = new ProposalParams(Title: "Slower", PaceShiftPoints: -5, RentChangePercent: 0, OfflineBeds: 0);
        Assert.Null(Problem(ProposalKinds.SaveScenario, scenario));
        Assert.NotNull(Problem(ProposalKinds.SaveScenario, scenario with { PaceShiftPoints = 99 }));
        Assert.Null(Problem(ProposalKinds.ResetHome, new ProposalParams()));
        var issue = new ProposalParams(AgreementId: Guid.NewGuid(), Title: "Late report", SeverityCode: "LOW");
        Assert.Null(Problem(ProposalKinds.PartnerIssue, issue));
        Assert.NotNull(Problem(ProposalKinds.PartnerIssue, issue with { SeverityCode = "CRITICAL" }));
        var evidence = new ProposalParams(ProjectId: Guid.NewGuid(), GateId: Guid.NewGuid(), Title: "Permit", ReferenceCode: "DOC-14");
        Assert.Null(Problem(ProposalKinds.GateEvidence, evidence));
        Assert.NotNull(Problem(ProposalKinds.GateEvidence, evidence with { ReferenceCode = "https://example.test/x" }));
        Assert.Null(Problem(ProposalKinds.BulkActions, new ProposalParams(ExceptionIds: [Guid.NewGuid(), Guid.NewGuid()])));
        Assert.NotNull(Problem(ProposalKinds.BulkActions, new ProposalParams(ExceptionIds: Enumerable.Range(0, WinstonProposalCatalogue.MaxBulk + 1).Select(_ => Guid.NewGuid()).ToList())));
    }

    [Fact]
    public void A_change_confirmed_from_Winston_is_marked_in_the_audit_metadata()
    {
        Assert.Null(AuditVia.Metadata(null, false));
        Assert.Contains("\"via\":\"WINSTON\"", AuditVia.Metadata(null, true));
        var both = AuditVia.Metadata(new { status = "OPEN" }, true)!;
        Assert.Contains("\"status\":\"OPEN\"", both);
        Assert.Contains("\"via\":\"WINSTON\"", both);
    }

    [Fact]
    public void The_report_action_forecast_and_meeting_steps_check_their_fields()
    {
        var all = new HashSet<string>(Everything) { PermissionCodes.LeasingRead, PermissionCodes.ForecastManage };
        string? Problem(string kind, ProposalParams p) => WinstonProposalRules.Preview(kind, p, all, None).Problem;
        var id = Guid.NewGuid();
        Assert.Null(Problem(ProposalKinds.SubmitReport, new ProposalParams(ReportId: id)));
        Assert.NotNull(Problem(ProposalKinds.RequestRecipient, new ProposalParams(ReportId: id)));
        Assert.Null(Problem(ProposalKinds.SetSchedule, new ProposalParams(ReportId: id, FrequencyCode: "WEEKLY", TimeZoneCode: "America/Denver")));
        Assert.NotNull(Problem(ProposalKinds.SetSchedule, new ProposalParams(ReportId: id, FrequencyCode: "HOURLY", TimeZoneCode: "America/Denver")));
        Assert.Null(Problem(ProposalKinds.UpdateAction, new ProposalParams(ActionId: id, DueDate: new DateOnly(2026, 12, 31))));
        Assert.NotNull(Problem(ProposalKinds.UpdateAction, new ProposalParams(ActionId: id)));
        Assert.Null(Problem(ProposalKinds.MarkNotificationsRead, new ProposalParams()));
        Assert.NotNull(Problem(ProposalKinds.ForecastVersion, new ProposalParams(ModelCode: "RENT")));
        Assert.NotNull(Problem(ProposalKinds.RecordMeeting, new ProposalParams(PackId: id)));
    }

    [Fact]
    public async Task A_report_the_person_does_not_have_is_refused_at_review()
    {
        var check = new WinstonProposalCheck(null!, new InMemoryReportStore(), null!, null!, null!);
        var user = new InMemoryUserStore();
        user.Add(Guid.NewGuid(), "someone", "Some One", "someone@campusinsights.local", "hash", "ANALYST");
        var record = user.Get("someone");
        Assert.Equal(WinstonProposalCheck.Unreachable, await check.ProblemAsync(record, ProposalKinds.SubmitReport, new ProposalParams(ReportId: Guid.NewGuid()), default));
        Assert.Null(await check.ProblemAsync(record, ProposalKinds.MarkNotificationsRead, new ProposalParams(), default));
    }

    [Fact]
    public void The_switches_turn_off_one_kind_or_all_of_them()
    {
        Assert.Empty(new WinstonOptions().DisabledSet());
        Assert.Equal(new[] { ProposalKinds.Annotate }, new WinstonOptions { DisabledKinds = [ProposalKinds.Annotate, "NOT_A_KIND"] }.DisabledSet().ToArray());
        Assert.Equal(WinstonProposalCatalogue.All.Count, new WinstonOptions { Enabled = false }.DisabledSet().Count);
    }

    [Fact]
    public void The_use_report_counts_by_kind_and_navigation_saves_no_time()
    {
        var rows = WinstonUseReport.ByKind(
        [
            new ProposalCount(ProposalKinds.CommentAction, ProposalOutcomes.Offered, 4),
            new ProposalCount(ProposalKinds.CommentAction, ProposalOutcomes.Confirmed, 3),
            new ProposalCount(ProposalKinds.OpenView, ProposalOutcomes.Confirmed, 10),
        ]);
        var comment = rows.Single(r => r.KindCode == ProposalKinds.CommentAction);
        Assert.Equal(0.75, comment.AcceptanceRate);
        Assert.Null(rows.Single(r => r.KindCode == ProposalKinds.Annotate).AcceptanceRate);
        Assert.Equal(3 * WinstonUseReport.MinutesPerConfirmedStep, WinstonUseReport.EstimatedMinutesSaved(rows));
    }
}
