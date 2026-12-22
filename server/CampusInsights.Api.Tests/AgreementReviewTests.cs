using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Management agreements (E12): hand-calculated values (docs/kpi-fixtures.md section 95).</summary>
public class AgreementReviewTests
{
    [Fact]
    public void State_and_score_follow_the_direction_of_the_measure()
    {
        var met = new ServiceResultRow { Actual = 0.97m, Threshold = 0.90m, HigherIsBetter = true };
        var close = new ServiceResultRow { Actual = 0.91m, Threshold = 0.90m, HigherIsBetter = true };
        var missed = new ServiceResultRow { Actual = 0.12m, Threshold = 0.10m, HigherIsBetter = false };
        Assert.Equal([2, 1, 0], [AgreementReviews.State(met), AgreementReviews.State(close), AgreementReviews.State(missed)]);
        Assert.Equal(0.6667m, AgreementReviews.Score([met, close, missed]));
        Assert.Null(AgreementReviews.Score([]));
        Assert.Equal(new DateOnly(2027, 4, 1), AgreementReviews.NoticeBy(new AgreementRow { EndDate = new DateOnly(2027, 6, 30), NoticeDays = 90 }));
    }
}
