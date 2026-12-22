using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Property tax (E9): hand-calculated values (docs/kpi-fixtures.md section 92).</summary>
public class TaxReviewTests
{
    [Fact]
    public void Bill_and_appeal_value()
    {
        Assert.Equal(130_000m, TaxReviews.Bill(new TaxRow { AssessedValue = 10_000_000m, TaxRate = 0.013m }));
        Assert.Equal(19_500m, TaxReviews.AppealValue(130_000m, TaxReviews.ReductionBase, TaxReviews.FeeBase, TaxReviews.YearsBase));
        Assert.Equal(53_040m, TaxReviews.AppealValue(130_000m, TaxReviews.ReductionHigh, TaxReviews.FeeHigh, TaxReviews.YearsHigh));
    }
}
