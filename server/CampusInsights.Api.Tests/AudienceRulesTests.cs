using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>The rule that keeps the products apart (CE4): an audience's accounts reach only that audience's endpoints, and staff reach none.</summary>
public class AudienceRulesTests
{
    [Theory]
    [InlineData("RESIDENT", new[] { "LIVING.USE" }, true)]
    [InlineData("FAMILY", new[] { "FAMILY.USE" }, true)]
    [InlineData("VENDOR", new[] { "CREW.USE" }, true)]
    [InlineData("PROSPECT", new[] { "LEASING.USE" }, true)]
    [InlineData("CONNECT", new[] { "CONNECT.USE" }, true)]
    [InlineData("EMPLOYEE", new[] { "PORTFOLIO.READ" }, true)]
    [InlineData("EMPLOYEE", new[] { "LEASING.READ" }, true)]
    [InlineData("EMPLOYEE", new string[0], true)]
    [InlineData("FAMILY", new[] { "CREW.USE" }, false)]
    [InlineData("VENDOR", new[] { "FAMILY.USE" }, false)]
    [InlineData("RESIDENT", new[] { "FAMILY.USE" }, false)]
    [InlineData("EMPLOYEE", new[] { "FAMILY.USE" }, false)]
    [InlineData("EMPLOYEE", new[] { "LIVING.USE" }, false)]
    [InlineData("UNIVERSITY_PARTNER", new[] { "CONNECT.USE" }, false)]
    [InlineData("FAMILY", new[] { "PORTFOLIO.READ" }, false)]
    [InlineData("CONNECT", new[] { "LEASING.READ" }, false)]
    [InlineData("PROSPECT", new string[0], false)]
    [InlineData("LEASING_STAFF", new[] { "LEASINGTEAM.USE" }, true)]
    [InlineData("LEASING_STAFF", new[] { "LEASING.USE" }, false)]
    [InlineData("LEASING_STAFF", new[] { "LEASING.READ" }, false)]
    [InlineData("PROSPECT", new[] { "LEASINGTEAM.USE" }, false)]
    [InlineData("EMPLOYEE", new[] { "LEASINGTEAM.USE" }, false)]
    [InlineData("HOUSEHOLD", new[] { "HOUSEHOLD.USE" }, true)]
    [InlineData("LIVING_STAFF", new[] { "LIVINGTEAM.USE" }, true)]
    [InlineData("LIVING_STAFF", new[] { "LIVINGDESK.USE" }, true)]
    [InlineData("RESIDENT", new[] { "LIVINGDESK.USE" }, false)]
    [InlineData("LIVING_STAFF", new[] { "LIVINGASSIST.USE" }, true)]
    [InlineData("RESIDENT", new[] { "LIVINGASSIST.USE" }, false)]
    [InlineData("LIVING_STAFF", new[] { "LIVINGMANAGE.USE" }, true)]
    [InlineData("RESIDENT", new[] { "LIVINGMANAGE.USE" }, false)]
    [InlineData("HOUSEHOLD", new[] { "LIVING.USE" }, false)]
    [InlineData("RESIDENT", new[] { "HOUSEHOLD.USE" }, false)]
    [InlineData("RESIDENT", new[] { "LIVINGTEAM.USE" }, false)]
    [InlineData("LIVING_STAFF", new[] { "LIVING.USE" }, false)]
    [InlineData("EMPLOYEE", new[] { "LIVINGTEAM.USE" }, false)]
    [InlineData("FAMILY", new[] { "FAMILY.USE", "PORTFOLIO.READ" }, false)]
    public void An_audience_reaches_only_its_own_endpoints(string domain, string[] codes, bool allowed) =>
        Assert.Equal(allowed, AccessRules.AudienceAllows(domain, codes));

    [Fact]
    public void Every_outside_domain_is_a_domain_and_has_one_audience()
    {
        foreach (var d in new[] { AccessRules.Family, AccessRules.Vendor, AccessRules.Prospect, AccessRules.Connect, AccessRules.Resident, AccessRules.LeasingStaff, AccessRules.Household, AccessRules.LivingStaff })
        {
            Assert.True(AccessRules.IsDomain(d));
            Assert.NotNull(AccessRules.AudienceForDomain(d));
        }
        Assert.All(new[] { AccessRules.Employee, AccessRules.Investor, AccessRules.UniversityPartner, AccessRules.PlatformAdmin }, d => Assert.Null(AccessRules.AudienceForDomain(d)));
        Assert.Equal(12, AccessRules.Domains.Count);
    }
}
