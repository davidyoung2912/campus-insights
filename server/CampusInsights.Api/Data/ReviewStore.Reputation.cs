namespace CampusInsights.Api.Data;

// Reputation (E20): reviews posted by the as-of date and, for conversion, the campaigns that had started by then.

public sealed class PublicReviewRow
{
    public string ReviewCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string ChannelCode { get; set; } = "";
    public DateOnly PostedDate { get; set; }
    public int Stars { get; set; }
    public string ThemeCode { get; set; } = "";
    public DateOnly? RespondedDate { get; set; }
}

public sealed class ConversionRow
{
    public string PropertyCode { get; set; } = "";
    public int Leads { get; set; }
    public int Leases { get; set; }
}

public sealed record ReputationFacts(IReadOnlyList<PublicReviewRow> Reviews, IReadOnlyList<ConversionRow> Conversion);

public sealed partial class DapperReviewStore
{
    public async Task<ReputationFacts> ReputationAsync(ReviewScope scope, CancellationToken ct)
    {
        var reviews = await Query<PublicReviewRow>(Scoped + """
            SELECT r.ReviewCode, sp.PropertyCode, r.ChannelCode, r.PostedDate, r.Stars, r.ThemeCode, CASE WHEN r.RespondedDate <= @AsOf THEN r.RespondedDate END AS RespondedDate
            FROM dw.FactPublicReview r JOIN sp ON sp.PropertyKey = r.PropertyKey
            WHERE r.PostedDate <= @AsOf AND r.PostedDate > @TwoYearsAgo
            """, Args(scope), ct);
        var conversion = await Query<ConversionRow>(Scoped + """
            SELECT sp.PropertyCode, SUM(c.Leads) AS Leads, SUM(c.Leases) AS Leases
            FROM dw.FactCampaign c JOIN sp ON sp.PropertyKey = c.PropertyKey
            WHERE c.StartDate <= @AsOf AND c.StartDate > @TwoYearsAgo
            GROUP BY sp.PropertyCode
            """, Args(scope), ct);
        return new ReputationFacts(reviews, conversion);
    }
}
