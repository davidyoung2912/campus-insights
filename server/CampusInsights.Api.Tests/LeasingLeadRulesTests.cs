using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>LSG1 lead rules and the simulated bot check, hand-calculated in docs/kpi-fixtures.md section 55. Every limit is an untuned starting value.</summary>
public class LeasingLeadRulesTests
{
    private static IReadOnlyDictionary<string, string[]> Check(string? name = "Dana", string? email = "dana@example.com", string? phone = null, string? followUp = "EMAIL", string? term = "FALL_2027", bool consent = true, string? version = LeasingLeadRules.ConsentVersion) =>
        LeasingLeadRules.Check(name, email, phone, followUp, term, consent, version);

    [Fact]
    public void A_complete_lead_has_no_problems() => Assert.Empty(Check());

    [Theory]
    [InlineData("", "givenName")]
    [InlineData(null, "givenName")]
    public void A_name_is_required(string? name, string field) => Assert.Contains(field, Check(name: name).Keys);

    [Theory]
    [InlineData("nope")]
    [InlineData("a@b")]
    [InlineData("")]
    public void An_email_must_look_like_one(string email) => Assert.Contains("email", Check(email: email).Keys);

    [Fact]
    public void A_call_needs_a_phone_number_and_the_number_must_look_like_one()
    {
        Assert.Contains("phone", Check(followUp: "PHONE").Keys);
        Assert.Contains("phone", Check(followUp: "PHONE", phone: "12").Keys);
        Assert.Empty(Check(followUp: "PHONE", phone: "+1 (555) 010-2030"));
        Assert.Contains("phone", Check(followUp: "EMAIL", phone: "call me").Keys);
    }

    [Fact]
    public void The_follow_up_and_term_must_come_from_the_lists_and_consent_must_be_ticked_at_the_current_version()
    {
        Assert.Contains("followUp", Check(followUp: "SMS").Keys);
        Assert.Contains("moveInTerm", Check(term: "WINTER_2027").Keys);
        Assert.Empty(Check(term: "FLEXIBLE"));
        Assert.Empty(Check(term: null));
        Assert.Contains("consent", Check(consent: false).Keys);
        Assert.Contains("consent", Check(version: "OLD").Keys);
    }

    [Fact]
    public void An_email_is_compared_lower_case_and_shown_masked()
    {
        Assert.Equal("dana@example.com", LeasingLeadRules.NormalizeEmail("  Dana@Example.COM "));
        Assert.Equal("d***@example.com", LeasingLeadRules.Mask("dana@example.com"));
    }

    [Fact]
    public void The_bot_check_needs_a_signed_token_held_a_few_seconds_and_an_empty_hidden_field()
    {
        var c = new LeadChallenge(new byte[32]);
        var t0 = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
        var token = c.Issue(t0);
        Assert.Null(c.Problem(token, null, t0.AddSeconds(10)));
        Assert.Null(c.Problem(token, "", t0.AddMinutes(29)));
        Assert.NotNull(c.Problem(token, null, t0.AddSeconds(1)));          // too quick: a script, not a person
        Assert.NotNull(c.Problem(token, null, t0.AddMinutes(31)));         // expired
        Assert.NotNull(c.Problem(token, "http://spam", t0.AddSeconds(10))); // the hidden field was filled
        Assert.NotNull(c.Problem(null, null, t0.AddSeconds(10)));
        Assert.NotNull(c.Problem("1.abc", null, t0.AddSeconds(10)));
        Assert.NotNull(new LeadChallenge(new byte[32].Select(_ => (byte)7).ToArray()).Problem(token, null, t0.AddSeconds(10))); // signed with another key
    }

    [Fact]
    public void The_amenity_list_is_fixed_and_every_code_has_words()
    {
        Assert.Equal(13, LeasingContent.Amenities.Count);
        Assert.Equal("Pool", LeasingContent.Label("POOL"));
        Assert.Equal(5, LeasingLeadRules.DailyLeadsPerEmail);
        Assert.Equal(90, LeasingLeadRules.DuplicateWindowDays);
    }
}
