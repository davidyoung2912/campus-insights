using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class ConnectRoomTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_note_is_required(string? note) => Assert.NotNull(ConnectRoomRules.NoteProblem(note));

    [Fact]
    public void A_note_is_plain_and_short()
    {
        Assert.Null(ConnectRoomRules.NoteProblem("Please confirm the snapshot date."));
        Assert.NotNull(ConnectRoomRules.NoteProblem(new string('a', 201)));
        Assert.NotNull(ConnectRoomRules.NoteProblem("write to me@example.org"));
        Assert.NotNull(ConnectRoomRules.NoteProblem("see https://example.org"));
        Assert.NotNull(ConnectRoomRules.NoteProblem("see www.example.org"));
    }

    [Fact]
    public void Comments_waiting_for_a_reply_are_capped_per_package()
    {
        Assert.Null(ConnectRoomRules.CommentProblem(ConnectRoomRules.MaxWaitingPerPackage - 1));
        Assert.NotNull(ConnectRoomRules.CommentProblem(ConnectRoomRules.MaxWaitingPerPackage));
    }

    [Fact]
    public void Only_an_unanswered_partner_comment_takes_a_reply()
    {
        Assert.Null(ConnectRoomRules.ReplyProblem(ConnectRoomRules.SidePartner, false));
        Assert.NotNull(ConnectRoomRules.ReplyProblem(ConnectRoomRules.SidePartner, true));
        Assert.NotNull(ConnectRoomRules.ReplyProblem(ConnectRoomRules.SideCampus, false));
    }

    [Theory]
    [InlineData("ACTIVE", 150, "The next review is in 150 days.")]
    [InlineData("REVIEW_DUE", 10, "The review is due in 10 days.")]
    public void Review_standing_counts_days_to_the_next_review(string state, int days, string expected) =>
        Assert.Equal(expected, ConnectRoomRules.ReviewStanding(state, Today.AddDays(days), Today));

    [Fact]
    public void An_overdue_review_says_partners_see_nothing()
    {
        var s = ConnectRoomRules.ReviewStanding(ConnectRules.ReviewOverdue, Today.AddDays(-20), Today);
        Assert.Contains("20 days ago", s);
        Assert.Contains("see nothing", s);
    }

    [Fact]
    public void Labels_cover_the_fixed_kinds_and_roles()
    {
        Assert.Equal("Opened the evidence room", ConnectRoomRules.KindLabel(ConnectRoomRules.RoomOpened));
        Assert.Equal("Added a comment", ConnectRoomRules.KindLabel(ConnectRoomRules.CommentAdded));
        Assert.Equal("Housing director", ConnectRoomRules.RoleLabel("DIRECTOR"));
        Assert.Equal("Facilities representative", ConnectRoomRules.RoleLabel("FACILITIES"));
    }

    [Fact]
    public void The_room_contracts_name_no_person()
    {
        foreach (var t in new[] { typeof(ConnectCommentData), typeof(ConnectRoomPackageData), typeof(ConnectRoomEvidenceData), typeof(ConnectRoomData), typeof(ConnectAccessEventData) })
            Assert.DoesNotContain(t.GetProperties(), p => (p.Name.Contains("Name", StringComparison.Ordinal) && p.Name != "ObligationName") || p.Name.Contains("User", StringComparison.Ordinal) || p.Name.EndsWith("Key", StringComparison.Ordinal));
    }
}
