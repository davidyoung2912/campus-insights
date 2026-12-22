using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>FAM1: the pure rules of Campus Family invitations (docs/kpi-fixtures.md section 53b).</summary>
public class FamilyInvitationRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_token_is_long_unique_and_url_safe_and_only_its_hash_is_kept()
    {
        var a = FamilyInvitationRules.NewToken();
        var b = FamilyInvitationRules.NewToken();
        Assert.NotEqual(a, b);
        Assert.True(a.Length >= 43);
        Assert.Matches("^[A-Za-z0-9_-]+$", a);
        Assert.Equal(32, FamilyInvitationRules.HashToken(a).Length);
        Assert.Equal(FamilyInvitationRules.HashToken(a), FamilyInvitationRules.HashToken(a));
        Assert.NotEqual(FamilyInvitationRules.HashToken(a), FamilyInvitationRules.HashToken(b));
    }

    [Fact]
    public void The_hash_is_sha256_of_the_utf8_token() =>
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", Convert.ToHexString(FamilyInvitationRules.HashToken("abc")));

    [Theory]
    [InlineData("PENDING", 1, "PENDING")]
    [InlineData("PENDING", 0, "EXPIRED")]
    [InlineData("PENDING", -5, "EXPIRED")]
    [InlineData("ACCEPTED", -5, "ACCEPTED")]
    [InlineData("REVOKED", 5, "REVOKED")]
    public void The_state_a_reader_sees_counts_a_late_pending_invitation_as_expired(string stored, int daysLeft, string expected) =>
        Assert.Equal(expected, FamilyInvitationRules.EffectiveStatus(stored, Now.AddDays(daysLeft), Now));

    [Fact]
    public void An_invitation_is_open_for_fourteen_days() => Assert.Equal(Now.AddDays(14), FamilyInvitationRules.ExpiryFrom(Now));

    [Theory]
    [InlineData("GUARANTOR", true)]
    [InlineData("PAYER", true)]
    [InlineData("EMERGENCY", true)]
    [InlineData("SUPPORTER", false)]
    [InlineData("DELEGATE", false)]
    [InlineData("ADMIN", false)]
    [InlineData("guarantor", false)]
    [InlineData(null, false)]
    public void Only_a_family_relationship_can_be_offered(string? code, bool expected) => Assert.Equal(expected, FamilyInvitationRules.CanInvite(code));

    [Fact]
    public void Every_family_relationship_says_what_it_will_show_and_the_privacy_line_always_follows()
    {
        foreach (var r in ConstituentCatalog.All.Where(r => r.Product == "family"))
            Assert.NotEmpty(FamilyInvitationRules.WillSee(r.Code));
        Assert.Contains(FamilyInvitationRules.WillNotSee(), s => s.Contains("messages", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("dana@example.com", "d***@example.com")]
    [InlineData("x@y.z", "x***@y.z")]
    [InlineData("nope", "***")]
    public void An_email_is_masked_to_its_first_letter_and_domain(string email, string expected) => Assert.Equal(expected, FamilyInvitationRules.MaskEmail(email));

    [Theory]
    [InlineData("a@b.co", true)]
    [InlineData("a@b", false)]
    [InlineData("@b.co", false)]
    [InlineData("a b@c.co", false)]
    [InlineData("a@@b.co", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void An_email_must_look_like_one(string? email, bool expected) => Assert.Equal(expected, FamilyInvitationRules.LooksLikeEmail(email));

    [Fact]
    public void A_complete_acceptance_has_no_problems() =>
        Assert.Empty(FamilyInvitationRules.CheckAcceptance("Dana", "a-long-enough-password", FamilyInvitationRules.DemoVerificationCode, true));

    [Fact]
    public void Each_problem_is_named_by_its_field_and_never_echoes_the_password()
    {
        var e = FamilyInvitationRules.CheckAcceptance(" ", "short", "000000", false);
        Assert.Equal(["confirmed", "displayName", "password", "verificationCode"], e.Keys.Order().ToArray());
        Assert.DoesNotContain(e.Values.SelectMany(v => v), m => m.Contains("short", StringComparison.Ordinal));
    }
}
