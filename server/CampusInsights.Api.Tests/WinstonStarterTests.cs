using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Concrete Winston starters (W4): pure rules over briefing items.</summary>
public class WinstonStarterTests
{
    private static BriefingItem Exc(string subject, Guid? property = null, string severity = "CRITICAL") =>
        new($"EXCEPTION:{Guid.NewGuid()}", severity, "x", "An open exception.", "/work", null, Guid.NewGuid(), property ?? Guid.NewGuid(), subject);
    private static BriefingItem Sig(string code, string? subject = null) => new(code, "MEDIUM", "x", "A rule.", null, Subject: subject);

    [Fact]
    public void No_item_means_no_starter()
    {
        Assert.Empty(WinstonStarterRules.Build("home", []));
        Assert.Empty(WinstonStarterRules.Build("home", [Sig("ACTIONS_OVERDUE:2")]));
    }

    [Fact]
    public void An_exception_becomes_a_question_carrying_its_property_and_rule()
    {
        var e = Exc("Leasing pace behind");
        var s = Assert.Single(WinstonStarterRules.Build("home", [e]));
        Assert.Equal("What is behind the exception \"Leasing pace behind\"?", s.Text);
        Assert.Equal(e.PropertyId, s.PropertyId);
        Assert.Equal(e.Rule, s.Rule);
    }

    [Fact]
    public void A_title_cannot_break_out_of_the_quotes_or_carry_control_characters()
    {
        var s = Assert.Single(WinstonStarterRules.Build("home", [Exc("Bad \"quote\"\n title")]));
        Assert.Equal("What is behind the exception \"Bad 'quote' title\"?", s.Text);
    }

    [Fact]
    public void A_one_property_page_shows_only_that_propertys_exceptions()
    {
        var mine = Guid.NewGuid();
        var items = new[] { Exc("Elsewhere"), Exc("Here", mine) };
        Assert.Equal("What is behind the exception \"Here\"?", Assert.Single(WinstonStarterRules.Build("property", items, mine)).Text);
        Assert.Empty(WinstonStarterRules.Build("property", items));
    }

    [Fact]
    public void Exceptions_leave_room_for_other_signals_and_the_total_is_capped()
    {
        var items = new[] { Exc("A"), Exc("B"), Exc("C"), Sig("PACE_BEHIND:2.0"), Sig("DATA_ATTENTION:1:STALE") };
        var built = WinstonStarterRules.Build("home", items);
        Assert.Equal(WinstonStarterParameters.Max, built.Count);
        Assert.Equal(WinstonStarterParameters.MaxExceptions, built.Count(s => s.Text.StartsWith("What is behind", StringComparison.Ordinal)));
        Assert.Contains(built, s => s.Text.Contains("leasing pace", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_signal_is_offered_only_on_the_pages_that_show_it()
    {
        Assert.Single(WinstonStarterRules.Build("finance", [Sig("NOI_UNDER_BUDGET:2026-11")]));
        Assert.Empty(WinstonStarterRules.Build("legal", [Sig("NOI_UNDER_BUDGET:2026-11")]));
        Assert.Single(WinstonStarterRules.Build("data-health", [Sig("DATA_ATTENTION:1:STALE")]));
        Assert.Empty(WinstonStarterRules.Build("finance", [Sig("PACE_BEHIND:2.0")]));
        Assert.Equal("Why is Leased occupancy behind its yardstick?", Assert.Single(WinstonStarterRules.Build("performance", [Sig("MEASURES_BEHIND:1:OCC-001", "Leased occupancy")])).Text);
    }

    [Fact]
    public void Starters_carry_no_figures_from_the_item_text()
    {
        var item = new BriefingItem("PACE_BEHIND:6.5", "HIGH", "Leasing pace is 6.5 points behind", "A rule.", null);
        Assert.DoesNotContain("6.5", Assert.Single(WinstonStarterRules.Build("home", [item])).Text);
    }
}
