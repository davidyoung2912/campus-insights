using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Campus intelligence (E32): hand-calculated values (docs/kpi-fixtures.md section 114).</summary>
public class CampusSignalReviewTests
{
    [Fact]
    public void Large_events_and_deposit_change()
    {
        Assert.True(CampusSignalReviews.Large(new CampusEventRow { ExpectedCrowd = 15000 }));
        Assert.False(CampusSignalReviews.Large(new CampusEventRow { ExpectedCrowd = 14999 }));
        AdmissionSignalRow[] signals = [new() { CampusName = "A", FallYear = 2026, AsOfDate = new DateOnly(2025, 11, 1), Admitted = 1000, Deposited = 360 },
            new() { CampusName = "A", FallYear = 2027, AsOfDate = new DateOnly(2026, 11, 1), Admitted = 1000, Deposited = 270 }];
        Assert.Equal(-0.09m, CampusSignalReviews.DepositChange(signals, "A"));
        Assert.Null(CampusSignalReviews.DepositChange(signals, "B"));
    }
}
