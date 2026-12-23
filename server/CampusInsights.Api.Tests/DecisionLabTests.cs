using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class DecisionLabTests
{
    [Fact]
    public void Calibration_is_the_median_difference_by_kind_and_waits_for_enough_figures()
    {
        var lines = DecisionLab.Calibrate(
        [
            new("RENT", 100, 80), new("RENT", 200, 210), new("RENT", 50, 50),
            new("VENDOR", 10, 12), new("VENDOR", 0, 5),
        ]);
        Assert.Equal(new CalibrationLine("RENT", 3, 0, 2), lines[0]);
        // One of the vendor figures projected nothing, so it has no percentage.
        Assert.Equal(new CalibrationLine("VENDOR", 1, null, 0), lines[1]);
    }

    [Fact]
    public void Figures_need_a_kind_a_basis_and_an_option_that_exists()
    {
        var good = new FigureDraft(1, "Leases", "NUMBER", 10, "Last year");
        Assert.Null(DecisionLab.Problem("RENT", [good], 2));
        Assert.NotNull(DecisionLab.Problem(null, [good], 2));
        Assert.NotNull(DecisionLab.Problem("RENT", [good with { Option = 3 }], 2));
        Assert.NotNull(DecisionLab.Problem("RENT", [good with { Basis = " " }], 2));
        Assert.NotNull(DecisionLab.Problem("RENT", Enumerable.Repeat(good, 5).ToList(), 2));
    }
}
