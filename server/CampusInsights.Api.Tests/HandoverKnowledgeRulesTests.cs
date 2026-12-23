using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class HandoverKnowledgeRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    [Fact]
    public void A_handover_replaces_the_place_the_person_holds()
    {
        Assert.Equal(new DutyHolders(9, 2), HandoverRules.Replace(new DutyHolders(1, 2), 1, 9));
        Assert.Equal(new DutyHolders(1, 9), HandoverRules.Replace(new DutyHolders(1, 2), 2, 9));
        Assert.Null(HandoverRules.Replace(new DutyHolders(1, 2), 3, 9));
    }

    [Fact]
    public void Nobody_is_both_primary_and_backup()
    {
        Assert.Equal(new DutyHolders(2, null), HandoverRules.Replace(new DutyHolders(1, 2), 1, 2));
        Assert.Equal(new DutyHolders(1, null), HandoverRules.Replace(new DutyHolders(1, 2), 2, 1));
    }

    [Fact]
    public void A_returned_handover_says_why()
    {
        Assert.Null(HandoverRules.AnswerProblem(true, null));
        Assert.NotNull(HandoverRules.AnswerProblem(false, " no "));
        Assert.Null(HandoverRules.AnswerProblem(false, "I am on leave that week"));
    }

    [Fact]
    public void Common_and_short_words_are_not_matched() =>
        Assert.Equal(new[] { "late", "turns", "c-003" }, KnowledgeRules.Words("Why are the late turns at C-003? Late!"));

    [Fact]
    public void Wildcards_in_a_word_are_escaped() => Assert.Equal(@"%50\%\_a%", KnowledgeRules.Like("50%_a"));

    [Fact]
    public void A_snippet_holds_the_word_it_matched()
    {
        var text = new string('a', 300) + " turnover " + new string('b', 300);
        var snippet = KnowledgeRules.Snippet(["turnover"], text);
        Assert.Contains("turnover", snippet);
        Assert.True(snippet.Length <= 162);
    }

    [Fact]
    public void A_case_is_seen_before_by_its_template_or_two_shared_words()
    {
        Assert.Equal(0, KnowledgeRules.SeenBefore(false, true, true, 1));
        Assert.True(KnowledgeRules.SeenBefore(true, false, false, 0) > KnowledgeRules.SeenBefore(false, true, true, 2));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(731, false)]
    public void The_review_date_is_ahead_and_not_too_far(int days, bool allowed) =>
        Assert.Equal(allowed, KnowledgeRules.Problem("Parts", "Which supplier?", "The framework one.", null, Today.AddDays(days), Today) is null);

    [Fact]
    public void Progress_leaves_out_cancelled_actions_and_counts_late_open_ones()
    {
        var progress = RollOutRules.Count([("COMPLETED", Today.AddDays(-5)), ("OPEN", Today.AddDays(-1)), ("BLOCKED", null), ("CANCELLED", Today)], Today);
        Assert.Equal(new RollOutProgress(3, 1, 1, 1, 2), progress);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(21, false)]
    public void A_roll_out_covers_two_to_twenty_properties(int properties, bool allowed) =>
        Assert.Equal(allowed, RollOutRules.Problem("Move the filters", null, properties, null, Today) is null);
}
