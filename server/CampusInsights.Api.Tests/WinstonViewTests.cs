using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Winston context, W1: the view context is checked against fixed lists and worded from them (docs/winston-context-plan.md).</summary>
public class WinstonViewTests
{
    [Fact]
    public void Nothing_sent_is_no_view()
    {
        Assert.Equal((null, null), WinstonViewRules.Check(null, null, null));
        Assert.Equal((null, null), WinstonViewRules.Check("  ", "", null));
    }

    [Fact]
    public void A_known_view_is_accepted_and_worded_from_its_codes()
    {
        var (view, problem) = WinstonViewRules.Check("fall", "prior_year", 24);
        Assert.Null(problem);
        Assert.Equal(new WinstonView("FALL", "PRIOR_YEAR", 24), view);
        Assert.Equal("Fall term, compared with the same point last year, trend charts show 24 months", WinstonViewRules.Describe(view));
        Assert.Equal("no comparison", WinstonViewRules.Describe(new WinstonView(null, "NONE", null)));
    }

    [Theory]
    [InlineData("AUTUMN", null, null)]
    [InlineData(null, "LAST_MONTH", null)]
    [InlineData(null, null, 6)]
    [InlineData("FALL'; DROP TABLE", null, null)]
    public void An_unknown_value_is_refused(string? term, string? comparison, int? months)
    {
        var (view, problem) = WinstonViewRules.Check(term, comparison, months);
        Assert.Null(view);
        Assert.NotNull(problem);
    }

    [Fact]
    public void No_view_has_no_sentence() => Assert.Null(WinstonViewRules.Describe(null));
}
