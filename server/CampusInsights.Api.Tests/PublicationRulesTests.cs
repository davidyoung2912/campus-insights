using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public sealed class PublicationRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    private static DateTime At(int day, int hour = 10) => new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_plain_message_to_a_vendor_has_no_problems() =>
        Assert.Empty(PublicationRules.Problems(PublicationRules.CrewJob, null, "The key is at the office.", Today, false, Today));

    [Theory]
    [InlineData("Write to me@example.com")]
    [InlineData("Call 555 010 9999")]
    [InlineData("See www.example.com")]
    public void Contacts_and_links_stay_out(string text) =>
        Assert.Contains("text", PublicationRules.Problems(PublicationRules.ConnectPackage, null, text, null, false, Today).Keys);

    [Fact]
    public void Only_an_owner_publication_has_a_title_and_a_snapshot()
    {
        Assert.Contains("title", PublicationRules.Problems(PublicationRules.Owner, " ", "Note", null, true, Today).Keys);
        var other = PublicationRules.Problems(PublicationRules.CrewJob, "Title", "Note", Today.AddDays(-1), true, Today);
        Assert.Equal(new[] { "replyBy", "snapshotId", "title" }, other.Keys.Order().ToArray());
    }

    [Fact]
    public void Closed_records_take_no_more_publications()
    {
        Assert.NotNull(PublicationRules.CrewClosed(CrewJobRules.Declined, true));
        Assert.NotNull(PublicationRules.CrewClosed(CrewJobRules.Accepted, false));
        Assert.Null(PublicationRules.CrewClosed(CrewJobRules.Offered, true));
        Assert.NotNull(PublicationRules.ConnectClosed(ConnectRules.Suspended, ReportApproval.Approved));
        Assert.Null(PublicationRules.ConnectClosed(ConnectRules.Active, ReportApproval.Approved));
    }

    [Fact]
    public void A_reply_is_due_two_working_days_later_and_a_late_one_is_said()
    {
        // Tuesday 10:00, so Thursday 10:00.
        Assert.Equal(At(24), PublicationRules.ReplyDue(At(22)));
        Assert.Equal("Campus aims to reply by 24 Dec.", PublicationRules.ReplyNote(At(22), At(23)));
        Assert.Equal("Campus's reply was due on 24 Dec.", PublicationRules.ReplyNote(At(22), At(28)));
        Assert.Null(PublicationRules.ReplyNote(null, At(28)));
    }

    [Fact]
    public void Waiting_counts_from_the_last_campus_message()
    {
        Assert.Equal(At(20), PublicationRules.OldestWaiting([(false, At(18)), (true, At(19)), (false, At(20)), (false, At(21))]));
        Assert.Null(PublicationRules.OldestWaiting([(false, At(18)), (true, At(19))]));
        Assert.Null(PublicationRules.VendorAskProblem([(false, At(1)), (false, At(2)), (true, At(3)), (false, At(4))]));
        Assert.NotNull(PublicationRules.VendorAskProblem([(false, At(1)), (false, At(2)), (false, At(3))]));
    }

    [Fact]
    public void A_withdrawn_publication_shows_no_text() =>
        Assert.Equal(PublicationRules.Withdrawn, PublicationRules.Shown("Secret", Today, true));
}
