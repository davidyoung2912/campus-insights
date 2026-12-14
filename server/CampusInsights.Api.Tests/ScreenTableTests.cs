using System.Text.Json;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>The export entries for screen tables (table experience plan, P7): which tables exist, what they need, and what a spec may carry. No server.</summary>
public class ScreenTableTests
{
    private static ExportSpec Spec(string dashboard, string widget) => new(dashboard, widget, new Dictionary<string, string>());

    [Theory]
    [InlineData("forecast", "versions")]
    [InlineData("forecast", "accuracy")]
    [InlineData("development", "comparison")]
    [InlineData("partnerships", "commitments")]
    [InlineData("ops", "exception-rules")]
    [InlineData("kpi", "occ-001")]
    public void A_screen_table_is_recognised(string dashboard, string widget) => Assert.True(ScreenTableCatalog.Handles(Spec(dashboard, widget)));

    [Theory]
    [InlineData("leasing", "occupancy-trend")]
    [InlineData("development", "capital-projects")]
    [InlineData("forecast", "anything-else")]
    public void A_dashboard_widget_or_unknown_screen_table_is_not_one(string dashboard, string widget) => Assert.False(ScreenTableCatalog.Handles(Spec(dashboard, widget)));

    [Fact]
    public void Only_the_pseudo_dashboards_have_no_dashboard_behind_them()
    {
        Assert.True(ScreenTableCatalog.IsScreenOnly("forecast"));
        Assert.True(ScreenTableCatalog.IsScreenOnly("kpi"));
        Assert.True(ScreenTableCatalog.IsScreenOnly("ops"));
        Assert.False(ScreenTableCatalog.IsScreenOnly("development"));
        Assert.False(ScreenTableCatalog.IsScreenOnly("partnerships"));
    }

    [Fact]
    public void Each_entry_needs_the_export_permission_and_its_screens_own()
    {
        Assert.Contains("REPORTS.EXPORT", ExportCatalog.Required("forecast"));
        Assert.Contains("PORTFOLIO.READ", ExportCatalog.Required("forecast"));
        Assert.Contains("PORTFOLIO.READ", ExportCatalog.Required("kpi"));
        Assert.Contains("ADMIN.DATA", ExportCatalog.Required("ops"));
        Assert.Contains("PARTNER.READ", ExportCatalog.Required("partnerships"));
    }

    [Fact]
    public void People_and_operations_tables_are_never_in_the_catalogue()
    {
        var all = ScreenTableCatalog.Fixed.Select(t => t.Dashboard + "/" + t.Widget).ToList();
        Assert.DoesNotContain(all, s => s.Contains("access", StringComparison.OrdinalIgnoreCase) || s.Contains("notice", StringComparison.OrdinalIgnoreCase) || s.Contains("grant", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_spec_may_carry_an_agreement_id_and_only_a_public_id()
    {
        using var ok = JsonDocument.Parse("""{"dashboard":"partnerships","widget":"commitments","filters":{"agreementId":"3f2504e0-4f89-41d3-9a0c-0305e82c3301"}}""");
        var (spec, problem) = ExportSpec.Parse(ok.RootElement);
        Assert.Null(problem);
        Assert.Equal("3f2504e0-4f89-41d3-9a0c-0305e82c3301", spec!.Filters["agreementId"]);

        using var bad = JsonDocument.Parse("""{"dashboard":"partnerships","widget":"commitments","filters":{"agreementId":"42"}}""");
        Assert.NotNull(ExportSpec.Parse(bad.RootElement).Problem);
    }
}
