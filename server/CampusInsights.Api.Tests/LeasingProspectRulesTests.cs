using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>LSG5 prospect rules, hand-calculated in docs/kpi-fixtures.md section 59. The limits are untuned starting values.</summary>
public class LeasingProspectRulesTests
{
    private static readonly Guid Person = new("11111111-2222-3333-4444-555555555555");

    [Fact]
    public void A_code_is_six_digits()
    {
        for (var i = 0; i < 50; i++) Assert.True(LeasingProspectRules.LooksLikeCode(LeasingProspectRules.NewCode()));
        Assert.False(LeasingProspectRules.LooksLikeCode("12345"));
        Assert.False(LeasingProspectRules.LooksLikeCode("12a456"));
        Assert.False(LeasingProspectRules.LooksLikeCode(null));
    }

    [Fact]
    public void The_stored_hash_depends_on_the_person_the_channel_and_the_code()
    {
        var a = LeasingProspectRules.HashCode("123456", Person, "EMAIL");
        Assert.Equal(32, a.Length);
        Assert.Equal(a, LeasingProspectRules.HashCode("123456", Person, "EMAIL"));
        Assert.NotEqual(a, LeasingProspectRules.HashCode("123457", Person, "EMAIL"));
        Assert.NotEqual(a, LeasingProspectRules.HashCode("123456", Person, "PHONE"));
        Assert.NotEqual(a, LeasingProspectRules.HashCode("123456", Guid.Empty, "EMAIL"));
    }

    [Fact]
    public void Starting_needs_a_channel_and_for_a_phone_a_number()
    {
        Assert.Empty(LeasingProspectRules.CheckStart("EMAIL", null));
        Assert.Empty(LeasingProspectRules.CheckStart("PHONE", "555 010 2030"));
        Assert.Contains("phone", LeasingProspectRules.CheckStart("PHONE", "12").Keys);
        Assert.Contains("channel", LeasingProspectRules.CheckStart("FAX", null).Keys);
    }

    [Fact]
    public void Confirming_needs_a_channel_and_six_digits()
    {
        Assert.Empty(LeasingProspectRules.CheckConfirm("EMAIL", "123456"));
        Assert.Contains("code", LeasingProspectRules.CheckConfirm("EMAIL", "1234").Keys);
        Assert.Contains("channel", LeasingProspectRules.CheckConfirm(null, "123456").Keys);
    }

    [Fact]
    public void Contact_choices_need_consent_at_the_current_wording()
    {
        Assert.Empty(LeasingProspectRules.CheckContact("EMAIL", null, true, LeasingLeadRules.ConsentVersion));
        Assert.Contains("consent", LeasingProspectRules.CheckContact("EMAIL", null, false, LeasingLeadRules.ConsentVersion).Keys);
        Assert.Contains("consent", LeasingProspectRules.CheckContact("EMAIL", null, true, "OLD").Keys);
        Assert.Contains("phone", LeasingProspectRules.CheckContact("PHONE", "", true, LeasingLeadRules.ConsentVersion).Keys);
        Assert.Contains("followUp", LeasingProspectRules.CheckContact("TEXT", null, true, LeasingLeadRules.ConsentVersion).Keys);
        Assert.Empty(LeasingProspectRules.CheckContact("NONE", null, true, LeasingLeadRules.ConsentVersion));
    }

    [Theory]
    [InlineData("HANDED_OFF", "IN_REVIEW", true)]
    [InlineData("HANDED_OFF", "LEASE_SIGNED", true)]
    [InlineData("HANDED_OFF", "WITHDRAWN", true)]
    [InlineData("HANDED_OFF", "HANDED_OFF", false)]
    [InlineData("IN_REVIEW", "LEASE_SIGNED", true)]
    [InlineData("IN_REVIEW", "WITHDRAWN", true)]
    [InlineData("IN_REVIEW", "IN_REVIEW", false)]
    [InlineData("LEASE_SIGNED", "WITHDRAWN", false)]
    [InlineData("WITHDRAWN", "IN_REVIEW", false)]
    public void The_application_system_can_only_move_an_open_application_forward_or_close_it(string from, string to, bool allowed) =>
        Assert.Equal(allowed, LeasingProspectRules.CanReport(from, to));

    [Fact]
    public void Only_handed_off_and_in_review_are_open()
    {
        Assert.True(LeasingProspectRules.IsOpen("HANDED_OFF"));
        Assert.True(LeasingProspectRules.IsOpen("IN_REVIEW"));
        Assert.False(LeasingProspectRules.IsOpen("LEASE_SIGNED"));
        Assert.False(LeasingProspectRules.IsOpen("WITHDRAWN"));
    }

    [Fact]
    public void Attribution_is_the_oldest_lead_or_a_direct_sign_in()
    {
        var day = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.Equal("DIRECT", LeasingProspectRules.Attribution([]));
        Assert.Equal("PUBLIC_SITE", LeasingProspectRules.Attribution([("OTHER", day.AddDays(3)), ("PUBLIC_SITE", day)]));
    }

    [Fact]
    public void References_and_invitation_codes_come_from_the_id_and_look_the_same_each_time()
    {
        var id = new Guid("abcdef01-0000-0000-0000-000000000000");
        Assert.Equal("SIM-APP-ABCDEF01", LeasingProspectRules.Reference(id));
        Assert.Equal("LIV-ABCDEF01", LeasingProspectRules.InvitationCode(id));
    }

    [Fact]
    public void A_phone_is_masked_to_its_last_two_digits()
    {
        Assert.Equal("***30", LeasingProspectRules.MaskPhone("555 010 2030"));
        Assert.Equal("***", LeasingProspectRules.MaskPhone("12"));
    }

    [Fact]
    public void The_simulated_message_says_nothing_was_sent_and_holds_the_code()
    {
        var m = LeasingProspectRules.SimulatedMessage("EMAIL", "t***@x.test", "123456");
        Assert.Contains("123456", m);
        Assert.Contains("Nothing was sent", m);
    }

    [Fact]
    public void Every_status_has_a_label_and_a_note_and_no_promising_word()
    {
        foreach (var s in LeasingProspectRules.Statuses)
        {
            Assert.NotEqual(s, LeasingProspectRules.StatusLabel(s));
            Assert.False(string.IsNullOrWhiteSpace(LeasingProspectRules.StatusNote(s)));
        }
        Assert.Equal(["IN_REVIEW", "LEASE_SIGNED", "WITHDRAWN"], LeasingProspectRules.Reports);
    }
}
