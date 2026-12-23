using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The TE3 building, people, risk and shared service tools' fixtures (docs/tool-fixtures.md).</summary>
public class SiteToolTests
{
    private static readonly DateOnly AsOf = new(2026, 3, 20);
    private static readonly Dictionary<string, decimal> None = [];
    private static readonly Dictionary<string, string> NoChoice = [];

    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    private static string Name(string code) => code;

    [Fact]
    public void A_project_pays_back_by_the_penalty_it_avoids()
    {
        // 60 against a limit of 50 on 1,000 square feet is 2,500; a fifth less is under the limit.
        var facts = new EnergyFacts([new EnergyYearRow { PropertyCode = "A", CalendarYear = 2025, FloorAreaSqFt = 1000m, EnergyKbtu = 60000m, LimitIntensity = 50m, LimitFromYear = 2027 }], [], [],
            [new EnergyProjectRow { ProjectCode = "P", PropertyCode = "A", Title = "Lights", SavingShare = 0.2m, Cost = 5000m }]);
        Assert.Equal(2m, ToolCalculators.EnergyPayback(facts, Name).Table!.Rows[0].Values[0]);
        Assert.Equal(0.1667m, Fact(ToolCalculators.IntensityCut(facts.Years, Name), "largest"));
    }

    [Fact]
    public void A_full_day_takes_the_place_of_the_oldest()
    {
        var days = new[] { (-2, 0.90m), (-1, 1m), (0, 1m) }.Select(d => new NetworkDayRow { PropertyCode = "A", BuildingName = "B", ServiceDate = AsOf.AddDays(d.Item1), UptimeShare = d.Item2 }).ToList();
        var facts = new NetworkFacts([new NetworkServiceRow { PropertyCode = "A", ProviderName = "P", UptimeTarget = 0.99m, CreditPerDay = 20m }], days, [], []);
        Assert.Equal(1m, Fact(ToolCalculators.UptimeRecovery(facts, AsOf, Name), "longest"));
        Assert.Equal(20m, Fact(ToolCalculators.ServiceCredit(facts, AsOf, Name), "credit"));
    }

    [Fact]
    public void A_key_already_charged_is_not_counted_again()
    {
        var keys = new[] { "K1", "K2" }.Select(c => new AccessKeyRow { KeyCode = c, PropertyCode = "A", KindCode = "FOB", MoveOutDate = AsOf.AddDays(-30) }).ToList();
        var records = new[] { new ReviewRecordRow { KindCode = "KEY_CHARGE", SubjectCode = "K1", StatusCode = ReviewStatus.Pending } };
        Assert.Equal(25m, Fact(ToolCalculators.KeyCharges(keys, records, AsOf, Name, new Dictionary<string, decimal> { ["perKey"] = 25m }), "total"));
    }

    [Fact]
    public void Treatment_days_are_rounded_up()
    {
        var issues = Enumerable.Range(0, 5).Select(i => new UnitIssueRow { ReportCode = $"{i}", PropertyCode = "A", UnitCode = "1", IssueCode = "PEST", ReportedDate = AsOf }).ToList();
        Assert.Equal(2m, Fact(ToolCalculators.TreatmentDays(issues, None), "days"));
        Assert.Equal(1m, Fact(ToolCalculators.RepeatUnits(issues, AsOf, Name), "units"));
    }

    [Fact]
    public void The_training_floor_is_rounded_up_to_a_person()
    {
        var training = new[] { new TrainingRow { PropertyCode = "A", CourseCode = "FIRE", RoleCount = 11, TrainedCount = 8 } };
        Assert.Equal(2m, Fact(ToolCalculators.TrainingFloor(training, Name), "people"));
    }

    [Fact]
    public void Empty_beds_are_counted_on_the_latest_month()
    {
        var events = new[] { new EmergencyEventRow { EventCode = "E", PropertyCode = "A", HazardCode = "FIRE", BedsOutNow = 12, StartDate = AsOf } };
        var properties = new[] { ("A", "C1"), ("B", "C1"), ("D", "C2") }.Select(p => new ReviewPropertyRow { PropertyCode = p.Item1, PropertyName = p.Item1, CampusName = p.Item2 }).ToList();
        BenchmarkRow Row(string code, int month, decimal occupied) => new() { PropertyCode = code, MonthStart = new DateOnly(2026, month, 1), Numerator = occupied, Denominator = 100m };
        var r = ToolCalculators.RelocationRoom(events, [Row("A", 2, 90m), Row("B", 1, 10m), Row("B", 2, 95m), Row("D", 2, 80m)], properties, NoChoice);
        Assert.Equal(5m, Fact(r, "near"));
        Assert.Equal(25m, Fact(r, "all"));
    }

    [Fact]
    public void A_drill_never_recorded_is_due_now()
    {
        var plans = new[] { new ContinuityRow { PropertyCode = "A", PlanReviewedDate = AsOf.AddDays(-400) } };
        var r = ToolCalculators.DrillCalendar(plans, AsOf, Name);
        Assert.Equal(1m, Fact(r, "overdue"));
        Assert.Equal(1m, Fact(r, "soon"));
    }

    [Fact]
    public void Moving_half_the_difference_evens_two_queues()
    {
        var queues = new[] { ("A", 30), ("B", 10) }.Select(q => new TeamQueueRow { TeamCode = q.Item1, WeekStartDate = AsOf, WaitingCount = q.Item2 }).ToList();
        Assert.Equal(20m, Fact(ToolCalculators.QueueRebalance(queues, None), "after"));
    }

    [Fact]
    public void A_high_rated_control_takes_the_large_sample()
    {
        var r = ToolCalculators.SampleSize([new ControlRow { ControlCode = "C", RiskLevel = 3, LikelihoodLevel = 2 }], NoChoice);
        Assert.Equal(40m, Fact(r, "sample"));
        Assert.Equal(2m, Fact(r, "allowed"));
    }
}
