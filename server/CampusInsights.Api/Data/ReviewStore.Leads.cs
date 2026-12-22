namespace CampusInsights.Api.Data;

// Lead desk (E25): what the review reads. Prospects who inquired in the thirteen weeks up to the as-of date.

/// <summary>One week's inquiries at one property, and how far they have got by the as-of date.</summary>
public sealed class LeadCohortRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly WeekStart { get; set; }
    public int Inquired { get; set; }
    public int Replied { get; set; }
    public int Applied { get; set; }
    public int Signed { get; set; }
    public int Attempts { get; set; }
}

public sealed class LeadReplyRow
{
    public string PropertyCode { get; set; } = "";
    public int ReplyHours { get; set; }
    public int Leads { get; set; }
}

/// <summary><c>Weekday</c> is 0 for Monday.</summary>
public sealed class LeadHourRow
{
    public int Weekday { get; set; }
    public int Hour { get; set; }
    public int Leads { get; set; }
}

public sealed class LeadLossRow
{
    public string ReasonCode { get; set; } = "";
    public int Leads { get; set; }
}

/// <summary>A lead nobody has replied to. A code only.</summary>
public sealed class WaitingLeadRow
{
    public string ProspectCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateOnly InquiryDate { get; set; }
    public string SourceName { get; set; } = "";
}

public sealed record LeadDeskFacts(IReadOnlyList<LeadCohortRow> Cohorts, IReadOnlyList<LeadReplyRow> Replies, IReadOnlyList<LeadHourRow> Hours, IReadOnlyList<LeadLossRow> Losses,
    IReadOnlyList<WaitingLeadRow> Waiting);

public sealed partial class DapperReviewStore
{
    /// <summary>The window's prospects in scope, each with its first reply and attempts as of the date asked for.</summary>
    private const string Leads = """
        , lead AS(SELECT p.ProspectKey, p.ProspectCode, p.LeadSourceKey, sp.PropertyCode, d.DateValue AS InquiryDate, i.AskedAt, o.FirstReplyAt, o.Attempts
                  FROM dw.FactProspect p JOIN sp ON sp.PropertyKey = p.PropertyKey JOIN dw.DimDate d ON d.DateKey = p.FirstInquiryDateKey
                  OUTER APPLY(SELECT MIN(c.ContactAtUtc) AS AskedAt FROM dw.FactLeadContact c WHERE c.ProspectKey = p.ProspectKey AND c.DirectionCode = N'IN') i
                  OUTER APPLY(SELECT MIN(c.ContactAtUtc) AS FirstReplyAt, COUNT(*) AS Attempts FROM dw.FactLeadContact c
                              WHERE c.ProspectKey = p.ProspectKey AND c.DirectionCode = N'OUT' AND c.ContactAtUtc < DATEADD(DAY, 1, CONVERT(datetime2, @AsOf))) o
                  WHERE d.DateValue > DATEADD(DAY, -91, @AsOf) AND d.DateValue <= @AsOf)

        """;

    public async Task<LeadDeskFacts> LeadsAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var cohorts = await Query<LeadCohortRow>(Scoped + Leads + """
            SELECT l.PropertyCode, w.WeekStart, COUNT(*) AS Inquired,
                   SUM(CASE WHEN l.FirstReplyAt IS NOT NULL OR a.Has = 1 OR s.Has = 1 THEN 1 ELSE 0 END) AS Replied,
                   SUM(CASE WHEN a.Has = 1 OR s.Has = 1 THEN 1 ELSE 0 END) AS Applied,
                   SUM(CASE WHEN s.Has = 1 THEN 1 ELSE 0 END) AS Signed, SUM(l.Attempts) AS Attempts
            FROM lead l
            CROSS APPLY(SELECT DATEADD(DAY, -(DATEDIFF(DAY, '19000101', l.InquiryDate) % 7), l.InquiryDate) AS WeekStart) w
            CROSS APPLY(SELECT CASE WHEN EXISTS(SELECT 1 FROM dw.FactApplication x JOIN dw.DimDate xd ON xd.DateKey = x.CreatedDateKey
                        WHERE x.ProspectKey = l.ProspectKey AND xd.DateValue <= @AsOf) THEN 1 ELSE 0 END AS Has) a
            CROSS APPLY(SELECT CASE WHEN EXISTS(SELECT 1 FROM dw.FactLeaseAgreement x JOIN dw.DimDate xd ON xd.DateKey = x.ExecutedDateKey
                        WHERE x.ProspectKey = l.ProspectKey AND xd.DateValue <= @AsOf) THEN 1 ELSE 0 END AS Has) s
            GROUP BY l.PropertyCode, w.WeekStart
            """, args, ct);
        var replies = await Query<LeadReplyRow>(Scoped + Leads + """
            SELECT PropertyCode, DATEDIFF(MINUTE, AskedAt, FirstReplyAt) / 60 AS ReplyHours, COUNT(*) AS Leads
            FROM lead WHERE AskedAt IS NOT NULL AND FirstReplyAt IS NOT NULL
            GROUP BY PropertyCode, DATEDIFF(MINUTE, AskedAt, FirstReplyAt) / 60
            """, args, ct);
        var hours = await Query<LeadHourRow>(Scoped + Leads + """
            SELECT DATEDIFF(DAY, '19000101', AskedAt) % 7 AS Weekday, DATEPART(HOUR, AskedAt) AS Hour, COUNT(*) AS Leads
            FROM lead WHERE AskedAt IS NOT NULL
            GROUP BY DATEDIFF(DAY, '19000101', AskedAt) % 7, DATEPART(HOUR, AskedAt)
            """, args, ct);
        var losses = await Query<LeadLossRow>(Scoped + Leads + """
            SELECT x.ReasonCode, COUNT(*) AS Leads FROM lead l JOIN dw.FactLeadLoss x ON x.ProspectKey = l.ProspectKey
            WHERE x.LostDate <= @AsOf GROUP BY x.ReasonCode
            """, args, ct);
        var waiting = await Query<WaitingLeadRow>(Scoped + Leads + """
            SELECT TOP(400) l.ProspectCode, l.PropertyCode, l.InquiryDate, s.LeadSourceName AS SourceName
            FROM lead l JOIN dw.DimLeadSource s ON s.LeadSourceKey = l.LeadSourceKey
            WHERE l.AskedAt IS NOT NULL AND l.FirstReplyAt IS NULL AND NOT EXISTS(SELECT 1 FROM dw.FactLeadLoss x WHERE x.ProspectKey = l.ProspectKey AND x.LostDate <= @AsOf)
            ORDER BY l.InquiryDate, l.ProspectCode
            """, args, ct);
        return new LeadDeskFacts(cohorts, replies, hours, losses, waiting);
    }
}
