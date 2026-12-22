using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public sealed class ShareLinkRulesTests
{
    private const string Id = "0f8fad5b-d9cb-469f-a165-70867728950e";

    [Theory]
    [InlineData("/finance", true)]
    [InlineData("/finance?propertyId=" + Id + "&termType=FALL", true)]
    [InlineData("/finance?termType=AUTUMN", false)]
    [InlineData("/finance?note=hello", false)]
    [InlineData("/finance?propertyId=" + Id + "&propertyId=" + Id, false)]
    [InlineData("/finance?", false)]
    [InlineData("/me/access?termType=FALL", false)]
    public void A_link_carries_only_the_allowed_context(string link, bool allowed) => Assert.Equal(allowed, CollaborationRules.IsShareLink(link));

    [Fact]
    public void The_property_comes_from_the_context_or_the_path()
    {
        Assert.Equal(Guid.Parse(Id), CollaborationRules.PropertyIn("/finance?propertyId=" + Id));
        Assert.Equal(Guid.Parse(Id), CollaborationRules.PropertyIn("/performance/properties/" + Id));
        Assert.Null(CollaborationRules.PropertyIn("/finance"));
    }

    [Theory]
    [InlineData("/finance", "FINANCE.READ")]
    [InlineData("/facilities?termType=FALL", "OPERATIONS.READ")]
    [InlineData("/work", "PORTFOLIO.READ")]
    [InlineData("/", null)]
    public void Each_area_needs_its_permission(string link, string? permission) => Assert.Equal(permission, CollaborationRules.PermissionFor(link));
}
