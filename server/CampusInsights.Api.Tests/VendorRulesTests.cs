using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>CRW1: the pure rules of the Campus Crew vendor directory (docs/kpi-fixtures.md section 54).</summary>
public class VendorRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    [Theory]
    [InlineData(null, "MISSING")]
    [InlineData("2026-12-13", "EXPIRED")]
    [InlineData("2026-12-14", "ENDING_SOON")]
    [InlineData("2027-01-13", "ENDING_SOON")]
    [InlineData("2027-01-14", "VALID")]
    public void A_document_is_missing_expired_ending_soon_or_valid(string? expiry, string expected) =>
        Assert.Equal(expected, VendorRules.DocumentState(expiry is null ? null : DateOnly.Parse(expiry), Today));

    private static Dictionary<string, DateOnly?> Docs(DateOnly? insurance, DateOnly? licence) =>
        new() { ["INSURANCE"] = insurance, ["LICENSE"] = licence };

    [Fact]
    public void A_company_is_active_only_with_both_required_documents_in_date()
    {
        var ok = new DateOnly(2027, 6, 1);
        Assert.Equal("ACTIVE", VendorRules.CompanyState("ACTIVE", Docs(ok, ok), Today));
        Assert.Equal("EXPIRED", VendorRules.CompanyState("ACTIVE", Docs(ok, new DateOnly(2026, 12, 1)), Today));
        Assert.Equal("EXPIRED", VendorRules.CompanyState("ACTIVE", Docs(ok, null), Today));
        Assert.Equal("EXPIRED", VendorRules.CompanyState("ACTIVE", new Dictionary<string, DateOnly?>(), Today));
    }

    [Fact]
    public void Safety_training_is_recorded_but_not_required()
    {
        var ok = new DateOnly(2027, 6, 1);
        var docs = Docs(ok, ok);
        docs["SAFETY_TRAINING"] = new DateOnly(2020, 1, 1);
        Assert.Equal("ACTIVE", VendorRules.CompanyState("ACTIVE", docs, Today));
    }

    [Fact]
    public void A_hand_set_suspension_wins_over_dates()
    {
        var ok = new DateOnly(2027, 6, 1);
        Assert.Equal("SUSPENDED", VendorRules.CompanyState("SUSPENDED", Docs(ok, ok), Today));
        Assert.Equal("SUSPENDED", VendorRules.CompanyState("SUSPENDED", Docs(null, null), Today));
    }

    [Fact]
    public void A_worker_follows_the_company_and_their_own_clearance()
    {
        Assert.Equal("ACTIVE", VendorRules.WorkerState("ACTIVE", "ACTIVE", null, Today));
        Assert.Equal("ACTIVE", VendorRules.WorkerState("ACTIVE", "ACTIVE", Today, Today));
        Assert.Equal("EXPIRED", VendorRules.WorkerState("ACTIVE", "ACTIVE", Today.AddDays(-1), Today));
        Assert.Equal("SUSPENDED", VendorRules.WorkerState("ACTIVE", "SUSPENDED", null, Today));
        Assert.Equal("SUSPENDED", VendorRules.WorkerState("SUSPENDED", "ACTIVE", null, Today));
        Assert.Equal("EXPIRED", VendorRules.WorkerState("EXPIRED", "ACTIVE", null, Today));
    }

    [Fact]
    public void A_suspended_or_expired_company_or_worker_gets_no_new_assignment_and_says_why()
    {
        Assert.True(VendorRules.CanBeAssigned("ACTIVE", "ACTIVE"));
        Assert.Null(VendorRules.BlockReason("ACTIVE", "ACTIVE"));
        Assert.Contains("company is suspended", VendorRules.BlockReason("SUSPENDED", "SUSPENDED"));
        Assert.Contains("document", VendorRules.BlockReason("EXPIRED", "EXPIRED"));
        Assert.Contains("suspended", VendorRules.BlockReason("ACTIVE", "SUSPENDED"));
        Assert.Contains("clearance", VendorRules.BlockReason("ACTIVE", "EXPIRED"));
    }

    [Theory]
    [InlineData("2026-12-13", false)]
    [InlineData("2026-12-14", true)]
    [InlineData(null, true)]
    public void A_property_approval_has_not_ended_before_today(string? until, bool expected) =>
        Assert.Equal(expected, VendorRules.CoverageApproved(until is null ? null : DateOnly.Parse(until), Today));

    [Fact]
    public void Each_role_sees_only_what_it_needs_of_the_company()
    {
        Assert.True(VendorRules.CanSeeRoster("ADMIN")); Assert.True(VendorRules.CanSeeRoster("DISPATCHER")); Assert.True(VendorRules.CanSeeRoster("SUPERVISOR"));
        Assert.False(VendorRules.CanSeeRoster("TECHNICIAN")); Assert.False(VendorRules.CanSeeRoster("INVOICE_SUBMITTER"));
        Assert.True(VendorRules.CanSeeDocuments("ADMIN"));
        Assert.False(VendorRules.CanSeeDocuments("DISPATCHER")); Assert.False(VendorRules.CanSeeDocuments("TECHNICIAN"));
    }

    [Theory]
    [InlineData("ACTIVE", true)]
    [InlineData("SUSPENDED", true)]
    [InlineData("EXPIRED", false)]
    [InlineData(null, false)]
    public void Only_active_and_suspended_can_be_set_by_hand(string? status, bool expected) => Assert.Equal(expected, VendorRules.IsSettable(status));
}
