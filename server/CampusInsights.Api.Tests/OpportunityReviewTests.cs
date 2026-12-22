using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The opportunity board (V5a): hand-calculated values (docs/kpi-fixtures.md section 116).</summary>
public class OpportunityReviewTests
{
    private static readonly DateOnly AsOf = new(2026, 11, 10);

    [Fact]
    public void Each_finding_keeps_its_own_kind_and_group()
    {
        var facts = new OpportunityFacts(
            Assurance: new AssuranceFacts([new LeaseCheckRow { LeaseCode = "L1", PropertyCode = "P1", NotBilled = 300, BilledShort = 50, BilledConcession = 120, ContractedConcession = 100 }], []),
            Payments: new PaymentFacts([], [], [], [new UnpaidRentRow { LeaseCode = "L2", PropertyCode = "P1", Amount = 500 }, new UnpaidRentRow { LeaseCode = "L2", PropertyCode = "P1", Amount = 500 }], []),
            Beds: [new UnfilledBedsRow { PropertyCode = "P1", TargetBeds = 100, NetLeasedBeds = 90, MonthlyRentPerBed = 800 }],
            Deposits: new DepositFacts(
                [new DepositReviewRow { LeaseCode = "L3", PropertyCode = "P1", HeldAmount = 400, DeadlineDate = new DateOnly(2026, 11, 24) },
                 new DepositReviewRow { LeaseCode = "L4", PropertyCode = "P1", HeldAmount = 400, DeadlineDate = new DateOnly(2026, 11, 25) }], [], []));

        var found = OpportunityReviews.Find(facts, AsOf, code => code);

        Assert.Equal([8000m, 1000m, 400m, 350m, 20m], found.Select(o => o.Amount));
        Assert.Equal(OpportunityGroup.Monthly, found[0].Group);
        Assert.Equal("L3", found.Single(o => o.Group == OpportunityGroup.AtRisk).Subject);
        Assert.All(found, o => Assert.False(o.Raised));
    }

    [Fact]
    public void A_source_that_may_not_be_read_adds_nothing() => Assert.Empty(OpportunityReviews.Find(new OpportunityFacts(), AsOf, code => code));
}
