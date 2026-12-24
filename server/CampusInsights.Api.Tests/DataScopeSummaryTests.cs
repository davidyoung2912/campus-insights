using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Tests;

/// <summary>Wording of a result is shown only where it rests on the result's own lines (P5).</summary>
public class DataScopeSummaryTests
{
    private static readonly string[] Facts = ["Period: 1 January 2026 to 23 December 2026.", "Total Work orders: 1,240.", "Vendor Alder: Work orders 310."];

    [Theory]
    [InlineData("There were 1,240 work orders.\nAlder had 310 of them.")]
    [InlineData("Alder had 310 work orders between 1 January 2026 and 23 December 2026.")]
    public void Wording_that_copies_the_figures_is_shown(string said) => Assert.NotNull(ResultSummary.Accepts(said, Facts));

    [Theory]
    [InlineData("There were 1,300 work orders.")]
    [InlineData("Alder had 25% of the work orders.")]
    [InlineData("Alder had 310 work orders because of the weather.")]
    [InlineData("Work orders will fall from 1,240.")]
    [InlineData("")]
    public void Wording_with_a_new_number_or_a_claim_is_refused(string said) => Assert.Null(ResultSummary.Accepts(said, Facts));

    [Fact]
    public void A_value_is_written_with_its_unit_and_nothing_is_not_zero()
    {
        Assert.Equal("92.5%", ResultSummary.Value(0.925m, DataScopeRegistry.Percent, null));
        Assert.Equal("-$1,235", ResultSummary.Value(-1234.6m, DataScopeRegistry.Currency, "USD"));
        Assert.Equal("not available", ResultSummary.Value(null, DataScopeRegistry.Count, null));
    }
}
