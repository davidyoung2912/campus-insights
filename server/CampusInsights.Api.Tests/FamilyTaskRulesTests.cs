using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>FAM2: the pure rules of the Campus Family task centre (docs/kpi-fixtures.md section 53c).</summary>
public class FamilyTaskRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData("OPEN", 2026, 12, 13, "OVERDUE")]
    [InlineData("OPEN", 2026, 12, 14, "DUE_SOON")]
    [InlineData("OPEN", 2026, 12, 21, "DUE_SOON")]
    [InlineData("OPEN", 2026, 12, 22, "OPEN")]
    [InlineData("DONE", 2026, 12, 1, "DONE")]
    public void A_deadline_is_done_overdue_due_soon_or_open(string status, int y, int m, int d, string expected) =>
        Assert.Equal(expected, FamilyTaskRules.TaskState(status, new DateOnly(y, m, d), Today));

    [Fact]
    public void Days_left_is_negative_when_late_and_absent_when_done()
    {
        Assert.Equal(14, FamilyTaskRules.DaysLeft("OPEN", new DateOnly(2026, 12, 28), Today));
        Assert.Equal(-2, FamilyTaskRules.DaysLeft("OPEN", new DateOnly(2026, 12, 12), Today));
        Assert.Null(FamilyTaskRules.DaysLeft("DONE", new DateOnly(2026, 12, 12), Today));
    }

    [Theory]
    [InlineData("GUARANTOR", true, "GUARANTY", "SENT_FOR_SIGNATURE", true)]
    [InlineData("GUARANTOR", false, "GUARANTY", "SENT_FOR_SIGNATURE", false)]
    [InlineData("PAYER", true, "GUARANTY", "SENT_FOR_SIGNATURE", false)]
    [InlineData("GUARANTOR", true, "GUARANTY", "SIGNED", false)]
    [InlineData("GUARANTOR", true, "INSURANCE_PROOF", "SENT_FOR_SIGNATURE", false)]
    public void Only_the_designated_guarantor_signs_a_guaranty_that_is_waiting(string rel, bool signer, string doc, string status, bool expected) =>
        Assert.Equal(expected, FamilyTaskRules.CanSign(rel, signer, doc, status));

    [Theory]
    [InlineData("GUARANTOR", "INSURANCE_PROOF", "NOT_STARTED", true)]
    [InlineData("GUARANTOR", "INSURANCE_PROOF", "REJECTED", true)]
    [InlineData("GUARANTOR", "INSURANCE_PROOF", "SUBMITTED", false)]
    [InlineData("GUARANTOR", "INSURANCE_PROOF", "ACCEPTED", false)]
    [InlineData("EMERGENCY", "INSURANCE_PROOF", "NOT_STARTED", false)]
    [InlineData("GUARANTOR", "GUARANTY", "NOT_STARTED", false)]
    public void A_guarantor_gives_proof_until_it_waits_for_review(string rel, string doc, string status, bool expected) =>
        Assert.Equal(expected, FamilyTaskRules.CanProvideProof(rel, doc, status));

    [Fact]
    public void A_good_proof_has_no_problems_and_the_reference_is_normalised()
    {
        Assert.Empty(FamilyTaskRules.CheckProof(" pol-12345 ", new DateOnly(2027, 6, 30), Today));
        Assert.Equal("POL-12345", FamilyTaskRules.NormalizeReference(" pol-12345 "));
    }

    [Theory]
    [InlineData("AB1", "referenceCode")]
    [InlineData("has space 123", "referenceCode")]
    [InlineData("-LEADING-DASH", "referenceCode")]
    [InlineData(null, "referenceCode")]
    public void A_bad_reference_is_one_message_that_does_not_echo_it(string? reference, string field)
    {
        var errors = FamilyTaskRules.CheckProof(reference, new DateOnly(2027, 6, 30), Today);
        Assert.Single(errors);
        Assert.DoesNotContain(reference ?? "~", errors[field][0]);
    }

    [Fact]
    public void The_cover_must_run_at_least_thirty_days_from_today()
    {
        Assert.Empty(FamilyTaskRules.CheckProof("POL-12345", Today.AddDays(30), Today));
        Assert.True(FamilyTaskRules.CheckProof("POL-12345", Today.AddDays(29), Today).ContainsKey("expiryDate"));
        Assert.True(FamilyTaskRules.CheckProof("POL-12345", null, Today).ContainsKey("expiryDate"));
    }

    [Fact]
    public void The_simulated_signing_reference_is_stable_and_marked()
    {
        var id = Guid.Parse("0123abcd-0000-0000-0000-000000000000");
        Assert.Equal("SIM-0123ABCD", FamilyTaskRules.SigningReference(id));
        Assert.Equal(FamilyTaskRules.SigningReference(id), FamilyTaskRules.SigningReference(id));
    }

    [Fact]
    public void Only_a_relationship_with_the_documents_tab_reaches_these_pages()
    {
        Assert.Contains(FamilyTaskRules.RequiredTab, ConstituentCatalog.Find("family", "GUARANTOR")!.Tabs);
        Assert.DoesNotContain(FamilyTaskRules.RequiredTab, ConstituentCatalog.Find("family", "PAYER")!.Tabs);
        Assert.DoesNotContain(FamilyTaskRules.RequiredTab, ConstituentCatalog.Find("family", "EMERGENCY")!.Tabs);
    }
}
