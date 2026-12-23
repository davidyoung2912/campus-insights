using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services.Slack;

namespace CampusInsights.Api.Tests;

/// <summary>A pretend Slack with nothing in it.</summary>
public sealed class EmptySlack : ISlackHealthReader, ISlackShareListReader
{
    public Task<SlackHealthData> HealthAsync(CancellationToken ct) =>
        Task.FromResult(new SlackHealthData(true, "Simulated", false, null, new SlackQueueData(0, 0, 0, 0, null, null), [], [], []));

    public Task<SlackExternalData> ListAsync(UserRecord user, IReadOnlySet<string> have, CancellationToken ct) =>
        Task.FromResult(new SlackExternalData("Simulated", [], [], false, new DateOnly(2027, 1, 1)));
}

/// <summary>The Me tools' fixtures (docs/tool-fixtures.md).</summary>
public class MeToolTests
{
    private static readonly ToolChooserData NoChoice = new("x", "X", null, []);
    private static readonly Dictionary<string, decimal> None = [];

    private static decimal? Value(ToolResultData data, string key) => data.Facts.Single(f => f.Key == key).Value;

    private static MeetingDetail Meeting(params MeetingTopicData[] topics) =>
        new(Guid.NewGuid(), "Weekly", new(2026, 3, 23), true, true, [], topics, [], [], []);

    private static MeetingTopicData Topic(string title, int carried, string state = "OPEN") => new(Guid.NewGuid(), title, "MANUAL", state, null, carried, "Sam");

    [Fact]
    public void A_meeting_is_split_evenly_and_the_spare_is_shown()
    {
        var pack = new MeetingPackData(Guid.NewGuid(), "Weekly", "WEEKLY", new(2026, 3, 23), true,
            [new AgendaItemData(2, "Second", null, null), new AgendaItemData(1, "First", null, null)], []);
        var data = ToolCalculators.AgendaTimer(pack, Meeting(Topic("Lifts", 0), Topic("Closed", 0, "DONE")), new Dictionary<string, decimal> { ["minutes"] = 70m }, NoChoice);
        Assert.Equal(3m, Value(data, "items"));
        Assert.Equal(23m, Value(data, "each"));
        Assert.Equal("0:00 First\n0:23 Second\n0:46 Lifts\n1:09 Spare, 1 minutes", data.Draft);
    }

    [Fact]
    public void Carried_topics_come_most_carried_first()
    {
        var data = ToolCalculators.CarriedTopics(Meeting(Topic("Once", 1), Topic("Twice", 2), Topic("New", 0)), NoChoice);
        Assert.Equal(2m, Value(data, "carried"));
        Assert.StartsWith("Twice: carried 2 times", data.Working[0]);
    }

    [Fact]
    public void Quiet_hours_hold_what_is_sent_as_it_happens()
    {
        var settings = new CommSettingsData([new CommKindData("*", "Everything")], ["EMAIL", "SLACK"], [new CommPreferenceData("*", "EMAIL", "NOW")], 1320, 420, []);
        var data = ToolCalculators.WhenWouldIHear(settings, None);
        Assert.Equal("At 22:00 UTC your quiet hours are on.", data.Summary);
        Assert.Contains("Email, Everything: held until quiet hours end.", data.Working);
    }

    [Fact]
    public void Snapshots_are_compared_row_by_row()
    {
        static SnapshotDetailData Copy(int day, params string[][] rows) =>
            new(new SnapshotSummary(Guid.NewGuid(), "Copy", "finance", new(2026, 3, day), "APPROVED", "Sam", null, false, false), ["Property", "Occupancy"], rows, []);
        var data = ToolCalculators.SnapshotDiff(Copy(20, ["A", "91%"], ["C", "80%"]), Copy(1, ["A", "89%"], ["B", "70%"]), []);
        Assert.Equal(1m, Value(data, "changed"));
        Assert.Equal(1m, Value(data, "added"));
        Assert.Equal(1m, Value(data, "gone"));
        Assert.Contains("A: Occupancy 89% to 91%", data.Working);
    }

    [Fact]
    public void A_ratio_of_sums_is_not_the_average_of_the_ratios()
    {
        var data = ToolCalculators.RatioOfSums(new Dictionary<string, decimal> { ["top1"] = 9m, ["base1"] = 10m, ["top2"] = 10m, ["base2"] = 90m });
        Assert.Equal(19m, Value(data, "sums"));
        Assert.Equal(50.56m, Math.Round(Value(data, "average")!.Value, 2));
        Assert.Null(Value(ToolCalculators.RatioOfSums(None), "sums"));
    }

    [Fact]
    public void The_gap_to_the_best_runs_the_right_way_for_each_measure()
    {
        static ToolTableRowData Row(string key, decimal? a, decimal? b) => new(key, key, "PERCENT", [a, b]);
        var compare = new ToolResultData("compare", false, "USD", [], [], null, new ToolTableData("", ["A", "B"],
        [
            Row("physical-occupancy", 90m, 85m), Row("leased-occupancy", null, 80m), Row("available-beds", 12m, 4m), Row("net-leased", 1m, 1m),
            Row("leasing-pace", 50m, 60m), Row("average-rent", 900m, 950m), Row("concession-rate", 2m, 1m),
        ]), [], "");
        var data = ToolCalculators.GapToBest(compare);
        Assert.Equal(new decimal?[] { 0m, 5m }, data.Table!.Rows[0].Values);
        Assert.Equal(new decimal?[] { null, null }, data.Table.Rows[1].Values);
        Assert.Equal(new decimal?[] { 8m, 0m }, data.Table.Rows[2].Values);
        Assert.DoesNotContain(data.Table.Rows, r => r.Key == "average-rent");
    }

    [Fact]
    public void Reviews_due_are_spread_over_the_weeks()
    {
        var now = new DateTime(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc);
        AccessReviewItem Grant(DateTime? reviewed, bool can = true) => new(Guid.NewGuid(), Guid.NewGuid(), "Sam", "FINANCE", "PROPERTY", Guid.NewGuid(), "A", "ROLE", now, null, "Alex", null, reviewed, null, [], can);
        var data = ToolCalculators.ReviewsPerWeek(new AccessReviewData([Grant(null), Grant(now.AddDays(-100)), Grant(now.AddDays(-10)), Grant(null, false), Grant(null)], 0, 90, 60),
            new Dictionary<string, decimal> { ["weeks"] = 2m }, now);
        Assert.Equal(3m, Value(data, "due"));
        Assert.Equal(2m, Value(data, "weekly"));
    }

    [Fact]
    public void The_dataset_closest_to_its_limit_comes_first()
    {
        static DatasetGovernanceData Set(string code, double age) => new(code, "S", "O", "S", "C", "DAILY", null, new DateTime(2026, 3, 19, 0, 0, 0, DateTimeKind.Utc), "CURRENT", age, 24, "CLASS", age > 24);
        var data = ToolCalculators.FreshnessHeadroom(new DataGovernanceData([Set("FRESH", 2), Set("LATE", 30), Set("NEAR", 20)], [], 1));
        Assert.Equal(1m, Value(data, "near"));
        Assert.Equal("LATE: 6 hours overdue of 24", data.Working[0]);
    }

    [Fact]
    public void A_person_away_leaves_the_duties_without_a_backup()
    {
        var sam = Guid.NewGuid();
        var overview = new ResponsibilityOverview([new DutyInfo("LEASING", "Leasing")], [],
            [new DutyAssignment("LEASING", "PROPERTY", Guid.NewGuid(), sam, "Sam", null, null), new DutyAssignment("LEASING", "PROPERTY", Guid.NewGuid(), sam, "Sam", Guid.NewGuid(), "Alex")], []);
        var data = ToolCalculators.DutyAway(overview, sam, NoChoice);
        Assert.Equal(2m, Value(data, "leads"));
        Assert.Equal(1m, Value(data, "open"));
        Assert.EndsWith("no backup", data.Working[0]);
    }

    [Fact]
    public void A_moved_threshold_drops_only_what_it_passes()
    {
        static MycroftAdminFindingDetail Finding(decimal actual, decimal threshold)
        {
            var when = new DateTime(2026, 3, 20, 0, 0, 0, DateTimeKind.Utc);
            var summary = new MycroftFindingSummary(Guid.NewGuid(), "R1", "Rule", "Title", "Summary", "HIGH", "OPEN", null, null, null, null, null, null, when, when, 1, null);
            var line = new MycroftEvidence(1, null, null, "Figure", actual, threshold, null, null, null, "COUNT", null, when, null, null, null);
            return new MycroftAdminFindingDetail(summary, [line], [], [], []);
        }
        IReadOnlyList<MycroftAdminFindingDetail> found = [Finding(105, 100), Finding(130, 100), Finding(70, 80), Finding(40, 80)];
        ToolResultData At(decimal percent) => ToolCalculators.ThresholdWhatIf(found, new Dictionary<string, decimal> { ["percent"] = percent }, NoChoice);
        Assert.Equal(0m, Value(At(-10m), "dropped"));
        Assert.Equal(3m, Value(At(20m), "kept"));
        Assert.Equal(1m, Value(At(-50m), "dropped"));
    }

    [Fact]
    public void Kinds_dismissed_more_than_confirmed_are_listed_once_there_are_enough()
    {
        var briefing = new WinstonBriefingAdmin(30,
        [
            new("A", "Raise an action", "CONFIRMED", 2), new("A", "Raise an action", "DISMISSED", 6),
            new("B", "Add a note", "DISMISSED", 2), new("C", "Ask", "CONFIRMED", 9),
        ], []);
        Assert.Equal(1m, Value(ToolCalculators.WinstonLow(briefing), "low"));
        Assert.Equal(1.8m, Value(ToolCalculators.WinstonTime(briefing, new Dictionary<string, decimal> { ["minutes"] = 10m }), "hours"));
    }

    [Fact]
    public void A_decision_with_no_action_or_a_late_one_is_listed()
    {
        static DecisionData Decision(string title, Guid? action) => new("MEETING", title, null, null, "Sam", new(2026, 3, 1), "APPROVED", action);
        var late = new ActionItem(Guid.NewGuid(), "ACT", null, null, null, null, null, Guid.Empty, "Fix it", null, "MEDIUM", "OPEN", new(2026, 3, 10), new(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), null, false);
        var data = ToolCalculators.DecisionFollow([new(Decision("Bare", null), null), new(Decision("Slow", late.ActionId), late)], false, new(2026, 3, 20));
        Assert.Equal(1m, Value(data, "none"));
        Assert.Equal(1m, Value(data, "late"));
        Assert.StartsWith("Late: Slow", data.Working[0]);
    }
}
