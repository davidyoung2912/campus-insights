using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class ExceptionRuleTests
{
    private static readonly Guid P1 = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid P2 = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");

    private static ExceptionRuleConfig Rule(string kind, decimal threshold, bool enabled = true) =>
        new("R-1", "Rule", kind, "OTHER", "OCC-001", "FACILITIES", "HIGH", threshold, enabled);

    private static RuleObservation Obs(Guid id, decimal num, decimal? den = null) => new(id, "Property", "USD", num, den, null);

    [Theory]
    [InlineData(89, 100, 90, true)]     // 89 percent is below 90
    [InlineData(90, 100, 90, false)]    // equal is not below
    [InlineData(95, 100, 90, false)]
    public void Occupancy_breaches_only_below_the_threshold(int occupied, int rentable, int threshold, bool breach)
    {
        var raised = ExceptionRules.Evaluate(Rule(ExceptionRules.OccupancyBelow, threshold), [Obs(P1, occupied, rentable)]);
        Assert.Equal(breach, raised.Count == 1);
    }

    [Fact]
    public void A_property_with_no_denominator_is_unknown_not_a_breach()
    {
        Assert.Empty(ExceptionRules.Evaluate(Rule(ExceptionRules.OccupancyBelow, 90), [Obs(P1, 0, 0), Obs(P2, 0, null)]));
    }

    [Fact]
    public void Past_due_is_a_ratio_of_sums_and_carries_the_exposure()
    {
        var o = new RuleObservation(P1, "Property", "USD", 20_000m, 100_000m, 20_000m);
        var raised = Assert.Single(ExceptionRules.Evaluate(Rule(ExceptionRules.PastDueAbove, 15), [o]));
        Assert.Equal(20m, raised.ObservedValue);
        Assert.Equal(20_000m, raised.Exposure);
        Assert.Equal("USD", raised.CurrencyCode);
    }

    [Fact]
    public void Work_orders_breach_above_the_count_and_dataset_rule_at_or_above_the_rank()
    {
        Assert.Empty(ExceptionRules.Evaluate(Rule(ExceptionRules.OverdueWorkOrdersAbove, 5), [Obs(P1, 5)]));
        Assert.Single(ExceptionRules.Evaluate(Rule(ExceptionRules.OverdueWorkOrdersAbove, 5), [Obs(P1, 6)]));
        Assert.Single(ExceptionRules.Evaluate(Rule(ExceptionRules.DatasetStatusAtLeast, 2), [Obs(P1, DataOps.Rank(DataOps.Partial))]));
        Assert.Empty(ExceptionRules.Evaluate(Rule(ExceptionRules.DatasetStatusAtLeast, 2), [Obs(P1, DataOps.Rank(DataOps.Uncertified))]));
    }

    [Fact]
    public void A_disabled_rule_or_unknown_kind_raises_nothing()
    {
        Assert.Empty(ExceptionRules.Evaluate(Rule(ExceptionRules.OverdueWorkOrdersAbove, 0, enabled: false), [Obs(P1, 9)]));
        Assert.Empty(ExceptionRules.Evaluate(Rule("MADE_UP", 0), [Obs(P1, 9)]));
    }

    [Fact]
    public void The_period_is_the_first_of_the_month()
    {
        Assert.Equal(new DateOnly(2026, 12, 1), ExceptionRules.PeriodOf(new DateOnly(2026, 12, 31)));
    }

    [Theory]
    [InlineData(ExceptionRules.OccupancyBelow, 101, false)]
    [InlineData(ExceptionRules.OccupancyBelow, 90, true)]
    [InlineData(ExceptionRules.OverdueWorkOrdersAbove, 2.5, false)]
    [InlineData(ExceptionRules.OverdueWorkOrdersAbove, 3, true)]
    [InlineData(ExceptionRules.DatasetStatusAtLeast, 0, false)]
    [InlineData(ExceptionRules.DatasetStatusAtLeast, 4, true)]
    public void Thresholds_are_checked_for_their_kind(string kind, double threshold, bool valid) =>
        Assert.Equal(valid, ExceptionRules.ThresholdProblem(kind, (decimal)threshold) is null);

    // ---- the service ----

    private sealed class FakeStore : IExceptionRuleStore
    {
        public List<ExceptionRuleRow> Rules { get; } =
        [
            new() { RuleCode = "R-WO", RuleName = "Work orders", RuleKindCode = ExceptionRules.OverdueWorkOrdersAbove, ExceptionTypeCode = "UNIT_TURN", SeverityCode = "MEDIUM", ThresholdValue = 5, IsEnabled = true },
            new() { RuleCode = "R-OFF", RuleName = "Off", RuleKindCode = ExceptionRules.OccupancyBelow, ExceptionTypeCode = "OTHER", SeverityCode = "LOW", ThresholdValue = 90, IsEnabled = false },
        ];
        public HashSet<(string Rule, Guid Property, DateOnly Period)> Raised { get; } = [];
        public Task<IReadOnlyList<ExceptionRuleRow>> RulesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<ExceptionRuleRow>>(Rules);
        public Task<bool> UpdateRuleAsync(string ruleCode, bool? isEnabled, decimal? threshold, string? severity, DateTime now, CancellationToken ct)
        {
            var r = Rules.FirstOrDefault(x => x.RuleCode == ruleCode);
            if (r is null) return Task.FromResult(false);
            if (isEnabled is { } e) r.IsEnabled = e;
            if (threshold is { } t) r.ThresholdValue = t;
            if (severity is not null) r.SeverityCode = severity;
            return Task.FromResult(true);
        }
        public Task<IReadOnlyList<RuleObservation>> ObserveAsync(string kind, string? datasetCode, DateOnly asOf, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<RuleObservation>>([new RuleObservation(P1, "One", null, 9, null, null), new RuleObservation(P2, "Two", null, 2, null, null)]);
        public Task<Guid?> RaiseAsync(string ruleCode, string exceptionCode, RaisedException e, DateOnly period, DateTime now, CancellationToken ct) =>
            Task.FromResult<Guid?>(Raised.Add((ruleCode, e.PropertyId, period)) ? Guid.NewGuid() : null);
        public List<ExceptionNotice> Sent { get; } = [];
        public Task<IReadOnlyList<NoticeRecipient>> RecipientsAsync(IReadOnlyList<string> roleCodes, IReadOnlyList<Guid> propertyIds, DateTime now, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<NoticeRecipient>>(propertyIds.Contains(P1) && roleCodes.Contains("FACILITIES") ? [new NoticeRecipient { UserKey = 7, RoleCode = "FACILITIES", PropertyId = P1 }] : []);
        public Task NotifyAsync(IReadOnlyList<ExceptionNotice> notices, DateTime now, CancellationToken ct) { Sent.AddRange(notices); return Task.CompletedTask; }
    }

    private sealed class Clock : IClock { public DateTime UtcNow => new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc); }
    private sealed class Audit : IAuditLog
    {
        public List<string> Types { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Types.Add(eventType); return Task.CompletedTask; }
    }
    private static readonly UserRecord Admin = new() { Id = 1, PublicId = Guid.NewGuid(), ExternalSubject = "demo.admin", DisplayName = "Admin" };

    [Fact]
    public async Task A_second_run_in_the_same_month_raises_nothing_new()
    {
        var store = new FakeStore();
        var audit = new Audit();
        var svc = new ExceptionRuleService(store, audit, new Clock());

        var first = await svc.RunAsync(Admin, null, CancellationToken.None);
        Assert.Equal(1, first.RulesEvaluated);        // the disabled rule is not evaluated
        Assert.Equal(1, first.Raised);                // only the property over the threshold
        Assert.Equal(0, first.AlreadyRaised);

        var second = await svc.RunAsync(Admin, null, CancellationToken.None);
        Assert.Equal(0, second.Raised);
        Assert.Equal(1, second.AlreadyRaised);        // suppressed, not duplicated
        Assert.Equal(2, audit.Types.Count(t => t == "EXCEPTION_RULES_RUN"));
    }

    [Fact]
    public async Task A_newly_raised_urgent_exception_is_notified_once_and_a_lesser_one_not_at_all()
    {
        var store = new FakeStore();
        var svc = new ExceptionRuleService(store, new Audit(), new Clock());
        await svc.RunScheduledAsync(CancellationToken.None);
        Assert.Empty(store.Sent);                     // the rule is MEDIUM

        store.Raised.Clear();
        store.Rules[0].SeverityCode = "HIGH";
        await svc.RunScheduledAsync(CancellationToken.None);
        await svc.RunScheduledAsync(CancellationToken.None);
        var notice = Assert.Single(store.Sent);       // the second run raises nothing, so it says nothing
        Assert.Equal(7, notice.UserKey);
        Assert.Equal("EXCEPTION", notice.TypeCode);
    }

    private static FreshException New(string kind, Guid property, string? dataset = null, string severity = "HIGH") => new(Guid.NewGuid(), kind, dataset, severity, property, "Title");
    private static NoticeRecipient Person(long key, string role, Guid property) => new() { UserKey = key, RoleCode = role, PropertyId = property };

    [Fact]
    public void A_notice_needs_a_role_that_suits_the_rule_and_the_property_in_scope()
    {
        var notices = ExceptionNotices.Plan([New(ExceptionRules.PastDueAbove, P1)], [Person(1, "FINANCE", P1), Person(2, "FACILITIES", P1), Person(3, "FINANCE", P2)]);
        Assert.Equal(1, Assert.Single(notices).UserKey);
    }

    [Fact]
    public void Many_new_exceptions_become_one_summary_and_a_dataset_is_said_once()
    {
        var owned = New(ExceptionRules.PastDueAbove, P1);
        Assert.Empty(ExceptionNotices.Plan([owned], [Person(1, "FINANCE", P1)], new Dictionary<Guid, long> { [owned.ExceptionId] = 1 }));
        var many = Enumerable.Range(0, ExceptionNotices.MaxPerPerson + 1).Select(_ => New(ExceptionRules.OccupancyBelow, P1)).ToList();
        var summary = Assert.Single(ExceptionNotices.Plan(many, [Person(1, "COO", P1)]));
        Assert.Equal("EXCEPTION_SUMMARY", summary.TypeCode);
        Assert.Null(summary.RelatedId);

        var feed = ExceptionNotices.Plan([New(ExceptionRules.DatasetStatusAtLeast, P1, "FACILITIES"), New(ExceptionRules.DatasetStatusAtLeast, P2, "FACILITIES")], [Person(9, "DATA_ADMIN", P1), Person(9, "DATA_ADMIN", P2)]);
        Assert.Equal("DATA_FEED", Assert.Single(feed).TypeCode);
    }

    [Fact]
    public async Task A_new_month_raises_again()
    {
        var store = new FakeStore();
        var svc = new ExceptionRuleService(store, new Audit(), new Clock());
        await svc.RunAsync(Admin, new DateOnly(2026, 11, 20), CancellationToken.None);
        var december = await svc.RunAsync(Admin, new DateOnly(2026, 12, 2), CancellationToken.None);
        Assert.Equal(1, december.Raised);
    }

    [Fact]
    public async Task A_future_as_of_date_is_refused()
    {
        var svc = new ExceptionRuleService(new FakeStore(), new Audit(), new Clock());
        await Assert.ThrowsAsync<ApiException>(() => svc.RunAsync(Admin, new DateOnly(2026, 12, 8), CancellationToken.None));
    }

    [Fact]
    public async Task Updating_a_rule_validates_the_threshold_for_its_kind_and_is_audited()
    {
        var store = new FakeStore();
        var audit = new Audit();
        var svc = new ExceptionRuleService(store, audit, new Clock());

        await Assert.ThrowsAsync<ApiException>(() => svc.UpdateAsync(Admin, "R-OFF", new ExceptionRuleUpdateRequest(null, 150m, null), CancellationToken.None));
        await Assert.ThrowsAsync<ApiException>(() => svc.UpdateAsync(Admin, "R-OFF", new ExceptionRuleUpdateRequest(null, null, null), CancellationToken.None));
        await Assert.ThrowsAsync<ApiException>(() => svc.UpdateAsync(Admin, "NOPE", new ExceptionRuleUpdateRequest(true, null, null), CancellationToken.None));

        var updated = await svc.UpdateAsync(Admin, "r-off", new ExceptionRuleUpdateRequest(true, 85m, "high"), CancellationToken.None);
        Assert.True(updated.IsEnabled);
        Assert.Equal(85m, updated.ThresholdValue);
        Assert.Equal("HIGH", updated.SeverityCode);
        Assert.Contains("EXCEPTION_RULE_CHANGED", audit.Types);
    }
}
