using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class ThreadNoticeTests
{
    [Fact]
    public void Each_person_gets_one_notice_the_most_pressing_one_and_the_author_none()
    {
        var notices = ThreadNotices.Plan(new ThreadPost(ThreadSubjects.Exception, 1) { AskedOf = 2, Mentioned = [2, 3, 1], AnsweredAsker = 3, Involved = [1, 2, 3, 4] });

        Assert.Equal(["THREAD_QUESTION", "THREAD_MENTION", "THREAD_REPLY"], notices.Select(n => n.Code));
        Assert.Equal([2L], notices[0].Recipients);
        Assert.Equal([3L], notices[1].Recipients);
        Assert.Equal([4L], notices[2].Recipients);
    }

    [Theory]
    [InlineData(ThreadSubjects.Action, "ACTION_MENTION", "ACTION_COMMENT")]
    [InlineData(ThreadSubjects.Note, "NOTE_MENTION", "NOTE_REPLY")]
    [InlineData(ThreadSubjects.Property, "THREAD_MENTION", "THREAD_REPLY")]
    public void Action_and_note_threads_keep_their_old_event_codes(string subject, string mention, string reply)
    {
        var notices = ThreadNotices.Plan(new ThreadPost(subject, 1) { Mentioned = [2], Involved = [3] });
        Assert.Equal([mention, reply], notices.Select(n => n.Code));
        Assert.All(notices, n => Assert.NotNull(CommCatalog.Find(n.Code)));
    }

    [Fact]
    public void Nothing_is_sent_when_only_the_author_is_involved() =>
        Assert.Empty(ThreadNotices.Plan(new ThreadPost(ThreadSubjects.Action, 1) { Involved = [1] }));
}
