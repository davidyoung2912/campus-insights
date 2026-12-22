namespace CampusInsights.Api.Data;

// Market and demand: what the review reads.

public sealed class EnrolmentRow
{
    public string CampusName { get; set; } = "";
    public int FallYear { get; set; }
    public int Enrolment { get; set; }
    public int MarketBeds { get; set; }
}

public sealed class SupplyRow
{
    public string PipelineCode { get; set; } = "";
    public string CampusName { get; set; } = "";
    public string SupplyName { get; set; } = "";
    public int Beds { get; set; }
    public int DeliveryYear { get; set; }
    public string StageCode { get; set; } = "";
    public decimal DistanceKm { get; set; }
    public DateOnly SourceDate { get; set; }
    public string ConfidenceCode { get; set; } = "";
}

/// <summary>One property's listed rent for the coming year against the current one, and the surveyed market around it now and a year ago. Averages over floor plans.</summary>
public sealed class RentGrowthRow
{
    public string PropertyCode { get; set; } = "";
    public decimal? NextRate { get; set; }
    public decimal? CurrentRate { get; set; }
    public decimal? MarketNow { get; set; }
    public decimal? MarketThen { get; set; }
}

public sealed record MarketFacts(IReadOnlyList<EnrolmentRow> Enrolment, IReadOnlyList<SupplyRow> Supply, IReadOnlyList<RentGrowthRow> Rents);

public sealed partial class DapperReviewStore
{
    public async Task<MarketFacts> MarketAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var enrolment = await Query<EnrolmentRow>(Scoped + """
            SELECT c.CampusName, e.FallYear, e.Enrolment, e.MarketBeds FROM dw.FactCampusEnrolment e JOIN dw.DimCampus c ON c.CampusKey = e.CampusKey
            WHERE e.SourceDate <= @AsOf AND e.CampusKey IN(SELECT sp.PrimaryCampusKey FROM sp)
            """, args, ct);
        var supply = await Query<SupplyRow>(Scoped + """
            SELECT s.PipelineCode, c.CampusName, s.SupplyName, s.Beds, s.DeliveryYear, s.StageCode, s.DistanceKm, s.SourceDate, s.ConfidenceCode
            FROM dw.FactSupplyPipeline s JOIN dw.DimCampus c ON c.CampusKey = s.CampusKey
            WHERE s.SourceDate <= @AsOf AND s.CampusKey IN(SELECT sp.PrimaryCampusKey FROM sp)
            """, args, ct);
        var rents = await Query<RentGrowthRow>(Scoped + """
            SELECT sp.PropertyCode,
                   (SELECT AVG(r.MonthlyRatePerBed) FROM dw.FactRateCard r JOIN dw.DimAcademicYear y ON y.AcademicYearKey = r.AcademicYearKey
                    WHERE r.PropertyKey = sp.PropertyKey AND y.StartDate > @AsOf AND y.StartDate <= DATEADD(YEAR, 1, @AsOf)) AS NextRate,
                   (SELECT AVG(r.MonthlyRatePerBed) FROM dw.FactRateCard r JOIN dw.DimAcademicYear y ON y.AcademicYearKey = r.AcademicYearKey
                    WHERE r.PropertyKey = sp.PropertyKey AND y.StartDate <= @AsOf AND y.StartDate > DATEADD(YEAR, -1, @AsOf)) AS CurrentRate,
                   (SELECT AVG(k.MonthlyRatePerBed) FROM dw.FactMarketComp k WHERE k.PropertyKey = sp.PropertyKey
                    AND k.SurveyedDate = (SELECT MAX(z.SurveyedDate) FROM dw.FactMarketComp z WHERE z.PropertyKey = sp.PropertyKey AND z.SurveyedDate <= @AsOf)) AS MarketNow,
                   (SELECT AVG(k.MonthlyRatePerBed) FROM dw.FactMarketComp k WHERE k.PropertyKey = sp.PropertyKey
                    AND k.SurveyedDate = (SELECT MAX(z.SurveyedDate) FROM dw.FactMarketComp z WHERE z.PropertyKey = sp.PropertyKey AND z.SurveyedDate <= DATEADD(YEAR, -1, @AsOf))) AS MarketThen
            FROM sp
            """, args, ct);
        return new MarketFacts(enrolment, supply, rents);
    }
}
