using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL7: what staff may send, who it reaches, when a second person is needed, and the two rates the page reads. Pure rules, no database (docs/kpi-fixtures.md sections 42 and 43).</summary>
public class ResidentCommsRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    private static readonly AudienceMember[] Property =
    [
        new(1, "RA-1", "U-101", "B-1", LivingStages.PreArrival),
        new(2, "RA-2", "U-102", "B-1", LivingStages.MoveIn),
        new(3, "RA-3", "U-103", "B-1", LivingStages.Daily),
        new(4, "RA-4", "U-201", "B-2", LivingStages.Community),
        new(5, "RA-5", "U-202", "B-2", LivingStages.Renewal),
        new(6, "RA-6", "U-203", "B-2", LivingStages.MoveOut),
    ];

    [Fact]
    public void Staff_send_notices_requests_and_acknowledgements_only()
    {
        Assert.All(ResidentCommsRules.Sendable, t => Assert.Contains(t.Kind, new[] { "NOTICE", "REQUEST", "ACKNOWLEDGEMENT" }));
        Assert.DoesNotContain(ResidentCommsRules.Sendable, t => t.Kind is "STATUS_UPDATE" or "PULSE");
        Assert.Null(ResidentCommsRules.FindSendable("STATUS_REPAIR"));
        Assert.Null(ResidentCommsRules.FindSendable("PULSE_SETTLED_IN"));
        Assert.NotNull(ResidentCommsRules.FindSendable("REQ_INSURANCE"));
    }

    [Fact]
    public void Every_sendable_template_has_a_fixed_sentence_and_staff_write_nothing()
    {
        foreach (var t in ResidentCommsRules.Sendable)
        {
            var body = ResidentCommsRules.Body(t, null);
            Assert.False(string.IsNullOrWhiteSpace(body), t.Code);
            Assert.NotEqual(t.Title + ".", body); // a fallback means a sentence is missing
            if (t.AckCode is not null) Assert.NotNull(AckCatalog.Latest(t.AckCode));
        }
    }

    [Fact]
    public void A_day_is_added_to_the_fixed_sentence_for_a_notice_that_takes_one()
    {
        var outage = ResidentCommsRules.FindSendable("NOTICE_OUTAGE")!;
        Assert.True(ResidentCommsRules.TakesDate(outage));
        Assert.EndsWith(" On 16 December 2026.", ResidentCommsRules.Body(outage, new DateOnly(2026, 12, 16)));
        Assert.False(ResidentCommsRules.TakesDate(ResidentCommsRules.FindSendable("REQ_INSURANCE")!));
        Assert.False(ResidentCommsRules.TakesDate(ResidentCommsRules.FindSendable("NOTICE_RENT_REMINDER")!));
    }

    [Fact]
    public void A_send_is_checked_before_the_audience_is_read()
    {
        Assert.Empty(ResidentCommsRules.Problems("NOTICE_EVENT", "PROPERTY", null, Today.AddDays(3), Today));
        Assert.Contains("templateCode", ResidentCommsRules.Problems("STATUS_REPAIR", "PROPERTY", null, null, Today).Keys);
        Assert.Contains("audienceKind", ResidentCommsRules.Problems("NOTICE_EVENT", "EVERYONE", null, null, Today).Keys);
        Assert.Contains("audienceCode", ResidentCommsRules.Problems("NOTICE_EVENT", "UNIT", " ", null, Today).Keys);
        Assert.Contains("audienceCode", ResidentCommsRules.Problems("NOTICE_EVENT", "PHASE", "MIDDLE", null, Today).Keys);
        Assert.Empty(ResidentCommsRules.Problems("NOTICE_EVENT", "PHASE", "DAILY", null, Today));
        Assert.Contains("onDate", ResidentCommsRules.Problems("REQ_INSURANCE", "PROPERTY", null, Today.AddDays(2), Today).Keys);
        Assert.Contains("onDate", ResidentCommsRules.Problems("NOTICE_EVENT", "PROPERTY", null, Today.AddDays(-1), Today).Keys);
        Assert.Contains("onDate", ResidentCommsRules.Problems("NOTICE_EVENT", "PROPERTY", null, Today.AddDays(ResidentCommsParameters.MaxNoticeDaysAhead + 1), Today).Keys);
    }

    [Theory]
    [InlineData("ACCOUNT", "ra-3", 1)]
    [InlineData("UNIT", "U-102", 1)]
    [InlineData("BUILDING", "B-2", 3)]
    [InlineData("PHASE", "DAILY", 1)]
    [InlineData("PROPERTY", null, 6)]
    public void An_audience_is_one_account_a_unit_a_building_a_phase_or_the_property(string kind, string? code, int size)
    {
        // A template for every phase, so only the audience narrows the list.
        var everyPhase = ResidentCommsRules.FindSendable("NOTICE_OUTAGE")!;
        Assert.Equal(size, ResidentCommsRules.Plan(Property, kind, code, everyPhase).Receivers.Count);
    }

    [Fact]
    public void A_resident_in_another_phase_is_left_out_and_counted_never_sent_the_wrong_message()
    {
        var insurance = ResidentCommsRules.FindSendable("REQ_INSURANCE")!; // pre-arrival only
        var plan = ResidentCommsRules.Plan(Property, "PROPERTY", null, insurance);
        Assert.Equal([1L], plan.Receivers.Select(r => r.ProfileKey));
        Assert.Equal(5, plan.NotInPhase);
        Assert.False(plan.NeedsApproval);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(6, true)]
    public void More_residents_than_the_threshold_need_a_second_person(int size, bool needs) => Assert.Equal(needs, ResidentCommsRules.NeedsApproval(size));

    [Fact]
    public void A_send_is_decided_by_someone_other_than_the_requester()
    {
        Assert.False(ResidentCommsRules.MayDecide(7, 7));
        Assert.True(ResidentCommsRules.MayDecide(7, 8));
    }

    [Fact]
    public void The_four_resident_rules_are_exception_kinds_with_wording_and_a_threshold()
    {
        string[] kinds = [ExceptionRules.ResidentRequestsOverdueAbove, ExceptionRules.ResidentDisputesAbove, ExceptionRules.ResidentLowPulsesAbove, ExceptionRules.ResidentUrgentUnansweredAbove];
        foreach (var k in kinds)
        {
            Assert.True(ExceptionRules.IsKind(k));
            Assert.Equal("COUNT", ExceptionRules.Unit(k));
            Assert.Null(ExceptionRules.ThresholdProblem(k, 2m));
            Assert.NotNull(ExceptionRules.ThresholdProblem(k, -1m));
            var rule = new ExceptionRuleConfig("R", "Rule", k, "OTHER", null, null, "HIGH", 0m, true);
            Assert.Contains("Harborstone", ExceptionRules.Title(rule, "Harborstone"));
            Assert.Contains("(R)", ExceptionRules.Description(rule, 2m));
        }
        // One dispute is above a threshold of 0; none is not.
        var dispute = new ExceptionRuleConfig("R", "Rule", ExceptionRules.ResidentDisputesAbove, "OTHER", null, null, "HIGH", 0m, true);
        var seen = ExceptionRules.Evaluate(dispute, [new RuleObservation(Guid.NewGuid(), "Harborstone", null, 1m, null, null), new RuleObservation(Guid.NewGuid(), "Other", null, 0m, null, null)]);
        Assert.Single(seen);
    }
}

public class ResidentCommsCalculatorTests
{
    private static readonly Guid P = Guid.NewGuid();

    [Fact]
    public void The_acknowledgement_rate_is_acknowledged_over_issued_and_has_no_value_when_none_were_issued()
    {
        // The seed: 6 acknowledgements issued, 1 acknowledged (docs/kpi-fixtures.md section 42), 16.7 percent.
        Assert.Equal(16.7m, ResidentCommsCalculator.AcknowledgementRate(6, 1));
        Assert.Null(ResidentCommsCalculator.AcknowledgementRate(0, 0));
        Assert.Equal(0m, ResidentCommsCalculator.AcknowledgementRate(3, 0));
    }

    [Fact]
    public void Answer_time_is_total_days_over_items_answered_and_has_no_value_when_none_were_answered()
    {
        Assert.Equal(2.0m, ResidentCommsCalculator.AnswerTime(3, 6.0m));
        Assert.Equal(1.7m, ResidentCommsCalculator.AnswerTime(3, 5.0m));
        Assert.Null(ResidentCommsCalculator.AnswerTime(0, 0m));
    }

    [Fact]
    public void A_total_is_a_ratio_of_sums_never_an_average_of_ratios()
    {
        // Two phases: 1 of 1 acknowledged (100 percent) and 1 of 3 (33.3 percent). The average of the rates is 66.7; the ratio of the sums is 2 over 4, 50.0.
        CommsAggregate[] rows =
        [
            new(P, "Harborstone", "DAILY", 2, 1, 0, 0, 1, 1, 1, 1.0m),
            new(P, "Harborstone", "MOVE_OUT", 5, 3, 1, 1, 3, 1, 2, 5.0m),
        ];
        var total = ResidentCommsCalculator.Total(rows);
        Assert.Equal(7, total.Issued);
        Assert.Equal(4, total.Open);
        Assert.Equal(1, total.Overdue);
        Assert.Equal(1, total.Disputed);
        Assert.Equal(50.0m, total.AckRatePercent);
        Assert.Equal(2.0m, total.AnswerDays); // 6 days over 3 answered
        var phases = ResidentCommsCalculator.ByPropertyAndPhase(rows, LivingStages.Journey);
        Assert.Equal(["DAILY", "MOVE_OUT"], phases.Select(p => p.StageCode));
        Assert.Equal(100.0m, phases[0].AckRatePercent);
        Assert.Equal(33.3m, phases[1].AckRatePercent);
    }

    [Fact]
    public void A_property_with_no_acknowledgements_has_no_rate_not_zero()
    {
        var line = ResidentCommsCalculator.Line("Harborstone", null, [new(P, "Harborstone", "DAILY", 2, 1, 0, 0, 0, 0, 0, 0m)]);
        Assert.Null(line.AckRatePercent);
        Assert.Null(line.AnswerDays);
    }
}
