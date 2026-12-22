using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class ReviewHandoffTests
{
    [Fact]
    public void Every_hand_off_is_a_record_somebody_can_make_and_a_known_duty()
    {
        foreach (var h in ReviewHandoffs.All)
        {
            var made = ReviewCatalog.Actions.Any(a => a.Review == h.Review && a.Kind == h.Kind) || AskCatalog.Resident.Any(k => k.ReviewCode == h.Review && k.Code == h.Kind);
            Assert.True(made, $"{h.Review}: {h.Kind}");
            Assert.True(ResponsibilityRules.IsDuty(h.Duty), h.Duty);
            Assert.NotNull(CommCatalog.Find(h.EventCode));
        }
    }

    [Fact]
    public void Account_hand_offs_never_leave_the_app()
    {
        Assert.Equal(Redaction.InAppOnly, CommCatalog.Find(ReviewHandoffs.PrivateEvent)!.RedactionCode);
        Assert.Equal(SlackCategories.Work, SlackRules.CategoryOf(SlackRules.KindOf(ReviewHandoffs.Event)!));
    }
}
