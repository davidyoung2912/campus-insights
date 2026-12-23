namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the marketing measures (untuned; docs/kpi-fixtures.md section 14).</summary>
public static class MarketingParameters
{
    public const int DefaultPeriodDays = 90;
    public const int MaxPeriodDays = 1100;

    /// <summary>The attribution rule, printed with every marketing answer.</summary>
    public const string AttributionBasis =
        "First-source attribution: a prospect belongs to the lead source it was first recorded with, and its applications and executed leases follow it. Spend is dated by spend date, " +
        "prospects by first inquiry date, applications by created date. The cohorts are not lagged against spend, and recent applications have had little time to become leases.";
}

public sealed record MarketingProperty(Guid PropertyId, string PropertyCode, string PropertyName);

/// <summary>One property and lead source: spend in the period and the outcomes attributed to the source.</summary>
public sealed record ChannelRow(Guid PropertyId, string LeadSourceCode, string LeadSourceName, string ChannelGroupCode, string CurrencyCode, decimal Spend, int Prospects, int InquiryEvents,
    int Applications, int Leases);

public sealed record MarketingFacts(IReadOnlyList<MarketingProperty> Properties, IReadOnlyList<ChannelRow> Rows)
{
    public IReadOnlyList<CampaignRun> Campaigns { get; init; } = [];
}

/// <summary>A campaign and the dates it runs, from <c>dw.FactCampaign</c>.</summary>
public sealed record CampaignRun(string CampaignCode, string PropertyName, string ChannelCode, DateOnly StartDate, DateOnly EndDate);

public sealed record MarketingMetricSet(MetricValue Spend, MetricValue CostPerLead, MetricValue CostPerApplication, MetricValue CostPerExecutedLease, MetricValue LeadToLease,
    int Prospects, int InquiryEvents, int Applications, int Leases);

/// <summary>One channel (lead source) over every in-scope property.</summary>
public sealed record ChannelResult(string LeadSourceCode, string LeadSourceName, string ChannelGroupCode, MarketingMetricSet Metrics);

/// <summary>Marketing arithmetic, pure. Every ratio is a ratio of sums; a ratio of nothing (no prospects, no leases, no spend) is UNAVAILABLE, never 0.</summary>
public static class MarketingCalculator
{
    public static MarketingMetricSet Metrics(IReadOnlyCollection<ChannelRow> rows)
    {
        var spend = rows.Sum(r => r.Spend);
        var prospects = rows.Sum(r => r.Prospects);
        var applications = rows.Sum(r => r.Applications);
        var leases = rows.Sum(r => r.Leases);
        // No spend rows at all is no data (unknown); spend of exactly 0 with rows is a true 0.
        var spendValue = rows.Any(r => r.Spend != 0m) ? MetricValue.Count(MetricRegistry.MarketingSpend, spend) : MetricValue.Unavailable(MetricRegistry.MarketingSpend, UnavailableReason.NoData);
        // A cost per outcome with no spend is not a cost of 0: it has no value.
        MetricValue Cost(string code, int count) => spend == 0m ? MetricValue.Unavailable(code, UnavailableReason.NoData) : MetricValue.Ratio(code, spend, count);
        return new MarketingMetricSet(spendValue, Cost(MetricRegistry.CostPerLead, prospects), Cost(MetricRegistry.CostPerApplication, applications), Cost(MetricRegistry.CostPerExecutedLease, leases),
            MetricValue.Ratio(MetricRegistry.ChannelLeadToLease, leases, prospects), prospects, rows.Sum(r => r.InquiryEvents), applications, leases);
    }

    /// <summary>One result per lead source with any spend or outcome, biggest spend first (ties by code, so the order is stable).</summary>
    public static IReadOnlyList<ChannelResult> Channels(IEnumerable<ChannelRow> rows) =>
        rows.GroupBy(r => (r.LeadSourceCode, r.LeadSourceName, r.ChannelGroupCode))
            .Select(g => new ChannelResult(g.Key.LeadSourceCode, g.Key.LeadSourceName, g.Key.ChannelGroupCode, Metrics(g.ToList())))
            .Where(c => c.Metrics.Spend.HasValue || c.Metrics.Prospects > 0)
            .OrderByDescending(c => c.Metrics.Spend.Value ?? 0m).ThenBy(c => c.LeadSourceCode, StringComparer.Ordinal).ToList();
}
