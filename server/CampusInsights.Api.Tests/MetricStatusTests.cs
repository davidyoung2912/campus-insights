using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The status model of docs/kpi-fixtures.md section 4.</summary>
public class MetricStatusTests
{
    private static MetricStatus Resolve(string certification = MetricRegistry.SyntheticCertified, string? dataset = DataStatuses.Current, int scope = 5, int data = 5, int stale = 0, bool synthetic = true)
        => MetricStatusResolver.Resolve(new MetricStatusInput(certification, dataset, scope, data, stale, synthetic));

    [Fact]
    public void Healthy_certified_synthetic_data_is_synthetic_which_the_contract_reports_as_current_freshness()
    {
        Assert.Equal(MetricStatus.Synthetic, Resolve());
        Assert.Equal(DataStatuses.Current, MetricStatusResolver.ToDataStatus(MetricStatus.Synthetic)); // AnalyticEnvelope turns this into ILLUSTRATIVE
    }

    [Fact]
    public void Healthy_certified_real_data_would_be_current() => Assert.Equal(MetricStatus.Current, Resolve(synthetic: false));

    [Fact]
    public void Four_of_five_properties_with_data_is_partial() => Assert.Equal(MetricStatus.Partial, Resolve(data: 4));

    [Fact]
    public void Dataset_marked_partial_is_partial() => Assert.Equal(MetricStatus.Partial, Resolve(dataset: DataStatuses.Partial));

    [Fact]
    public void Stale_dataset_or_stale_property_data_is_stale()
    {
        Assert.Equal(MetricStatus.Stale, Resolve(dataset: DataStatuses.Stale));
        Assert.Equal(MetricStatus.Stale, Resolve(stale: 1));
    }

    [Fact]
    public void Uncertified_definition_or_dataset_is_provisional()
    {
        Assert.Equal(MetricStatus.Provisional, Resolve(certification: MetricRegistry.Illustrative));
        Assert.Equal(MetricStatus.Provisional, Resolve(dataset: DataStatuses.Uncertified));
    }

    [Fact]
    public void No_refresh_unavailable_dataset_or_no_property_with_data_is_failed()
    {
        Assert.Equal(MetricStatus.Failed, Resolve(dataset: null));
        Assert.Equal(MetricStatus.Failed, Resolve(dataset: DataStatuses.Unavailable));
        Assert.Equal(MetricStatus.Failed, Resolve(data: 0));
    }

    [Fact]
    public void Worse_conditions_win_over_milder_ones()
    {
        Assert.Equal(MetricStatus.Failed, Resolve(dataset: DataStatuses.Stale, data: 0));
        Assert.Equal(MetricStatus.Stale, Resolve(data: 4, stale: 1));
        Assert.Equal(MetricStatus.Partial, Resolve(certification: MetricRegistry.Illustrative, data: 4));
    }

    [Fact]
    public void Nothing_in_scope_is_not_failed_for_lack_of_data()
        => Assert.Equal(MetricStatus.Synthetic, Resolve(scope: 0, data: 0));

    [Theory]
    [InlineData(MetricStatus.Provisional, DataStatuses.Uncertified)]
    [InlineData(MetricStatus.Partial, DataStatuses.Partial)]
    [InlineData(MetricStatus.Stale, DataStatuses.Stale)]
    [InlineData(MetricStatus.Failed, DataStatuses.Unavailable)]
    public void Each_status_maps_to_one_contract_data_status(MetricStatus status, string expected)
        => Assert.Equal(expected, MetricStatusResolver.ToDataStatus(status));

    [Fact]
    public void A_result_with_no_value_is_always_unavailable()
    {
        foreach (var s in Enum.GetValues<MetricStatus>())
            Assert.Equal(DataStatuses.Unavailable, MetricStatusResolver.ToDataStatus(s, hasValue: false));
    }
}
