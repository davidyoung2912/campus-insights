using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class ThreadRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    private static string? Check(string type, string text = "Hello", bool asked = false, DateOnly? due = null, int mentions = 0, string side = ThreadSides.Internal) =>
        ThreadRules.MessageProblem(side, type, text, asked, due, mentions, Today);

    [Fact]
    public void A_question_has_a_person_and_a_date_and_nothing_else_does()
    {
        Assert.Null(Check(MessageTypes.Question, asked: true, due: Today));
        Assert.NotNull(Check(MessageTypes.Question, due: Today));
        Assert.NotNull(Check(MessageTypes.Question, asked: true));
        Assert.NotNull(Check(MessageTypes.Question, asked: true, due: Today.AddDays(-1)));
        Assert.NotNull(Check(MessageTypes.Comment, asked: true));
        Assert.NotNull(Check(MessageTypes.Update, due: Today));
    }

    [Fact]
    public void A_shared_message_is_shorter_than_an_internal_one()
    {
        var long_ = new string('a', ThreadRules.MaxSharedText + 1);
        Assert.Null(Check(MessageTypes.Comment, long_));
        Assert.NotNull(Check(MessageTypes.Comment, long_, side: ThreadSides.Shared));
        Assert.NotNull(Check(MessageTypes.Comment, "   "));
        Assert.NotNull(Check("SHOUT"));
        Assert.NotNull(Check(MessageTypes.Comment, mentions: ThreadRules.MaxMentions + 1));
    }

    [Fact]
    public void Replies_stay_one_level_deep()
    {
        Assert.Equal(5, ThreadRules.ParentFor(5, null));
        Assert.Equal(5, ThreadRules.ParentFor(9, 5));
    }

    [Fact]
    public void Only_the_author_changes_a_message_and_not_after_withdrawing()
    {
        Assert.True(ThreadRules.CanChange(1, 1, false));
        Assert.False(ThreadRules.CanChange(1, 2, false));
        Assert.False(ThreadRules.CanChange(1, 1, true));
    }

    [Fact]
    public void A_question_stays_open_until_the_person_asked_replies()
    {
        Assert.True(ThreadRules.IsOpenQuestion(MessageTypes.Question, null, null));
        Assert.False(ThreadRules.IsOpenQuestion(MessageTypes.Question, DateTime.UnixEpoch, null));
        Assert.False(ThreadRules.IsOpenQuestion(MessageTypes.Question, null, DateTime.UnixEpoch));
        Assert.True(ThreadRules.Answers(3, 3));
        Assert.False(ThreadRules.Answers(3, 4));
    }

    [Fact]
    public void A_thread_opens_at_the_first_message_from_someone_else_not_yet_read()
    {
        (long, long)[] messages = [(1, 10), (2, 20), (3, 10), (4, 30)];
        Assert.Equal(1, ThreadRules.FirstUnread(messages, null, 20));
        Assert.Equal(4, ThreadRules.FirstUnread(messages, 2, 10));
        Assert.Null(ThreadRules.FirstUnread(messages, 4, 10));
    }
}
