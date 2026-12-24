using System.Reflection;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace CampusInsights.Api.Tests;

/// <summary>Winston's briefing rules (X4): pure, one fixture per rule.</summary>
public class WinstonBriefingTests
{
    private static readonly DateOnly Today = new(2026, 12, 7);

    private static ExceptionSummary Exc(string severity, string title = "Leasing pace behind", string? property = "Bay Court") =>
        new(Guid.NewGuid(), severity, "OPEN", title, null, Guid.NewGuid(), property);

    private static ActionItem Act(DateOnly? due, string status = "IN_PROGRESS", string title = "Call the vendor") =>
        new(Guid.NewGuid(), "ACT-1", null, null, null, null, null, Guid.NewGuid(), title, null, "MEDIUM", status, due, DateTime.UtcNow, null, due is { } d && d < Today);

    [Fact]
    public void A_quiet_day_has_no_items()
    {
        Assert.Empty(WinstonBriefingRules.Build([], [], [], Today, true));
        Assert.Empty(WinstonBriefingRules.Build([], [], [Act(Today.AddDays(30)), Act(null)], Today, true));
    }

    [Fact]
    public void Board_deadlines_and_flagged_field_checks_are_said_once_each_and_only_when_there_are_some()
    {
        var items = WinstonBriefingRules.Build([], [], [], Today, false, new BriefingSignals(BoardAtRisk: 3, FieldChecksFlagged: 1));
        Assert.Equal(new[] { "/reviews/opportunities", "/work/field" }, items.Select(i => i.Route).ToArray());
        Assert.Empty(WinstonBriefingRules.Build([], [], [], Today, false, new BriefingSignals(BoardAtRisk: 0)));
    }

    [Fact]
    public void Critical_exceptions_come_before_high_and_carry_a_prefill_proposal_only_when_the_person_may_act()
    {
        var c = Exc("CRITICAL");
        var h = Exc("HIGH");
        var items = WinstonBriefingRules.Build([c], [h], [], Today, canCreateAction: true);
        Assert.Equal(new[] { "CRITICAL", "HIGH" }, items.Select(i => i.Severity).ToArray());
        Assert.Equal($"EXCEPTION:{c.ExceptionId}", items[0].Code);
        Assert.Equal(BriefingKinds.CreateAction, items[0].Proposal);
        Assert.Equal(c.ExceptionId, items[0].ExceptionId);
        Assert.Equal("Leasing pace behind", items[0].Subject);
        Assert.Null(WinstonBriefingRules.Build([c], [], [], Today, canCreateAction: false)[0].Proposal);
    }

    [Fact]
    public void Each_severity_is_capped()
    {
        var many = Enumerable.Range(0, 6).Select(_ => Exc("CRITICAL")).ToList();
        Assert.Equal(WinstonBriefingParameters.ExceptionItemsPerSeverity, WinstonBriefingRules.Build(many, [], [], Today, true).Count);
    }

    [Fact]
    public void Overdue_actions_are_one_item_naming_the_oldest_and_a_finished_action_never_counts()
    {
        var items = WinstonBriefingRules.Build([], [], [Act(Today.AddDays(-2), title: "Newer"), Act(Today.AddDays(-9), title: "Oldest"), Act(Today.AddDays(-30), "COMPLETED"), Act(Today.AddDays(-30), "CANCELLED")], Today, true);
        var item = Assert.Single(items);
        Assert.Equal("ACTIONS_OVERDUE:2", item.Code);
        Assert.Contains("Oldest", item.Text);
        Assert.Contains("2 of your actions are overdue", item.Text);
        Assert.Equal("/work?tab=actions&view=mine", item.Route);
    }

    [Fact]
    public void A_single_overdue_action_links_to_itself()
    {
        var a = Act(Today.AddDays(-1));
        var item = Assert.Single(WinstonBriefingRules.Build([], [], [a], Today, true));
        Assert.Equal($"/work/actions/{a.ActionId}", item.Route);
    }

    [Fact]
    public void Due_soon_means_today_through_the_window_and_not_later()
    {
        Assert.Single(WinstonBriefingRules.Build([], [], [Act(Today)], Today, true));
        Assert.Single(WinstonBriefingRules.Build([], [], [Act(Today.AddDays(WinstonBriefingParameters.DueSoonDays))], Today, true));
        Assert.Empty(WinstonBriefingRules.Build([], [], [Act(Today.AddDays(WinstonBriefingParameters.DueSoonDays + 1))], Today, true));
    }

    [Fact]
    public void The_briefing_never_exceeds_its_limit_and_every_item_states_its_rule_and_an_in_app_route()
    {
        var items = WinstonBriefingRules.Build(Enumerable.Range(0, 3).Select(_ => Exc("CRITICAL")).ToList(), Enumerable.Range(0, 3).Select(_ => Exc("HIGH")).ToList(), [Act(Today.AddDays(-3)), Act(Today)], Today, true, Everything);
        Assert.Equal(WinstonBriefingParameters.MaxItems, items.Count);
        Assert.All(items, i => { Assert.NotEmpty(i.Rule); Assert.StartsWith("/", i.Route); Assert.DoesNotContain("//", i.Route); });
    }

    [Fact]
    public void A_long_or_odd_title_is_cut_and_stripped_of_control_characters()
    {
        var e = Exc("HIGH", "x\n" + new string('y', 300));
        var text = WinstonBriefingRules.Build([], [e], [], Today, true)[0].Text;
        Assert.DoesNotContain('\n', text);
        Assert.True(text.Length < 200);
    }

    [Fact]
    public void A_source_the_person_cannot_read_is_skipped_and_a_zero_count_raises_nothing()
    {
        Assert.Empty(WinstonBriefingRules.Build([], [], [], Today, true, new BriefingSignals()));
        Assert.Empty(WinstonBriefingRules.Build([], [], [], Today, true, new BriefingSignals(0, 0, 0, null, 0, 0)));
    }

    [Fact]
    public void Approvals_stale_data_and_grants_each_become_one_item_with_a_rule_and_a_screen()
    {
        var items = WinstonBriefingRules.Build([], [], [], Today, false, new BriefingSignals(2, 1, 3, "STALE", 4, 5));
        Assert.Equal(new[] { "DATA_ATTENTION:3:STALE", "APPROVALS_REPORTS:2", "APPROVALS_ACCESS:1", "GRANTS_EXPIRING:4", "GRANTS_REVIEW:5" }, items.Select(i => i.Code).ToArray());
        Assert.All(items, i => { Assert.False(string.IsNullOrWhiteSpace(i.Rule)); Assert.StartsWith("/me/", i.Route); Assert.Null(i.Proposal); });
        Assert.Equal("HIGH", items[0].Severity);
    }

    [Fact]
    public void A_critical_exception_outranks_data_and_approvals_and_the_list_stays_within_the_limit()
    {
        var items = WinstonBriefingRules.Build([Exc("CRITICAL"), Exc("CRITICAL", "Rent roll gap")], [Exc("HIGH")], [Act(Today.AddDays(-2))], Today, true, new BriefingSignals(2, 1, 3, "FAILED", 4, 5));
        Assert.True(items.Count <= WinstonBriefingParameters.MaxItems);
        Assert.Equal(new[] { "CRITICAL", "CRITICAL", "HIGH", "HIGH", "HIGH" }, items.Take(5).Select(i => i.Severity).ToArray());
    }

    [Fact]
    public void Pace_behind_last_year_and_noi_under_budget_are_said_only_past_their_thresholds()
    {
        Assert.Empty(WinstonBriefingRules.FromSignals(new BriefingSignals(PaceDeltaPoints: -0.9m, PaceMatchedProperties: 4, NoiVariance: -9m, NoiBudget: 1000m, Currency: "USD", NoiThroughMonth: "2026-11")));
        Assert.Empty(WinstonBriefingRules.FromSignals(new BriefingSignals(PaceDeltaPoints: 3m, PaceMatchedProperties: 4, NoiVariance: 500m, NoiBudget: 1000m)));
        Assert.Empty(WinstonBriefingRules.FromSignals(new BriefingSignals(PaceDeltaPoints: -9m, PaceMatchedProperties: 0, NoiVariance: -500m, NoiBudget: 0m)));

        var items = WinstonBriefingRules.FromSignals(new BriefingSignals(PaceDeltaPoints: -2.5m, PaceMatchedProperties: 4, NoiVariance: -60m, NoiBudget: 1000m, Currency: "USD", NoiThroughMonth: "2026-11"));
        Assert.Equal(new[] { "PACE_BEHIND:2.5", "NOI_UNDER_BUDGET:2026-11" }, items.Select(i => i.Code).ToArray());
        Assert.Equal("MEDIUM", items[0].Severity);
        Assert.Equal("HIGH", items[1].Severity);
        Assert.Contains("6.0%", items[1].Text);
    }

    private static readonly BriefingSignals Everything = new(2, 1, 3, "STALE", 4, 5, Behind: new BehindSignal(2, "OCC-001", "Physical occupancy", "3.0 points below last year"),
        PartnerOverdue: 1, PartnerDueSoon: 2, LegalOverdue: 3, LegalDueSoon: 4, MilestonesOverdue: 5, GatesAwaitingDecision: 1, WorkOrdersOverdue: 6, VehiclesWithoutSnapshot: 1);

    [Fact]
    public void Each_persona_signal_is_one_item_with_a_rule_and_a_screen_and_a_zero_says_nothing()
    {
        var items = WinstonBriefingRules.FromSignals(Everything with { ReportsAwaitingApproval = 0, DelegationsAwaitingDecision = 0, DatasetsNeedingAttention = 0, GrantsExpiringSoon = 0, GrantsReviewOverdue = 0 });
        Assert.Equal(new[] { "MEASURES_BEHIND:2:OCC-001", "PARTNER_OVERDUE:1", "LEGAL_OVERDUE:3", "PARTNER_DUE:2", "LEGAL_DUE:4", "MILESTONES_OVERDUE:5", "GATES_WAITING:1", "WORK_ORDERS_OVERDUE:6", "VEHICLES_NO_SNAPSHOT:1" }, items.Select(i => i.Code).ToArray());
        Assert.All(items, i => { Assert.NotEmpty(i.Rule); Assert.StartsWith("/", i.Route); Assert.NotEqual("CRITICAL", i.Severity); });
        Assert.Equal("/kpi/OCC-001", items[0].Route);
        Assert.Empty(WinstonBriefingRules.FromSignals(new BriefingSignals(PartnerOverdue: 0, WorkOrdersOverdue: 0)));
    }

    [Fact]
    public void Only_a_measure_that_stands_behind_is_counted()
    {
        KpiCard Card(string code, string status) => new(code, code, new KpiMetric(code, code, "PERCENT", 0.5m, "SYNTHETIC_CERTIFIED", "1", Yardstick: new KpiYardstick("STANDARD", status, "words")));
        Assert.Null(WinstonBriefingRules.Behind([Card("A", "WATCH"), Card("B", "ON_TRACK")]));
        var behind = WinstonBriefingRules.Behind([Card("A", "WATCH"), Card("B", "BEHIND"), Card("C", "BEHIND")])!;
        Assert.Equal((2, "B"), (behind.Count, behind.MetricCode));
    }

    [Fact]
    public async Task A_source_that_fails_after_the_caller_has_gone_stops_the_briefing()
    {
        var access = Stub<IAccessService>.Of((_, _) => Task.FromResult<IReadOnlySet<string>>(new HashSet<string> { PermissionCodes.ReportsApprove, PermissionCodes.AdminData }));
        // SqlClient's "Operation cancelled by user" is a SqlException, which cannot be constructed here; any exception other than OperationCanceledException stands for it.
        var reports = Stub<IReportStore>.Of((method, _) => throw new InvalidOperationException("Operation cancelled by user."));
        T Never<T>() where T : class => Stub<T>.Of((method, _) => throw new NotSupportedException(method));
        var service = new WinstonBriefingService(Never<IActionService>(), access, reports, Never<IDataOpsService>(), Never<IAccessAdminService>(), Never<ILeasingService>(), Never<IFinanceService>(),
            Never<IHomeScorecardService>(), Never<IPartnershipService>(), Never<ILegalService>(), Never<IDevelopmentService>(), Never<IDevelopmentGateStore>(), Never<IFacilitiesService>(), Never<IInvestorService>(),
            Never<IClock>(), NullLogger<WinstonBriefingService>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.BriefAsync(new UserRecord { Id = 1 }, "LEGAL_RISK", Today, new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task Without_portfolio_read_no_exception_or_action_is_read_and_the_other_sources_still_report()
    {
        var read = new List<string>();
        var access = Stub<IAccessService>.Of((_, _) => Task.FromResult<IReadOnlySet<string>>(new HashSet<string> { PermissionCodes.ReportsApprove }));
        var reports = Stub<IReportStore>.Of((method, _) => method == nameof(IReportStore.CountPendingForApproverAsync) ? Task.FromResult(2) : throw new NotSupportedException(method));
        T Never<T>() where T : class => Stub<T>.Of((method, _) => { read.Add($"{typeof(T).Name}.{method}"); throw new NotSupportedException(method); });
        var service = new WinstonBriefingService(Never<IActionService>(), access, reports, Never<IDataOpsService>(), Never<IAccessAdminService>(), Never<ILeasingService>(), Never<IFinanceService>(),
            Never<IHomeScorecardService>(), Never<IPartnershipService>(), Never<ILegalService>(), Never<IDevelopmentService>(), Never<IDevelopmentGateStore>(), Never<IFacilitiesService>(), Never<IInvestorService>(),
            Never<IClock>(), NullLogger<WinstonBriefingService>.Instance);

        var data = await service.BriefAsync(new UserRecord { Id = 1 }, "LEGAL_RISK", Today, CancellationToken.None);

        Assert.Empty(read);
        Assert.Equal("APPROVALS_REPORTS:2", Assert.Single(data.Items).Code);
    }
}

/// <summary>A stand-in for any interface: every call goes to one handler, so a test can fail on a read that should not happen.</summary>
public class Stub<T> : DispatchProxy where T : class
{
    private Func<string, object?[]?, object?> _handler = (method, _) => throw new NotSupportedException(method);

    public static T Of(Func<string, object?[]?, object?> handler)
    {
        var proxy = Create<T, Stub<T>>();
        ((Stub<T>)(object)proxy)._handler = handler;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => _handler(targetMethod!.Name, args);
}
