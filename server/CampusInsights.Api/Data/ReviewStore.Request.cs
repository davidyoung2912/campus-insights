namespace CampusInsights.Api.Data;

// Resident requests (E18): a year of requests opened by the as-of date. A reply or close after the as-of date has not happened yet.

public sealed class ServiceRequestRow
{
    public string RequestCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string TopicCode { get; set; } = "";
    public string ChannelCode { get; set; } = "";
    public DateTime OpenedAtUtc { get; set; }
    public DateTime? FirstReplyAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public string? OutcomeCode { get; set; }
}

public sealed record RequestFacts(IReadOnlyList<ServiceRequestRow> Requests);

public sealed partial class DapperReviewStore
{
    public async Task<RequestFacts> RequestAsync(ReviewScope scope, CancellationToken ct) =>
        new(await Query<ServiceRequestRow>(Scoped + """
            SELECT r.RequestCode, sp.PropertyCode, r.TopicCode, r.ChannelCode, r.OpenedAtUtc,
                   CASE WHEN r.FirstReplyAtUtc < DATEADD(DAY, 1, CAST(@AsOf AS DATETIME2)) THEN r.FirstReplyAtUtc END AS FirstReplyAtUtc,
                   CASE WHEN r.ClosedAtUtc < DATEADD(DAY, 1, CAST(@AsOf AS DATETIME2)) THEN r.ClosedAtUtc END AS ClosedAtUtc,
                   CASE WHEN r.ClosedAtUtc < DATEADD(DAY, 1, CAST(@AsOf AS DATETIME2)) THEN r.OutcomeCode END AS OutcomeCode
            FROM dw.FactServiceRequest r JOIN sp ON sp.PropertyKey = r.PropertyKey
            WHERE r.OpenedAtUtc < DATEADD(DAY, 1, CAST(@AsOf AS DATETIME2)) AND r.OpenedAtUtc >= DATEADD(YEAR, -1, CAST(@AsOf AS DATETIME2))
            """, Args(scope), ct));
}
