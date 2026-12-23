using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The Work tools' fixtures (docs/tool-fixtures.md).</summary>
public class WorkToolTests
{
    private static readonly DateOnly Today = new(2026, 3, 20);
    private static readonly DateTime Now = new(2026, 3, 20, 12, 0, 0, DateTimeKind.Utc);
    private static readonly ToolChooserData NoChoice = new("x", "X", null, []);

    private static decimal? Value(ToolResultData data, string key) => data.Facts.Single(f => f.Key == key).Value;

    private static DateTime At(int day) => new(2026, 3, day, 9, 0, 0, DateTimeKind.Utc);

    private static ActionItem Action(string title, string status, DateOnly? due = null, DateTime? completed = null) =>
        new(Guid.NewGuid(), "ACT", null, null, null, null, null, Guid.Empty, title, null, "MEDIUM", status, due, At(1), completed, false);

    private static InboxRow Row(string title, DateOnly? due, int since) =>
        new("NEEDS_ME", "ACTION", "ACTION", Guid.NewGuid(), null, title, null, null, due, null, At(since), 1, null, "Yours", "/work", [], [], null);

    [Fact]
    public void The_queue_starts_with_what_is_late()
    {
        var data = ToolCalculators.ClearQueue([Row("Later", new(2026, 3, 25), 1), Row("Late", new(2026, 3, 19), 10), Row("Undated", null, 5)], Today, Now);
        Assert.Equal(1m, Value(data, "late"));
        Assert.Equal(1m, Value(data, "soon"));
        Assert.Equal(19m, Value(data, "oldest"));
        Assert.Equal("Start with Late.", data.Summary);
    }

    [Fact]
    public void Days_away_without_cover_are_counted()
    {
        var cover = new AbsenceData(Guid.NewGuid(), "Sam", new(2026, 3, 23), new(2026, 3, 24), false);
        var data = ToolCalculators.AbsenceGap([Row("In", new(2026, 3, 24), 1), Row("After", new(2026, 4, 2), 1)], [], [cover], Today, Now, new(2026, 3, 23), new(2026, 3, 27));
        Assert.Equal(1m, Value(data, "due"));
        Assert.Equal(3m, Value(data, "uncovered"));
    }

    [Fact]
    public void Weeks_to_clear_follow_the_last_four_weeks()
    {
        List<ActionItem> actions = [.. Enumerable.Range(1, 6).Select(i => Action($"o{i}", "OPEN")), Action("a", "COMPLETED", completed: At(5)), Action("b", "COMPLETED", completed: At(12))];
        var data = ToolCalculators.WillFinish(actions, Today, false);
        Assert.Equal(0.5m, Value(data, "rate"));
        Assert.Equal(12m, Value(data, "weeks"));
        Assert.Null(Value(ToolCalculators.WillFinish([Action("o", "OPEN")], Today, false), "weeks"));
    }

    [Fact]
    public void Days_at_each_stage_come_from_the_timeline()
    {
        var c = new CaseDetail(Guid.NewGuid(), "Leak", Guid.NewGuid(), "Alder", CaseRules.Deciding, Guid.NewGuid(), "Sam", true, null, false, null, null, null, null, null, false, null, null,
            null, null, "USD", At(1), null, true, [], 0, [], [new("STAGE", "Moved to diagnosing", "Sam", At(4)), new("STAGE", "Moved to deciding", "Sam", At(10))], []);
        var days = ToolCalculators.StageDays(c, Today);
        Assert.Equal([(CaseRules.Spotted, 3), (CaseRules.Diagnosing, 6), (CaseRules.Deciding, 10)], days);
    }

    [Fact]
    public void A_back_plan_applies_the_offsets_to_the_start()
    {
        var template = new CycleTemplateData("T", "Close", CycleRules.Monthly, true,
            [new("B", "Second", null, "Finance", 5, false, false, false, []), new("A", "First", null, "Finance", 1, false, false, false, [])]);
        var data = ToolCalculators.BackPlan(template, new(2026, 4, 1), NoChoice);
        Assert.Equal(5m, Value(data, "length"));
        Assert.Contains("- 2 Apr 2026: First (Finance)\n- 6 Apr 2026: Second (Finance)", data.Draft);
    }

    private static CommentaryBoard Board(int month, decimal actual, string? status, string? doing)
    {
        var slot = new CommentarySlot(null, "UTILITIES", "Utilities", true, status, status is null ? null : "What happened", null, doing, null, null, null, null,
            actual, 100m, null, null, false, null, null, false, false, false);
        return new(new(2026, month, 1), [], [new(CommentaryRules.PropertyLevel, Guid.Empty, "Alder", null, [], [slot])]);
    }

    [Fact]
    public void Last_months_plan_is_set_beside_this_months_gap()
    {
        var data = ToolCalculators.CommentaryFollowed(Board(1, 130m, CommentaryRules.Reviewed, "Fix the meters"), Board(2, 110m, null, null), NoChoice);
        Assert.Equal(1m, Value(data, "plans"));
        Assert.Equal(1m, Value(data, "narrowed"));
        Assert.Equal(1m, Value(ToolCalculators.CommentaryMissing(Board(2, 110m, null, null), NoChoice), "unwritten"));
    }

    private static DecisionAskDetail Decision(IReadOnlyList<DecisionFigureData> figures, IReadOnlyList<DecisionViewData> views) =>
        new(new(Guid.NewGuid(), "Locks", DecisionAskRules.Open, new(2026, 3, 27), false, true, null, "Sam", "Kim", "REQUESTER", false), "Which?", ["First", "Second"], 1, null,
            views, [], null, null, null, null, null, null, null, 2, 1, null, false, false, false, false, false, false, null, "VENDOR", figures);

    [Fact]
    public void Options_are_scored_on_the_typed_weights()
    {
        List<DecisionFigureData> figures =
        [
            new(1, 1, "Saving", "CURRENCY", 100m, "Quote", null), new(1, 2, "Days", "DAYS", 10m, "Quote", null),
            new(2, 1, "Saving", "CURRENCY", 50m, "Quote", null), new(2, 2, "Days", "DAYS", 5m, "Quote", null),
        ];
        var data = ToolCalculators.WeighOptions(Decision(figures, []), new Dictionary<string, decimal> { ["weight1"] = 3m, ["weight2"] = -1m }, NoChoice);
        Assert.Equal([50m, 25m], data.Table!.Rows[^1].Values.Select(v => v!.Value));
        Assert.Equal("Option 1 scores highest on these weights.", data.Summary);
    }

    [Fact]
    public void Votes_still_to_come_are_named_with_the_days_left()
    {
        DecisionViewData Voter(string name, string? response) => new(name, DecisionAskRules.Voter, response, null, null, new(2026, 3, 25), null);
        var data = ToolCalculators.VotesLeft(Decision([], [Voter("Ana", DecisionAskRules.Abstain), Voter("Ben", null), Voter("Cy", null)]), Today, NoChoice);
        Assert.Equal(1m, Value(data, "in"));
        Assert.Equal(2m, Value(data, "waiting"));
        Assert.Equal(7m, Value(data, "days"));
        Assert.Contains("- Ben, by 25 Mar 2026", data.Draft);
    }

    [Fact]
    public void Working_days_leave_out_the_weekend()
    {
        // Friday 20 Mar to Tuesday 24 Mar: Monday and Tuesday.
        HorizonItem item = new("TURN", "Turns to finish", null, new(2026, 3, 24), 1, null, null, "TURNS", "Turns", "READY", "", "/turns", false, null, null);
        var data = ToolCalculators.WorkingDaysTo(new Horizon(Today, 90, [item], []));
        Assert.Equal(2m, Value(data, "next"));
    }

    [Fact]
    public void A_long_sentence_is_counted()
    {
        var longOne = string.Join(' ', Enumerable.Repeat("word", 21));
        var notice = new ResidentNoticeData(Guid.NewGuid(), Guid.NewGuid(), "Alder", "T", "PROPERTY", null, "Water", $"Water is off. {longOne}.", false, ResidentNoticeRules.Published, "Sam", Now, 1, null, false, false);
        var data = ToolCalculators.PlainReading(notice, NoChoice);
        Assert.Equal(24m, Value(data, "words"));
        Assert.Equal(12m, Value(data, "average"));
        Assert.Equal(1m, Value(data, "long"));
    }

    [Fact]
    public void Units_without_a_recent_check_are_listed()
    {
        FieldCheckData Check(string unit, int day) => new(Guid.NewGuid(), "Alder", unit, "K", "Kind", new(2026, 3, day), "Sam", []);
        var data = ToolCalculators.StaleUnits(new FieldChecksData([], ["101", "102", "103"], [Check("101", 18), Check("102", 1)], false), "Alder", Today,
            new Dictionary<string, decimal> { ["days"] = 7m }, 40, NoChoice);
        Assert.Equal(2m, Value(data, "stale"));
        Assert.Equal(["102", "103"], data.Working);
    }

    [Fact]
    public void A_roll_out_with_no_completions_has_no_forecast()
    {
        var summary = new RollOutSummary(Guid.NewGuid(), "Locks", "RO", "HIGH", new(2026, 3, 27), "Sam", true, 4, 2, 0, 0, 2, 0);
        RollOutRow Row(string status, DateTime? done) => new(Guid.NewGuid(), "P", Guid.NewGuid(), status, null, new(2026, 3, 27), false, done);
        var data = ToolCalculators.RollOutForecast(new(summary, null, [Row("COMPLETED", At(5)), Row("COMPLETED", At(12)), Row("OPEN", null), Row("OPEN", null)]), Today, NoChoice);
        Assert.Equal(4m, Value(data, "weeks"));
        Assert.Equal(21m, Value(data, "past"));
        Assert.Null(Value(ToolCalculators.RollOutForecast(new(summary, null, [Row("OPEN", null)]), Today, NoChoice), "weeks"));
    }
}
