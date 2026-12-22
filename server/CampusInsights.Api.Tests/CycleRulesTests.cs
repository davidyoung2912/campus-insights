using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class CycleRulesTests
{
    private static CycleStepState Step(long key, string code, long? property, int due, string state, params string[] after) =>
        new(key, code, property, new DateOnly(2026, 12, due), state, after);

    [Fact]
    public void Templates_are_consistent()
    {
        foreach (var t in CycleRules.Templates)
        {
            var codes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var s in t.Steps)
            {
                Assert.True(s.After.All(codes.Contains), $"{t.Code} {s.Code} waits for a step that is not before it");
                Assert.True(codes.Add(s.Code));
                Assert.True((s.DutyCode is null) != (s.RoleCode is null));
                if (s.DutyCode is not null) Assert.True(ResponsibilityRules.IsDuty(s.DutyCode));
                if (s.Evidence is not null) Assert.Contains(s.Evidence, CycleRules.Evidence.All);
            }
        }
    }

    [Fact]
    public void Periods_and_due_dates()
    {
        Assert.Null(CycleRules.PeriodProblem(CycleRules.Quarterly, new DateOnly(2026, 10, 1)));
        Assert.NotNull(CycleRules.PeriodProblem(CycleRules.Quarterly, new DateOnly(2026, 11, 1)));
        Assert.NotNull(CycleRules.PeriodProblem(CycleRules.Monthly, new DateOnly(2026, 11, 2)));
        var close = CycleRules.Find("MONTH_CLOSE")!;
        Assert.Equal(new DateOnly(2026, 12, 9), CycleRules.Due(close, new DateOnly(2026, 11, 1), 9));
        Assert.Equal("Quarter 4 2026", CycleRules.PeriodLabel(CycleRules.Quarterly, new DateOnly(2026, 10, 1)));
    }

    [Fact]
    public void A_step_opens_when_what_is_before_it_is_done_and_evidence_completes_it()
    {
        CycleStepState[] steps =
        [
            Step(1, "DATA", null, 2, CycleRules.Waiting),
            Step(2, "TASKS", 10, 9, CycleRules.Waiting, "DATA"),
            Step(3, "TASKS", 11, 9, CycleRules.Waiting, "DATA"),
            Step(4, "LOCK", null, 17, CycleRules.Waiting, "TASKS"),
        ];
        var (opened, completed) = CycleRules.Advance(steps, new HashSet<long> { 1, 2, 4 });
        Assert.Equal(new long[] { 1, 2, 3 }, opened.Order());
        Assert.Equal(new long[] { 1, 2 }, completed.Order());
    }

    [Fact]
    public void A_late_step_moves_the_end_by_the_same_days()
    {
        CycleStepState[] steps =
        [
            Step(1, "TASKS", 10, 9, CycleRules.Open),
            Step(2, "LOCK", null, 17, CycleRules.Waiting, "TASKS"),
        ];
        var expected = CycleRules.Expected(steps, new DateOnly(2026, 12, 22));
        Assert.Equal(new DateOnly(2026, 12, 22), expected[1]);
        Assert.Equal(new DateOnly(2026, 12, 30), expected[2]);
    }

    [Fact]
    public void Money_needs_finance_access_and_nobody_reviews_their_own()
    {
        Assert.True(CommentaryRules.MayRead(CommentaryRules.PropertyLevel, CommentaryRules.Overall, finance: false));
        Assert.False(CommentaryRules.MayRead(CommentaryRules.PropertyLevel, "UTILITIES", finance: false));
        Assert.False(CommentaryRules.MayRead(CommentaryRules.RegionLevel, CommentaryRules.Overall, finance: false));
        Assert.False(CommentaryRules.MayReview(CommentaryRules.PropertyLevel, CommentaryRules.Overall, true, true, userKey: 1, authorKey: 1));
        Assert.True(CommentaryRules.MayReview(CommentaryRules.PropertyLevel, CommentaryRules.Overall, true, true, userKey: 1, authorKey: 2));
    }

    [Fact]
    public void A_figure_is_flagged_only_after_it_moves()
    {
        Assert.False(CommentaryRules.Changed(100, 90, 100.5m, 90));
        Assert.True(CommentaryRules.Changed(100, 90, 120, 90));
        Assert.False(CommentaryRules.Changed(null, null, 120, 90));
        Assert.Equal("Utilities was 110 against a budget of 100: 10 (10.0%) above budget. 1 action is open at this property.",
            CommentaryRules.DraftFromFigures("UTILITIES", 110, 100, 1));
    }
}
