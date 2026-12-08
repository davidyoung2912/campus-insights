using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>The Home widget library (Phase 26 H4).</summary>
public class WidgetCatalogTests
{
    [Fact]
    public void Codes_are_unique_and_every_configured_home_widget_is_in_the_library()
    {
        Assert.Equal(WidgetCatalog.All.Count, WidgetCatalog.All.Select(w => w.Code).Distinct(StringComparer.Ordinal).Count());
        var codes = WidgetCatalog.All.Select(w => w.Code).ToHashSet(StringComparer.Ordinal);
        foreach (var role in new[] { "EXECUTIVE", "COO", "FINANCE", "ASSET_MANAGER", "FACILITIES", "MARKETING", "PROCUREMENT", "DEVELOPMENT", "UNIVERSITY_PARTNERSHIP", "INVESTOR_REPORTING",
            "LEGAL_RISK", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "LEASING_MANAGER", "ANALYST", "DATA_ADMIN" })
        {
            var config = WorkspaceCatalog.For(role);
            Assert.All(config.Widgets, key => Assert.Contains($"{config.HomeDashboard}:{key}", codes));
        }
    }

    [Fact]
    public void A_person_is_offered_only_what_their_permissions_open()
    {
        var finance = WidgetCatalog.For(new HashSet<string> { PermissionCodes.PortfolioRead, PermissionCodes.FinanceRead });
        Assert.Contains(finance, w => w.Page == "finance");
        Assert.DoesNotContain(finance, w => w.Page is "leasing" or "legal" or "platform" or "development");
        Assert.DoesNotContain(WidgetCatalog.For(new HashSet<string> { PermissionCodes.AdminData }), w => w.Key == "platform-access");
        Assert.Empty(WidgetCatalog.For(new HashSet<string>()));
    }
}
