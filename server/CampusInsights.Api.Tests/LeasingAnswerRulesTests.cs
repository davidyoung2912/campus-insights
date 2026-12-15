using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>LSG3 approved answers and the hand-off rules, hand-calculated in docs/kpi-fixtures.md section 57. The limits are untuned starting values.</summary>
public class LeasingAnswerRulesTests
{
    private static IReadOnlyDictionary<string, string[]> Check(string? topic = "RENT", string? note = "Is there a quiet floor?", string? name = "Dana", string? email = "dana@example.com", string? phone = null, string? followUp = "EMAIL", bool consent = true, string? version = LeasingLeadRules.ConsentVersion) =>
        LeasingAnswerRules.Check(topic, note, name, email, phone, followUp, consent, version);

    [Fact]
    public void Answer_codes_are_unique_and_each_topic_is_on_the_list()
    {
        Assert.Equal(LeasingAnswerRules.Answers.Count, LeasingAnswerRules.Answers.Select(a => a.Code).Distinct().Count());
        Assert.All(LeasingAnswerRules.Answers, a => Assert.True(LeasingAnswerRules.IsTopic(a.Topic), a.Code));
    }

    [Fact]
    public void No_approved_answer_uses_a_word_that_promises()
    {
        foreach (var a in LeasingAnswerRules.Answers)
            foreach (var w in LeasingAnswerRules.PromiseWords)
                Assert.DoesNotContain(w, a.Answer + " " + a.Question, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void An_answer_only_points_to_a_known_page()
    {
        var pages = new[] { null, "search", "property", "tour", "apply" };
        Assert.All(LeasingAnswerRules.Answers, a => Assert.Contains(a.NextPage, pages));
    }

    [Fact]
    public void A_complete_question_has_no_problems_and_a_note_is_optional()
    {
        Assert.Empty(Check());
        Assert.Empty(Check(note: null));
        Assert.Empty(Check(topic: "OTHER", note: ""));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("PRICE_MATCH")]
    public void A_topic_must_come_from_the_list(string? topic) => Assert.Contains("topic", Check(topic: topic).Keys);

    [Fact]
    public void A_note_is_short_plain_and_has_no_email_address()
    {
        Assert.Empty(Check(note: new string('x', 300)));
        Assert.Contains("note", Check(note: new string('x', 301)).Keys);
        Assert.Contains("note", Check(note: "write to dana@example.com").Keys);
        Assert.Contains("note", Check(note: "bell\a").Keys);
    }

    [Fact]
    public void Contact_and_consent_follow_the_lead_rules()
    {
        Assert.Contains("email", Check(email: "nope").Keys);
        Assert.Contains("givenName", Check(name: "").Keys);
        Assert.Contains("phone", Check(followUp: "PHONE").Keys);
        Assert.Contains("consent", Check(consent: false).Keys);
        Assert.Contains("consent", Check(version: "OLD").Keys);
    }
}
