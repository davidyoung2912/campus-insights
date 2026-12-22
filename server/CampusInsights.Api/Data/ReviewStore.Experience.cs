namespace CampusInsights.Api.Data;

// Campaigns and residents: what the review reads.

public sealed class CampaignRow
{
    public string CampaignCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string ChannelCode { get; set; } = "";
    public decimal Budget { get; set; }
    public decimal Spend { get; set; }
    public int Impressions { get; set; }
    public int Clicks { get; set; }
    public int Leads { get; set; }
    public int Tours { get; set; }
    public int Applications { get; set; }
    public int Leases { get; set; }
}

public sealed class SurveyRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public int ResponseCount { get; set; }
    public int ScoreSum { get; set; }
    public int ServiceRatingCount { get; set; }
    public int ServiceRatingSum { get; set; }
}

public sealed class MoveOutRow
{
    public string ReasonCode { get; set; } = "";
    public int MoveOuts { get; set; }
}

public sealed class CampaignMonthRow
{
    public DateOnly MonthStartDate { get; set; }
    public decimal Spend { get; set; }
    public int Leases { get; set; }
}

public sealed class CampaignEventRow
{
    public string EventCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateOnly EventDate { get; set; }
    public string EventTypeCode { get; set; } = "";
    public int Attendees { get; set; }
    public int Leads { get; set; }
}

/// <summary>Beds offered a renewal and beds signed, over cohorts old enough to judge.</summary>
public sealed class RenewalBedsRow
{
    public string PropertyCode { get; set; } = "";
    public int EligibleBeds { get; set; }
    public int RenewedBeds { get; set; }
}

public sealed record ExperienceFacts(IReadOnlyList<CampaignRow> Campaigns, IReadOnlyList<SurveyRow> Surveys, IReadOnlyList<MoveOutRow> MoveOuts,
    IReadOnlyList<CampaignMonthRow> Months, IReadOnlyList<CampaignEventRow> Events, IReadOnlyList<RenewalBedsRow> Renewals);

public sealed partial class DapperReviewStore
{
    public async Task<ExperienceFacts> ExperienceAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var campaigns = await Query<CampaignRow>(Scoped + """
            SELECT c.CampaignCode, sp.PropertyCode, c.ChannelCode, c.Budget, c.Spend, c.Impressions, c.Clicks, c.Leads, c.Tours, c.Applications, c.Leases
            FROM dw.FactCampaign c JOIN sp ON sp.PropertyKey = c.PropertyKey WHERE c.StartDate <= @AsOf AND c.EndDate >= @AsOf
            """, args, ct);
        var surveys = await Query<SurveyRow>(Scoped + """
            SELECT sp.PropertyCode, s.MonthStartDate, s.ResponseCount, s.ScoreSum, s.ServiceRatingCount, s.ServiceRatingSum
            FROM dw.FactResidentSurvey s JOIN sp ON sp.PropertyKey = s.PropertyKey WHERE s.MonthStartDate >= @YearAgo AND s.MonthStartDate < @AsOf
            """, args, ct);
        var moveOuts = await Query<MoveOutRow>(Scoped + """
            SELECT m.ReasonCode, SUM(m.MoveOuts) AS MoveOuts FROM dw.FactMoveOutReason m JOIN sp ON sp.PropertyKey = m.PropertyKey
            WHERE m.MonthStartDate >= @YearAgo AND m.MonthStartDate < @AsOf GROUP BY m.ReasonCode
            """, args, ct);
        var months = await Query<CampaignMonthRow>(Scoped + """
            SELECT m.MonthStartDate, SUM(m.Spend) AS Spend, SUM(m.Leases) AS Leases
            FROM dw.FactCampaignMonth m JOIN dw.FactCampaign c ON c.CampaignKey = m.CampaignKey JOIN sp ON sp.PropertyKey = c.PropertyKey
            WHERE m.MonthStartDate < @AsOf GROUP BY m.MonthStartDate
            """, args, ct);
        var events = await Query<CampaignEventRow>(Scoped + """
            SELECT e.EventCode, sp.PropertyCode, e.EventDate, e.EventTypeCode, e.Attendees, e.Leads
            FROM dw.FactCampaignEvent e JOIN sp ON sp.PropertyKey = e.PropertyKey WHERE e.EventDate <= @AsOf AND e.EventDate >= @YearAgo
            """, args, ct);
        var renewals = await Query<RenewalBedsRow>(Scoped + $"""
            SELECT sp.PropertyCode, SUM(r.EligibleBeds) AS EligibleBeds, SUM(r.ExecutedRenewalBeds) AS RenewedBeds
            FROM sem.fnRenewalCohorts(@AsOf, {CampusInsights.Api.Metrics.RenewalParameters.MaturityDays}) r JOIN sp ON sp.PropertyKey = r.PropertyKey
            WHERE r.IsMature = 1 GROUP BY sp.PropertyCode
            """, args, ct);
        return new ExperienceFacts(campaigns, surveys, moveOuts, months, events, renewals);
    }
}
