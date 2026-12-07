using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Contracts;

/// <summary>The data-status values of the contract. ILLUSTRATIVE is how analytic responses over the synthetic data say so.</summary>
public static class DataStatuses
{
    public const string Current = "CURRENT";
    public const string Stale = "STALE";
    public const string Partial = "PARTIAL";
    public const string Uncertified = "UNCERTIFIED";
    public const string Unavailable = "UNAVAILABLE";
    public const string Illustrative = "ILLUSTRATIVE";
}

public sealed record DataFreshness(string Status, DateTime? LastSuccessfulRefreshUtc = null, DateTime? SourceAsOfUtc = null, DateTime? ExpectedRefreshUtc = null, int? StaleAfterSeconds = null, string[]? AffectedDatasets = null, string? Message = null);

/// <summary>Display-safe scope description; public GUIDs and names only, never internal keys.</summary>
public sealed record ScopeContext(Guid? PortfolioId = null, Guid[]? RegionIds = null, Guid[]? PropertyIds = null, Guid[]? MarketIds = null, Guid[]? CampusIds = null,
    Guid[]? OwnershipVehicleIds = null, string? PropertyName = null, string? RegionName = null);

public sealed record ResponseMeta(Guid RequestId, DateTime GeneratedAtUtc, string DataStatus, DataFreshness Freshness, Guid CorrelationId,
    DateTime? AsOfUtc = null, ScopeContext? Scope = null, string? MetricDefinitionVersion = null, string[]? Warnings = null, int? ProcessingMs = null);

public sealed record ApiEnvelope<T>(T Data, ResponseMeta Meta);

public sealed record PageInfo(int PageSize, bool HasMore, string? NextCursor = null, long? TotalCount = null);

public sealed record PagedData<T>(IReadOnlyList<T> Items, PageInfo Page);

public static class Envelope
{
    /// <summary>Wraps a non-analytic response (identity, reference lists). Analytic endpoints build their own meta with the real as-of and freshness.</summary>
    public static ApiEnvelope<T> Of<T>(HttpContext http, IClock clock, T data, string dataStatus = DataStatuses.Current, DateTime? asOfUtc = null, ScopeContext? scope = null)
        => new(data, new ResponseMeta(Guid.NewGuid(), clock.UtcNow, dataStatus, new DataFreshness(dataStatus == DataStatuses.Illustrative ? DataStatuses.Current : dataStatus),
            Correlation.Of(http), asOfUtc, scope));
}

public static class AnalyticEnvelope
{
    /// <summary>
    /// For responses that report business data with real freshness. The data here is synthetic, so a refresh that is CURRENT is reported as ILLUSTRATIVE in
    /// <c>dataStatus</c> (the UI shows its persistent "illustrative demo data" label from this); any other status is passed through unchanged.
    /// </summary>
    public static ApiEnvelope<T> Of<T>(HttpContext http, IClock clock, T data, DataFreshness freshness, DateTime? asOfUtc = null, ScopeContext? scope = null, string? metricDefinitionVersion = null,
        string[]? warnings = null)
        => new(data, new ResponseMeta(Guid.NewGuid(), clock.UtcNow, freshness.Status == DataStatuses.Current ? DataStatuses.Illustrative : freshness.Status, freshness,
            Correlation.Of(http), asOfUtc, scope, metricDefinitionVersion, warnings is { Length: > 0 } ? warnings : null));
}
