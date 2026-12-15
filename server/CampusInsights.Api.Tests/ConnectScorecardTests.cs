using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class ConnectScorecardTests
{
    private static ConnectScorecard.Value Of(IReadOnlyList<ConnectScorecard.Value> v, string code) => v.Single(x => x.Code == code);

    [Fact]
    public void Every_measure_has_a_definition_and_a_source_note()
    {
        Assert.Equal(4, ConnectScorecard.Measures.Count);
        Assert.All(ConnectScorecard.Measures, m => { Assert.False(string.IsNullOrWhiteSpace(m.Definition)); Assert.False(string.IsNullOrWhiteSpace(m.Source)); });
        Assert.Equal(ConnectScorecard.Measures.Count, ConnectScorecard.Measures.Select(m => m.Code).Distinct().Count());
    }

    [Fact]
    public void A_property_with_enough_beds_shows_every_measure()
    {
        var v = ConnectScorecard.Compute(200, 150);
        Assert.Equal(200m, Of(v, ConnectScorecard.RentableBeds).Number);
        Assert.Equal(150m, Of(v, ConnectScorecard.LeasedBeds).Number);
        Assert.Equal(50m, Of(v, ConnectScorecard.VacantBeds).Number);
        Assert.Equal(0.75m, Of(v, ConnectScorecard.LeasedOccupancy).Number);
        Assert.All(v, x => Assert.Null(x.HiddenReason));
    }

    [Fact]
    public void A_small_leased_count_hides_leased_vacant_and_the_ratio_but_not_inventory()
    {
        var v = ConnectScorecard.Compute(100, 3);
        Assert.Equal(100m, Of(v, ConnectScorecard.RentableBeds).Number);
        foreach (var code in new[] { ConnectScorecard.LeasedBeds, ConnectScorecard.VacantBeds, ConnectScorecard.LeasedOccupancy })
        {
            Assert.Null(Of(v, code).Number);
            Assert.Equal(ConnectScorecard.Suppressed, Of(v, code).HiddenReason);
        }
    }

    [Fact]
    public void No_snapshot_is_no_data_never_zero()
    {
        foreach (var v in new[] { ConnectScorecard.Compute(null, null), ConnectScorecard.Compute(100, null), ConnectScorecard.Compute(null, 5) })
            Assert.All(v, x => { Assert.Null(x.Number); Assert.Equal(ConnectScorecard.NoData, x.HiddenReason); });
    }

    [Fact]
    public void A_hidden_value_always_says_why_and_a_shown_one_never_does()
    {
        foreach (var (r, l) in new[] { (4, 4), (100, 3), (100, 100), (10, 5), (200, 150) })
            Assert.All(ConnectScorecard.Compute(r, l), x => Assert.Equal(x.Number is null, x.HiddenReason is not null));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Fall scorecard", true)]
    [InlineData("<b>Fall</b>", false)]
    public void A_title_is_plain_text_and_not_empty(string? title, bool ok) => Assert.Equal(ok, ConnectPackageRules.TitleProblem(title) is null);

    [Fact]
    public void A_title_and_a_note_have_a_length_limit()
    {
        Assert.NotNull(ConnectPackageRules.TitleProblem(new string('a', ConnectPackageRules.TitleMax + 1)));
        Assert.Null(ConnectPackageRules.TitleProblem(new string('a', ConnectPackageRules.TitleMax)));
        Assert.NotNull(ConnectPackageRules.NoteProblem(new string('a', ConnectPackageRules.NoteMax + 1)));
        Assert.Null(ConnectPackageRules.NoteProblem(null));
        Assert.Null(ConnectPackageRules.NoteProblem("Figures match the snapshot."));
    }

    [Theory]
    [InlineData(ReportApproval.Approved, true)]
    [InlineData(ReportApproval.Draft, false)]
    [InlineData(ReportApproval.Pending, false)]
    [InlineData(ReportApproval.Rejected, false)]
    public void A_partner_sees_an_approved_package_only(string status, bool sees) => Assert.Equal(sees, ConnectPackageRules.PartnerMaySee(status));

    [Fact]
    public void A_package_needs_access_in_force_and_the_product_permitted()
    {
        (string, string)[] withPackages = [(ConnectRules.ReportPackage, ConnectRules.View)];
        (string, string)[] without = [(ConnectRules.Scorecard, ConnectRules.View)];
        Assert.Null(ConnectPackageRules.CreateProblem(ConnectRules.Active, withPackages));
        Assert.Null(ConnectPackageRules.CreateProblem(ConnectRules.ReviewDue, withPackages));
        Assert.NotNull(ConnectPackageRules.CreateProblem(ConnectRules.ReviewOverdue, withPackages));
        Assert.NotNull(ConnectPackageRules.CreateProblem(ConnectRules.Suspended, withPackages));
        Assert.NotNull(ConnectPackageRules.CreateProblem(ConnectRules.Active, without));
    }

    [Fact]
    public void A_package_follows_the_report_approval_rules()
    {
        Assert.True(ReportApproval.CanSubmit(ReportApproval.Partner, ReportApproval.Draft));
        Assert.True(ReportApproval.CanSubmit(ReportApproval.Partner, ReportApproval.Rejected));
        Assert.False(ReportApproval.CanSubmit(ReportApproval.Partner, ReportApproval.Approved));
        Assert.NotNull(ReportApproval.DecisionProblem(ReportApproval.Pending, approverIsAuthor: true));
        Assert.Null(ReportApproval.DecisionProblem(ReportApproval.Pending, approverIsAuthor: false));
        Assert.All(new[] { ReportApproval.Draft, ReportApproval.Pending, ReportApproval.Approved, ReportApproval.Rejected }, s => Assert.NotEqual(s, ConnectPackageRules.StatusLabel(s)));
    }
}
