using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

public class AppToolTests
{
    [Fact]
    public void Every_listed_app_tool_can_be_run_and_needs_nothing_but_typed_values()
    {
        // The Living, Family and Leasing tools read their own pages, so they are run over the pipeline in LivingToolTests, TeamToolTests, FamilyToolTests and LeasingToolTests.
        foreach (var tool in AppToolAudiences.All.Where(a => a is not (AppToolAudiences.Living or AppToolAudiences.Household or AppToolAudiences.LivingTeam or AppToolAudiences.Family)).SelectMany(AppToolCatalog.For).Where(t => !t.Code.StartsWith("lease-", StringComparison.Ordinal)))
        {
            Assert.Empty(tool.Permissions);
            Assert.Equal(0, tool.MinProperties);
            Assert.NotNull(AppToolRunner.Run(tool.Code, new Dictionary<string, decimal>()));
        }
    }

    [Fact]
    public void An_audience_reaches_only_its_own_list()
    {
        Assert.NotNull(AppToolCatalog.Find(AppToolAudiences.LeasingVisitor, "monthly-cost"));
        Assert.Null(AppToolCatalog.Find(AppToolAudiences.Crew, "monthly-cost"));
        Assert.Null(AppToolCatalog.Find(AppToolAudiences.Leasing, "pace-target"));
    }
}
