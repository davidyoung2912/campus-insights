using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class AskCatalogTests
{
    [Fact]
    public void Every_resident_ask_lands_on_a_review_that_can_close_it()
    {
        Assert.All(AskCatalog.Resident, k =>
        {
            Assert.NotNull(ReviewCatalog.Find(k.ReviewCode));
            Assert.Contains(ReviewCatalog.Actions, a => a.Review == k.ReviewCode && a.Kind == k.Code && a.Mode == ReviewMode.Transition);
        });
    }
}
