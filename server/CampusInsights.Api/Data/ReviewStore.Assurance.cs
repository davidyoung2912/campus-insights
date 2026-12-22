namespace CampusInsights.Api.Data;

// Revenue assurance (E28): this year's fall leases, each checked against what was billed up to the as-of date.

public sealed class LeaseCheckRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public decimal ScheduledRent { get; set; }
    public decimal ContractedConcession { get; set; }
    public decimal BilledRent { get; set; }
    public decimal BilledConcession { get; set; }
    /// <summary>Scheduled months with no bill at all.</summary>
    public decimal NotBilled { get; set; }
    /// <summary>The shortfall on months that were billed.</summary>
    public decimal BilledShort { get; set; }
    public bool HasCover { get; set; }
}

/// <summary>Shortfall by the month it was charged, and money put right by the month it was corrected.</summary>
public sealed class LeaseMonthRow
{
    public DateOnly MonthStart { get; set; }
    public decimal Found { get; set; }
    public decimal Recovered { get; set; }
}

public sealed record AssuranceFacts(IReadOnlyList<LeaseCheckRow> Leases, IReadOnlyList<LeaseMonthRow> Months);

public sealed partial class DapperReviewStore
{
    /// <summary>One row a scheduled month of a lease in scope, with what was billed for it.</summary>
    private const string Billing = """
        , m AS(SELECT l.LeaseKey, l.LeaseBusinessCode, sp.PropertyCode, l.TotalConcessionAmount, d.DateValue AS ChargeDate, c.ChargeAmount,
                      b.BilledRent, b.BilledConcession, b.CorrectedDate, b.CorrectedAmount
               FROM dw.FactLeaseAgreement l
               JOIN sp ON sp.PropertyKey = l.PropertyKey
               JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.StartDate <= @AsOf AND t.StartDate > DATEADD(YEAR, -1, @AsOf)
               JOIN dw.FactLeaseChargeSchedule c ON c.LeaseKey = l.LeaseKey AND c.ChargeTypeCode = N'BASE_RENT'
               JOIN dw.DimDate d ON d.DateKey = c.ChargeDateKey AND d.DateValue <= @AsOf
               LEFT JOIN dw.FactLeaseBilling b ON b.LeaseKey = l.LeaseKey AND b.ChargeDate = d.DateValue
               WHERE l.LeaseStatusCode <> N'CANCELLED')

        """;

    public async Task<AssuranceFacts> AssuranceAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var leases = await Query<LeaseCheckRow>(Scoped + Billing + """
            SELECT m.LeaseBusinessCode AS LeaseCode, m.PropertyCode, SUM(m.ChargeAmount) AS ScheduledRent, MAX(m.TotalConcessionAmount) AS ContractedConcession,
                   SUM(COALESCE(m.BilledRent, 0)) AS BilledRent, SUM(COALESCE(m.BilledConcession, 0)) AS BilledConcession,
                   SUM(CASE WHEN m.BilledRent IS NULL THEN m.ChargeAmount ELSE 0 END) AS NotBilled,
                   SUM(CASE WHEN m.BilledRent < m.ChargeAmount THEN m.ChargeAmount - m.BilledRent ELSE 0 END) AS BilledShort,
                   CONVERT(bit, CASE WHEN EXISTS(SELECT 1 FROM dw.FactLeaseCover v WHERE v.LeaseKey = m.LeaseKey AND v.ProvidedDate <= @AsOf AND v.ExpiryDate >= @AsOf) THEN 1 ELSE 0 END) AS HasCover
            FROM m GROUP BY m.LeaseKey, m.LeaseBusinessCode, m.PropertyCode
            """, args, ct);
        var months = await Query<LeaseMonthRow>(Scoped + Billing + """
            SELECT x.MonthStart, SUM(x.Found) AS Found, SUM(x.Recovered) AS Recovered
            FROM(SELECT DATEFROMPARTS(YEAR(m.ChargeDate), MONTH(m.ChargeDate), 1) AS MonthStart,
                        CASE WHEN m.BilledRent IS NULL THEN m.ChargeAmount WHEN m.BilledRent < m.ChargeAmount THEN m.ChargeAmount - m.BilledRent ELSE 0 END AS Found, 0 AS Recovered
                 FROM m
                 UNION ALL
                 SELECT DATEFROMPARTS(YEAR(m.CorrectedDate), MONTH(m.CorrectedDate), 1), 0, m.CorrectedAmount FROM m WHERE m.CorrectedDate <= @AsOf) x
            GROUP BY x.MonthStart
            """, args, ct);
        return new AssuranceFacts(leases, months);
    }
}
