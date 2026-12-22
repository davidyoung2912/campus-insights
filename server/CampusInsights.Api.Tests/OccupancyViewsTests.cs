using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The further occupancy views (industry expansion V1).</summary>
public class OccupancyViewsTests
{
    [Fact]
    public void Too_few_properties_draw_no_vacancy_chart() => Assert.Null(OccupancyCharts.VacancyByProperty(null, []));

    [Fact]
    public void No_renewal_answer_draws_no_tiles() => Assert.Null(OccupancyCharts.RenewalTiles(null));
}
