using CampusInsights.Api.Contracts;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The platform briefing (Phase 26 H3): pure arrangement of data health and access review.</summary>
public class PlatformDashboardTests
{
    private static readonly DateOnly AsOf = new(2026, 12, 7);

    private static DatasetRefreshData Dataset(string code, string status) =>
        new(code, "SRC", "Source", status, new DateTime(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc), null, 10, "1", null, null, "");

    private static DataHealthData Health(params DatasetRefreshData[] datasets) => new("CURRENT", false, [], 3, 0, datasets, [], null, "Synthetic.");

    [Fact]
    public void Datasets_needing_attention_come_first_and_no_row_carries_an_id()
    {
        var data = PlatformDashboardBuilder.Build(Health(Dataset("A", "CURRENT"), Dataset("B", "STALE")), null, null, new ScopeContext(), AsOf);

        var table = data.Widgets.Single(w => w.Key == "platform-datasets").Table!;
        Assert.Equal("B", table.Rows[0]["dataset"]);
        Assert.DoesNotContain(table.Rows.SelectMany(r => r.Keys), k => k.EndsWith("Id", StringComparison.Ordinal));
        Assert.Empty(data.Kpis);
        Assert.StartsWith("1 of 2 datasets needs attention.", data.Widgets.Single(w => w.Key == "platform-basis").Text);
    }

    [Fact]
    public void The_access_table_is_left_out_without_a_review_and_lists_only_flagged_grants_with_one()
    {
        Assert.DoesNotContain(PlatformDashboardBuilder.Build(Health(), null, null, new ScopeContext(), AsOf).Widgets, w => w.Key == "platform-access");

        AccessReviewItem Grant(string name, params string[] flags) => new(Guid.NewGuid(), Guid.NewGuid(), name, "EMPLOYEE", "REGION", Guid.NewGuid(), "East", "ALLOW",
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), null, "seed", null, null, null, flags, true);
        var review = new AccessReviewData([Grant("Flagged", "REVIEW_OVERDUE"), Grant("Quiet")], 1, 90, 60);
        var table = PlatformDashboardBuilder.Build(Health(), review, 0, new ScopeContext(), AsOf).Widgets.Single(w => w.Key == "platform-access").Table!;

        Assert.Equal("Flagged", Assert.Single(table.Rows)["person"]);
        Assert.Equal("review overdue", table.Rows[0]["why"]);
    }
}
