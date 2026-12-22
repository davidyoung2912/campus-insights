namespace CampusInsights.Api.Data;

// Accommodation requests (E22): those received by the as-of date, with only what had happened by then. Restricted by its own permission.

public sealed class AccommodationRow
{
    public string RequestCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string TypeCode { get; set; } = "";
    public DateOnly ReceivedDate { get; set; }
    public DateOnly? AcknowledgedDate { get; set; }
    public DateOnly? DecidedDate { get; set; }
    public string? OutcomeCode { get; set; }
    public DateOnly? DoneDate { get; set; }
    public DateOnly? MoveInDate { get; set; }
}

public sealed record AccommodationFacts(IReadOnlyList<AccommodationRow> Requests);

public sealed partial class DapperReviewStore
{
    public async Task<AccommodationFacts> AccommodationAsync(ReviewScope scope, CancellationToken ct) =>
        new(await Query<AccommodationRow>(Scoped + """
            SELECT a.RequestCode, sp.PropertyCode, a.TypeCode, a.ReceivedDate, CASE WHEN a.AcknowledgedDate <= @AsOf THEN a.AcknowledgedDate END AS AcknowledgedDate,
                   CASE WHEN a.DecidedDate <= @AsOf THEN a.DecidedDate END AS DecidedDate, CASE WHEN a.DecidedDate <= @AsOf THEN a.OutcomeCode END AS OutcomeCode,
                   CASE WHEN a.DoneDate <= @AsOf THEN a.DoneDate END AS DoneDate, a.MoveInDate
            FROM dw.FactAccommodation a JOIN sp ON sp.PropertyKey = a.PropertyKey
            WHERE a.ReceivedDate <= @AsOf AND a.ReceivedDate > @TwoYearsAgo
            """, Args(scope), ct));
}
