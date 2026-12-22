using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.LeasingSupportRules;

namespace CampusInsights.Api.Tests;

public class LeasingSupportRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_share_ends_when_stopped_or_past_its_date()
    {
        Assert.Equal(R.Active, R.Status(Now.AddDays(1), null, Now));
        Assert.Equal(R.Expired, R.Status(Now, null, Now));
        Assert.Equal(R.Revoked, R.Status(Now.AddDays(1), Now, Now));
    }

    [Fact]
    public void A_share_needs_an_address_something_to_show_and_a_bounded_time()
    {
        Assert.Empty(R.CheckShare("a@b.test", 14, 1, false, null));
        Assert.Empty(R.CheckShare("a@b.test", null, 0, true, "Liked it"));
        var bad = R.CheckShare("nobody", R.MaxShareDays + 1, 0, false, new string('x', R.NoteMaxLength + 1));
        Assert.Equal(["days", "propertyIds", "supporterEmail", "tourNotes"], bad.Keys.Order());
    }

    [Fact]
    public void A_callback_note_holds_no_address_and_a_phone_choice_needs_a_number()
    {
        Assert.Empty(R.CheckCallback("COSTS", "What does parking cost?", "EMAIL", null));
        Assert.Equal(["note", "phone", "topic"], R.CheckCallback("X", "me@x.test", "PHONE", "1").Keys.Order());
    }

    [Fact]
    public void An_estimate_adds_rent_once_only_fees_and_chosen_monthly_extras()
    {
        var (lines, total) = R.Estimate(800m, 10, [("Application fee", 35m), ("Amenity fee", 75m)], [("Parking permit", 45m)]);
        Assert.Equal(4, lines.Count);
        Assert.Equal(8000m + 35m + 75m + 450m, total);
    }

    [Fact]
    public void Campus_family_follows_only_a_confirmed_relationship_and_a_lease()
    {
        Assert.Equal(R.NotConfirmed, R.Family(false, true).Status);
        Assert.Equal(R.ConfirmedWaiting, R.Family(true, false).Status);
        Assert.Equal(R.Ready, R.Family(true, true).Status);
    }
}
