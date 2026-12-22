using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Furniture, pests and water (E16): hand-calculated values (docs/kpi-fixtures.md section 99).</summary>
public class ConditionReviewTests
{
    [Fact]
    public void Days_open_late_and_due_year()
    {
        var asOf = new DateOnly(2026, 12, 1);
        var open = new UnitIssueRow { ReportedDate = new DateOnly(2026, 11, 11) };
        Assert.Equal(20, ConditionReviews.DaysOpen(open, asOf));
        Assert.True(ConditionReviews.Late(open, asOf));
        open.ClearedDate = new DateOnly(2026, 11, 15);
        Assert.Equal(4, ConditionReviews.DaysOpen(open, asOf));
        Assert.False(ConditionReviews.Late(open, asOf));
        Assert.Equal(2030, ConditionReviews.DueYear(new DateOnly(2023, 8, 1), asOf));
        Assert.Equal(2026, ConditionReviews.DueYear(new DateOnly(2016, 8, 1), asOf));
    }
}
