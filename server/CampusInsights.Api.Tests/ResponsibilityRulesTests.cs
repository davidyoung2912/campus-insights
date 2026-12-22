using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class ResponsibilityRulesTests
{
    [Theory]
    [InlineData("LEASING_PACE", null, "LEASING")]
    [InlineData("FINANCIAL_VARIANCE", null, "CLOSE")]
    [InlineData("FINANCIAL_VARIANCE", "PAST_DUE_ABOVE", "COLLECTIONS")]
    [InlineData("FINANCIAL_VARIANCE", "VENDOR_UNINSURED_ABOVE", "VENDOR")]
    [InlineData("UNIT_TURN", "TURNS_STUCK_ABOVE", "TURNS")]
    [InlineData("UNIT_TURN", "URGENT_ELECTRICAL_ABOVE", "SAFETY")]
    [InlineData("OTHER", "RESIDENT_REQUESTS_OVERDUE_ABOVE", "COMMUNITY")]
    [InlineData("OTHER", null, "GENERAL")]
    public void An_exception_belongs_to_one_duty(string type, string? ruleKind, string duty)
    {
        Assert.Equal(duty, ResponsibilityRules.DutyFor(type, ruleKind));
        Assert.True(ResponsibilityRules.IsDuty(duty));
    }

    [Fact]
    public void The_next_owner_is_the_best_ranked_person_who_has_not_declined()
    {
        DutyCandidate[] line = [new() { UserKey = 3, CandidateRank = 2 }, new() { UserKey = 1, CandidateRank = 0 }, new() { UserKey = 2, CandidateRank = 1 }];
        Assert.Equal(1L, ResponsibilityRules.NextOwner(line, new HashSet<long>()));
        Assert.Equal(3L, ResponsibilityRules.NextOwner(line, new HashSet<long> { 1, 2 }));
        Assert.Null(ResponsibilityRules.NextOwner(line, new HashSet<long> { 1, 2, 3 }));
    }

    [Fact]
    public void A_reason_has_to_say_something()
    {
        Assert.Null(ResponsibilityRules.Reason("  no "));
        Assert.Null(ResponsibilityRules.Reason(new string('x', ResponsibilityRules.MaxReasonLength + 1)));
        Assert.Equal("Not my site", ResponsibilityRules.Reason(" Not my site "));
    }

    [Fact]
    public void Gaps_name_duties_with_nobody_or_nobody_behind()
    {
        var place = new DutyPlace(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        DutyEntry[] entries =
        [
            new("LEASING", ResponsibilityRules.Property, place.PropertyId, false),
            new("TURNS", ResponsibilityRules.Region, place.RegionId, true),
            new("DATA", ResponsibilityRules.Property, place.PropertyId, false),
            new("DATA", ResponsibilityRules.Organization, place.OrganizationId, false),
        ];
        var gaps = ResponsibilityRules.Gaps([place], entries);
        Assert.False(Assert.Single(gaps, g => g.DutyCode == "LEASING").NoPrimary);
        Assert.DoesNotContain(gaps, g => g.DutyCode is "TURNS" or "DATA");
        Assert.True(Assert.Single(gaps, g => g.DutyCode == "PROJECT").NoPrimary);
    }
}
