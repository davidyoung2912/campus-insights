namespace CampusInsights.Api.Data;

// Fees and price disclosure (E17): the fee schedule, the listing checks made by the as-of date and the disclosure rule of each property's region.

public sealed class PropertyFeeRow
{
    public string FeeCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string FeeTypeCode { get; set; } = "";
    public decimal MonthlyAmount { get; set; }
    public bool IsMandatory { get; set; }
    public DateOnly? ApprovedDate { get; set; }
    public decimal YearIncome { get; set; }
    public int BilledCount { get; set; }
    public int WaivedCount { get; set; }
    public decimal WaivedAmount { get; set; }
}

public sealed class ListingCheckRow
{
    public string CheckCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string ChannelCode { get; set; } = "";
    public DateOnly CheckedDate { get; set; }
    public decimal AdvertisedRent { get; set; }
    public int MandatoryShown { get; set; }
}

public sealed class DisclosureRuleRow
{
    public string PropertyCode { get; set; } = "";
    public string RequirementCode { get; set; } = "";
    public DateOnly EffectiveDate { get; set; }
}

public sealed record FeeFacts(IReadOnlyList<PropertyFeeRow> Fees, IReadOnlyList<ListingCheckRow> Checks, IReadOnlyList<DisclosureRuleRow> Rules);

public sealed partial class DapperReviewStore
{
    public async Task<FeeFacts> FeeAsync(ReviewScope scope, CancellationToken ct)
    {
        var fees = await Query<PropertyFeeRow>(Scoped + """
            SELECT f.FeeCode, sp.PropertyCode, f.FeeTypeCode, f.MonthlyAmount, f.IsMandatory, CASE WHEN f.ApprovedDate <= @AsOf THEN f.ApprovedDate END AS ApprovedDate,
                   f.YearIncome, f.BilledCount, f.WaivedCount, f.WaivedAmount
            FROM dw.FactFee f JOIN sp ON sp.PropertyKey = f.PropertyKey
            """, Args(scope), ct);
        var checks = await Query<ListingCheckRow>(Scoped + """
            SELECT c.CheckCode, sp.PropertyCode, c.ChannelCode, c.CheckedDate, c.AdvertisedRent, c.MandatoryShown
            FROM dw.FactListingCheck c JOIN sp ON sp.PropertyKey = c.PropertyKey
            WHERE c.CheckedDate <= @AsOf AND c.CheckedDate > @TwoYearsAgo
            """, Args(scope), ct);
        var rules = await Query<DisclosureRuleRow>(Scoped + """
            SELECT sp.PropertyCode, r.RequirementCode, r.EffectiveDate
            FROM dw.FactDisclosureRule r JOIN dw.DimProperty p ON p.RegionKey = r.RegionKey JOIN sp ON sp.PropertyKey = p.PropertyKey
            """, Args(scope), ct);
        return new FeeFacts(fees, checks, rules);
    }
}
