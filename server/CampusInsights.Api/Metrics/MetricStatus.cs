using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// The status of a metric result (docs/02 section 1, plan Phase 3). It describes the data behind the number, in this order of severity:
/// FAILED, STALE, PARTIAL, PROVISIONAL, SYNTHETIC, CURRENT. Every source in this product is synthetic, so a healthy, certified result is SYNTHETIC, which the
/// response envelope reports as ILLUSTRATIVE.
/// </summary>
public enum MetricStatus
{
    Current,
    Provisional,
    Partial,
    Stale,
    Failed,
    Synthetic,
}

/// <summary>What the data behind one metric result looks like. Built by a service from the dataset refresh record and the rows it read.</summary>
/// <param name="Certification">The definition's certification code from the registry.</param>
/// <param name="DatasetStatus">ref.DataStatus code of the dataset refresh, or null when no refresh has been recorded.</param>
/// <param name="PropertiesInScope">Properties the caller may see that the measure applies to.</param>
/// <param name="PropertiesWithData">Of those, the properties that have source rows on or before the as-of date.</param>
/// <param name="StaleProperties">Of those, the properties whose latest source row is older than <see cref="MetricStatusResolver.MaxSnapshotAgeDays"/>.</param>
public sealed record MetricStatusInput(string Certification, string? DatasetStatus, int PropertiesInScope, int PropertiesWithData, int StaleProperties, bool IsSynthetic = true);

public static class MetricStatusResolver
{
    /// <summary>Untuned starting value: a monthly snapshot older than this many days before the as-of date is stale (a month plus a few days of load lag). See docs/kpi-fixtures.md.</summary>
    public const int MaxSnapshotAgeDays = 35;

    public static MetricStatus Resolve(MetricStatusInput i)
    {
        // The dataset refresh itself failed, or never ran, or there is nothing in scope with data: the number cannot be trusted at all.
        if (i.DatasetStatus is null or DataStatuses.Unavailable) return MetricStatus.Failed;
        if (i.PropertiesInScope > 0 && i.PropertiesWithData == 0) return MetricStatus.Failed;
        if (i.DatasetStatus == DataStatuses.Stale || i.StaleProperties > 0) return MetricStatus.Stale;
        if (i.DatasetStatus == DataStatuses.Partial || i.PropertiesWithData < i.PropertiesInScope) return MetricStatus.Partial;
        if (i.DatasetStatus == DataStatuses.Uncertified || !MetricRegistry.IsCertified(i.Certification)) return MetricStatus.Provisional;
        return i.IsSynthetic ? MetricStatus.Synthetic : MetricStatus.Current;
    }

    /// <summary>
    /// The contract's <c>dataStatus</c> for a status. A result with no value is always UNAVAILABLE (unknown is not zero), whatever the status.
    /// SYNTHETIC maps to CURRENT freshness, which <see cref="AnalyticEnvelope"/> then reports as ILLUSTRATIVE.
    /// </summary>
    public static string ToDataStatus(MetricStatus status, bool hasValue = true)
    {
        if (!hasValue) return DataStatuses.Unavailable;
        return status switch
        {
            MetricStatus.Current or MetricStatus.Synthetic => DataStatuses.Current,
            MetricStatus.Provisional => DataStatuses.Uncertified,
            MetricStatus.Partial => DataStatuses.Partial,
            MetricStatus.Stale => DataStatuses.Stale,
            _ => DataStatuses.Unavailable,
        };
    }
}
