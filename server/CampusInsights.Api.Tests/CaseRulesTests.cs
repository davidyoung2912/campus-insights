using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class CaseRulesTests
{
    [Theory]
    [InlineData("SPOTTED", "DIAGNOSING", false, false, null, true)]
    [InlineData("DIAGNOSING", "DECIDING", false, false, null, false)]
    [InlineData("DIAGNOSING", "DECIDING", false, true, null, true)]
    [InlineData("DOING", "CLOSED", true, false, null, false)]
    [InlineData("DOING", "CLOSED", true, false, "FIXED", true)]
    [InlineData("CLOSED", "CHECKING", true, false, null, true)]
    [InlineData("DOING", "DOING", true, false, null, false)]
    public void A_stage_move_needs_its_facts(string from, string to, bool cause, bool unknown, string? outcome, bool allowed) =>
        Assert.Equal(allowed, CaseRules.StageProblem(from, to, cause, unknown, outcome) is null);

    [Fact]
    public void Money_needs_its_basis()
    {
        Assert.Null(CaseRules.StakeProblem(null, null));
        Assert.Null(CaseRules.StakeProblem(1200m, "Twelve beds for one month"));
        Assert.NotNull(CaseRules.StakeProblem(1200m, " "));
        Assert.NotNull(CaseRules.StakeProblem(null, "Twelve beds"));
        Assert.NotNull(CaseRules.StakeProblem(-1m, "Twelve beds"));
    }

    [Fact]
    public void Every_template_names_known_duties() =>
        Assert.All(CaseRules.Templates, t => Assert.All(t.Duties, d => Assert.True(ResponsibilityRules.IsDuty(d))));

    [Theory]
    [InlineData("ACTION", "ACTION", "ACTION", true, false, null, true)]
    [InlineData("ACTION", "ACTION", null, false, false, null, false)]
    [InlineData("CASE", "APPROVAL", null, false, false, null, false)]
    [InlineData("CASE", "APPROVAL", null, false, true, null, true)]
    [InlineData("ACTION", "OTHER", null, false, false, null, false)]
    [InlineData("ACTION", "OTHER", null, false, false, "A part on order", true)]
    [InlineData("EXCEPTION", "OTHER", null, false, false, "A part", false)]
    public void A_blocker_says_what_it_waits_on(string item, string kind, string? onType, bool hasOn, bool hasUser, string? note, bool allowed) =>
        Assert.Equal(allowed, BlockerRules.Problem(item, kind, onType, hasOn, hasUser, note) is null);

    [Fact]
    public void The_deepest_blocker_is_the_first_to_unstick_and_a_loop_stops()
    {
        Guid a = Guid.NewGuid(), b = Guid.NewGuid(), c = Guid.NewGuid();
        var open = new Dictionary<Guid, (string Name, Guid? On)[]> { [a] = [("a waits b", b)], [b] = [("b waits c", c)], [c] = [("c waits a", a)] };

        var chain = BlockerRules.Chain(a, id => open[id], x => x.On);

        Assert.Equal(["a waits b", "b waits c", "c waits a"], chain.Select(x => x.Blocker.Name));
        Assert.Equal("c waits a", chain.Single(x => x.First).Blocker.Name);
    }

    [Fact]
    public void A_question_needs_words_a_person_and_a_date()
    {
        var today = new DateOnly(2026, 12, 22);
        Assert.Null(FigureQuestionRules.Problem("Why is this down?", 1, today, today));
        Assert.NotNull(FigureQuestionRules.Problem("", 1, today, today));
        Assert.NotNull(FigureQuestionRules.Problem("Why?", 0, today, today));
        Assert.NotNull(FigureQuestionRules.Problem("Why?", 1, today.AddDays(-1), today));
    }
}
