using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

public class ReviewPageTargetTests
{
    [Fact]
    public void A_code_in_two_lists_keeps_both_sets_of_buttons_and_amounts()
    {
        var page = new ReviewPage(ReviewCatalog.Find("assurance")!, new DateOnly(2026, 12, 1), new HashSet<string> { PermissionCodes.CollectionsWork }, [], []);
        page.List("under", "Under", [("Lease", "TEXT")], [new ReviewLine("L-1", ["L-1"], "L-1", Actions: ["request-backbill"], Amount: 120m)], "None.");
        page.List("cover", "Cover", [("Lease", "TEXT")], [new ReviewLine("L-1", ["L-1"], "L-1", Actions: ["record-cover"])], "None.");

        var target = page.Build("").Targets["L-1"];
        Assert.Equal(["record-cover", "request-backbill"], target.Actions.Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(120m, target.AmountFor("request-backbill"));
        Assert.Null(target.AmountFor("record-cover"));
    }
}
