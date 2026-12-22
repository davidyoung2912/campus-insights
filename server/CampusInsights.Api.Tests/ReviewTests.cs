using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Reviews (expansion batch 3): hand-calculated values (docs/kpi-fixtures.md sections 33 to 36), what a page offers and how inputs are read.</summary>
public class ReviewTests
{
    private static readonly DateOnly AsOf = new(2026, 12, 1);

    [Fact]
    public void Utility_band_is_strictly_more_than_fifteen_percent()
    {
        Assert.Equal(0.2m, SupplyReviews.Change(120m, 100m));
        Assert.Null(SupplyReviews.Change(1m, 0m));
        Assert.False(SupplyReviews.OutsideBand(0.15m));
        Assert.True(SupplyReviews.OutsideBand(-0.1501m));
        Assert.False(SupplyReviews.OutsideBand(null));
    }

    [Fact]
    public void Scores_are_ratios_of_sums_and_fall_at_five_points()
    {
        Assert.Equal(33.33m, GrowthReviews.Ratio(100m, 3m));
        Assert.Null(GrowthReviews.Ratio(1m, 0m));
        Assert.True(GrowthReviews.ScoreFell(70m, 75m));
        Assert.False(GrowthReviews.ScoreFell(71m, 75m));
        Assert.False(GrowthReviews.ScoreFell(null, 75m));
    }

    [Fact]
    public void Cover_payback_variance_and_budget()
    {
        Assert.Equal(1.30m, PlanReviews.Dscr(1_300_000m, 1_000_000m));
        Assert.Equal(10.8m, PlanReviews.Payback(410_000m, 38_000m));
        Assert.Null(PlanReviews.Payback(1m, 0m));
        Assert.True(PlanReviews.IsMaterial(105_000m, 100_000m));
        Assert.False(PlanReviews.IsMaterial(104_999m, 100_000m));
        Assert.False(PlanReviews.IsMaterial(1_005_000m, 1_000_000m));
        Assert.False(PlanReviews.IsMaterial(9_000m, 0m));
        Assert.Equal(430_000m, PlanReviews.ProposedNoi(1_000_000m, 600_000m, 900, 1000, 3m, 90m, 0m));
        Assert.Equal(421_500m, PlanReviews.ProposedNoi(1_000_000m, 600_000m, 900, 1000, 3m, 94.5m, 10m));
        Assert.Null(PlanReviews.ProposedNoi(1m, 1m, 0, 1000, 0m, 90m, 0m));
    }

    [Fact]
    public void Overtime_share_and_risk_score()
    {
        Assert.Equal(0.08m, WorkforceRiskReviews.OvertimeShare(8m, 100m));
        Assert.Null(WorkforceRiskReviews.OvertimeShare(8m, 0m));
        Assert.Equal(20, WorkforceRiskReviews.RiskScore(5, 4));
    }

    private static ReviewRecordRow Request(bool mine, string status = "PENDING") => new()
    {
        RecordId = Guid.NewGuid(), KindCode = "PURCHASE_REQUEST", Title = "Readers", Amount = 100m, StatusCode = status, IsMine = mine, RequestedDate = AsOf, Sequence = 1,
    };

    private static BuiltReview Page(IReadOnlyList<ReviewRecordRow> records, params string[] permissions)
    {
        var page = new ReviewPage(ReviewCatalog.Find("contracts")!, AsOf, permissions.ToHashSet(), [], records);
        page.RecordList("requests", "Purchase requests", ["PURCHASE_REQUEST"], [], "None.");
        return page.Build("basis");
    }

    [Fact]
    public void A_page_offers_a_decision_only_to_a_second_person_with_the_permission()
    {
        var other = Request(mine: false);
        Assert.Equal(["approve-purchase", "reject-purchase"], Page([other], PermissionCodes.SupplyApprove).Data.Lists[0].Rows[0].Actions.Select(a => a.ActionCode).ToArray());
        Assert.Empty(Page([Request(mine: true)], PermissionCodes.SupplyApprove).Targets);
        Assert.Empty(Page([other], PermissionCodes.SupplyWork).Targets);
        Assert.Empty(Page([Request(mine: false, "APPROVED")], PermissionCodes.SupplyApprove).Targets);
    }

    [Fact]
    public void A_live_record_stops_a_second_one_for_the_same_row()
    {
        var live = new ReviewRecordRow { KindCode = "CONTRACT_RENEWAL", SubjectCode = "CON-1", StatusCode = "OPEN" };
        var page = new ReviewPage(ReviewCatalog.Find("contracts")!, AsOf, new HashSet<string> { PermissionCodes.SupplyWork }, [], [live]);
        page.List("contracts", "Contracts", [("Contract", "TEXT")], [new ReviewLine("CON-1", ["CON-1"], "one", Actions: ["start-renewal"]), new ReviewLine("CON-2", ["CON-2"], "two", Actions: ["start-renewal"])], "None.");
        var built = page.Build("basis");
        Assert.Equal(["CON-2"], built.Targets.Keys.ToArray());
    }

    [Fact]
    public void Approvals_inbox_takes_only_what_this_person_can_decide()
    {
        var approver = new HashSet<string> { PermissionCodes.FinanceRead, PermissionCodes.SupplyApprove };
        Assert.True(ReviewCatalog.AwaitsDecision("contracts", "PURCHASE_REQUEST", "PENDING", false, approver));
        Assert.False(ReviewCatalog.AwaitsDecision("contracts", "PURCHASE_REQUEST", "PENDING", true, approver));
        Assert.False(ReviewCatalog.AwaitsDecision("capital", "CHANGE_ORDER", "PENDING", false, approver));
        var reviewer = new HashSet<string> { PermissionCodes.PlanWork, PermissionCodes.PlanReview };
        Assert.True(ReviewCatalog.AwaitsDecision("close", "BUDGET", "PENDING", false, reviewer));
        Assert.False(ReviewCatalog.AwaitsDecision("close", "BUDGET", "REVIEWED", false, reviewer));
    }

    [Fact]
    public void Inputs_are_checked_against_the_action_fields()
    {
        var property = Guid.NewGuid();
        var rule = ReviewCatalog.Rule("contracts", "request-purchase")!;
        var (values, errors) = ReviewCatalog.Read(rule, new Dictionary<string, string?> { ["propertyId"] = property.ToString(), ["title"] = " Readers ", ["amount"] = "120.50", ["choice"] = "SECURITY" }, AsOf, [property]);
        Assert.Empty(errors);
        Assert.Equal(new ReviewValues(property, "Readers", 120.50m, Choice: "SECURITY"), values);

        var (_, bad) = ReviewCatalog.Read(rule, new Dictionary<string, string?> { ["propertyId"] = Guid.NewGuid().ToString(), ["amount"] = "0", ["choice"] = "OTHER" }, AsOf, [property]);
        Assert.Equal(["amount", "choice", "propertyId", "title"], bad.Keys.Order().ToArray());

        var renewal = ReviewCatalog.Rule("contracts", "start-renewal")!;
        var (_, past) = ReviewCatalog.Read(renewal, new Dictionary<string, string?> { ["choice"] = "RENEW", ["targetDate"] = "2026-11-30" }, AsOf, []);
        Assert.Equal(["targetDate"], past.Keys.ToArray());
    }

    [Fact]
    public void The_catalogue_holds_together()
    {
        foreach (var rule in ReviewCatalog.Actions)
        {
            Assert.NotNull(ReviewCatalog.Find(rule.Review));
            Assert.All(rule.Fields, f => Assert.Contains(f.Key, (string[])["title", "note", "amount", "secondAmount", "thirdAmount", "fourthAmount", "fifthAmount", "targetDate", "choice"]));
            if (rule.SecondPerson) Assert.Equal(ReviewMode.Transition, rule.Mode);
            if (rule.Mode == ReviewMode.Transition) Assert.True(AskCatalog.Find(rule.Kind) is not null || ReviewCatalog.Actions.Any(a => a.Review == rule.Review && a.Kind == rule.Kind && a.Mode != ReviewMode.Transition), rule.ActionCode);
        }
        Assert.Equal(ReviewCatalog.Actions.Count, ReviewCatalog.Actions.Select(a => (a.Review, a.ActionCode)).Distinct().Count());
    }

    [Fact]
    public void Covenant_headroom_is_a_ratio_of_sums_and_breaches_below_the_threshold()
    {
        // Income 1,300,000 against debt service 1,000,000 and a 1.25 minimum: 50,000 over 1,000,000.
        var observed = new RuleObservation(Guid.NewGuid(), "P", null, 50_000m, 1_000_000m, null);
        Assert.Equal(0.05m, ExceptionRules.Value(ExceptionRules.CovenantHeadroomBelow, observed));
        Assert.True(ExceptionRules.Breaches(ExceptionRules.CovenantHeadroomBelow, 0.05m, 0.15m));
        Assert.False(ExceptionRules.Breaches(ExceptionRules.CovenantHeadroomBelow, 0.15m, 0.15m));
        Assert.Null(ExceptionRules.ThresholdProblem(ExceptionRules.CovenantHeadroomBelow, 0.15m));
        Assert.All(ExceptionRules.Kinds, k => Assert.NotEqual("Unknown rule kind.", ExceptionRules.ThresholdProblem(k, 2m)));
    }
}

public class ValueAndCashTests
{
    [Fact]
    public void The_value_bridge_runs_from_the_earlier_total_to_the_later()
    {
        var rows = new[]
        {
            new CampusInsights.Api.Data.ReviewValuationRow { PropertyCode = "A", ValuationDate = new DateOnly(2025, 12, 31), ValueAmount = 100m },
            new CampusInsights.Api.Data.ReviewValuationRow { PropertyCode = "B", ValuationDate = new DateOnly(2025, 12, 31), ValueAmount = 200m },
            new CampusInsights.Api.Data.ReviewValuationRow { PropertyCode = "A", ValuationDate = new DateOnly(2026, 6, 30), ValueAmount = 110m },
            new CampusInsights.Api.Data.ReviewValuationRow { PropertyCode = "B", ValuationDate = new DateOnly(2026, 6, 30), ValueAmount = 190m },
        };
        var points = CampusInsights.Api.Metrics.PlanReviews.ValueBridge(rows, code => code);
        Assert.Equal(new double?[] { 300, 10, -10, 300 }, points.Select(p => p.Y).ToArray());
        Assert.Empty(CampusInsights.Api.Metrics.PlanReviews.ValueBridge(rows[..2], code => code));
    }

    [Fact]
    public void Cash_left_is_income_less_each_outflow()
    {
        var points = CampusInsights.Api.Metrics.PlanReviews.CashWaterfall(new CampusInsights.Api.Data.CashRow { Noi = 1000m, Interest = 300m, Principal = 100m, Reserve = 50m, CapitalSpend = 200m });
        Assert.Equal(350d, points[^1].Y);
    }
}
