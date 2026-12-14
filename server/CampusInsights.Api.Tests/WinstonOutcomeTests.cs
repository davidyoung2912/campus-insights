using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Outcomes read back into the briefing (W5): pure rules.</summary>
public class WinstonOutcomeTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);
    private static BriefingItem Item(string code, string? proposal) => new(code, "HIGH", "x", "A rule.", null, proposal);
    private static WinstonOutcome O(string kind, string outcome, int daysAgo = 0) => new(kind, outcome, Today.AddDays(-daysAgo));

    [Fact]
    public void No_history_changes_nothing()
    {
        var items = new[] { Item("A", "CREATE_ACTION"), Item("B", null) };
        Assert.Equal(items, WinstonOutcomeRules.Apply(items, [], Today));
    }

    [Fact]
    public void Three_dismissals_in_a_row_move_the_kind_after_the_others_and_keep_the_order_otherwise()
    {
        var items = new[] { Item("A", "CREATE_ACTION"), Item("B", null), Item("C", "OPEN_VIEW"), Item("D", "CREATE_ACTION") };
        var history = new[] { O("CREATE_ACTION", "DISMISSED"), O("CREATE_ACTION", "DISMISSED", 1), O("CREATE_ACTION", "DISMISSED", 2) };
        Assert.Equal(["B", "C", "A", "D"], WinstonOutcomeRules.Apply(items, history, Today).Select(i => i.Code));
    }

    [Fact]
    public void A_confirmation_among_the_latest_three_breaks_the_run()
    {
        var items = new[] { Item("A", "CREATE_ACTION"), Item("B", null) };
        var history = new[] { O("CREATE_ACTION", "DISMISSED"), O("CREATE_ACTION", "CONFIRMED", 1), O("CREATE_ACTION", "DISMISSED", 2) };
        Assert.Equal(["A", "B"], WinstonOutcomeRules.Apply(items, history, Today).Select(i => i.Code));
    }

    [Fact]
    public void Two_dismissals_are_not_enough()
    {
        var items = new[] { Item("A", "CREATE_ACTION"), Item("B", null) };
        Assert.Equal(["A", "B"], WinstonOutcomeRules.Apply(items, [O("CREATE_ACTION", "DISMISSED"), O("CREATE_ACTION", "DISMISSED", 1)], Today).Select(i => i.Code));
    }

    [Fact]
    public void A_kind_confirmed_today_loses_its_step_but_the_item_stays()
    {
        var items = new[] { Item("A", "CREATE_ACTION"), Item("B", "OPEN_VIEW") };
        var result = WinstonOutcomeRules.Apply(items, [O("CREATE_ACTION", "CONFIRMED")], Today);
        Assert.Equal(["A", "B"], result.Select(i => i.Code));
        Assert.Null(result[0].Proposal);
        Assert.Equal("OPEN_VIEW", result[1].Proposal);
    }

    [Fact]
    public void A_confirmation_from_an_earlier_day_does_not_remove_the_step()
    {
        var result = WinstonOutcomeRules.Apply([Item("A", "CREATE_ACTION")], [O("CREATE_ACTION", "CONFIRMED", 1)], Today);
        Assert.Equal("CREATE_ACTION", result[0].Proposal);
    }

    [Fact]
    public void Outcomes_older_than_the_window_are_ignored()
    {
        var old = WinstonOutcomeParameters.WindowDays + 1;
        var history = new[] { O("CREATE_ACTION", "DISMISSED", old), O("CREATE_ACTION", "DISMISSED", old + 1), O("CREATE_ACTION", "DISMISSED", old + 2) };
        Assert.Equal(["A", "B"], WinstonOutcomeRules.Apply([Item("A", "CREATE_ACTION"), Item("B", null)], history, Today).Select(i => i.Code));
    }
}
