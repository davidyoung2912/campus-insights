using CampusInsights.Api.Domain;
using CampusInsights.Api.Services.Ai;
using Xunit;

namespace CampusInsights.Api.Tests;

public class WinstonPartnerTests
{
    [Fact]
    public void Plan_my_day_reads_what_is_waiting_the_actions_and_the_exceptions() =>
        Assert.Equal([AiToolNames.WaitingOn, AiToolNames.WorkQueue, AiToolNames.ExceptionSummary], OfflineAiModel.Plan("Plan my day").Select(p => p.Tool));

    [Fact]
    public void Rehearsing_points_to_the_season()
    {
        var (tool, args) = Assert.Single(OfflineAiModel.Plan("Can I rehearse this decision?"));
        Assert.Equal(AiToolNames.HowDoI, tool);
        Assert.Equal("season", args["page"]);
    }
}
