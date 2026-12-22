namespace CampusInsights.Api.Data;

// Payments and cash timing (E5): this fall's rent payments up to the as-of date.

public sealed class CashDayRow
{
    public DateOnly PaidDate { get; set; }
    public decimal Amount { get; set; }
}

/// <summary>One property and method. <c>Late</c> is past the grace days, paid or not.</summary>
public sealed class PaymentMixRow
{
    public string PropertyCode { get; set; } = "";
    public string MethodCode { get; set; } = "";
    public int Due { get; set; }
    public int Autopay { get; set; }
    public int Late { get; set; }
    public int Returned { get; set; }
    public decimal Amount { get; set; }
    public decimal Cost { get; set; }
}

public sealed class ReturnedPaymentRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateTime ReturnedAtUtc { get; set; }
    public string MethodCode { get; set; } = "";
    public decimal Amount { get; set; }
}

public sealed class UnpaidRentRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
    public DateOnly? NextAidDate { get; set; }
}

public sealed record PaymentFacts(IReadOnlyList<CashDayRow> Days, IReadOnlyList<PaymentMixRow> Mix, IReadOnlyList<ReturnedPaymentRow> Returns, IReadOnlyList<UnpaidRentRow> Unpaid,
    IReadOnlyList<DateOnly> AidDates);

public sealed partial class DapperReviewStore
{
    private const string Payments = """
        , pay AS(SELECT x.*, sp.PropertyCode, sp.PrimaryCampusKey FROM dw.FactRentPayment x JOIN sp ON sp.PropertyKey = x.PropertyKey
                 WHERE x.DueDate <= @AsOf AND x.DueDate > DATEADD(YEAR, -1, @AsOf))

        """;

    public async Task<PaymentFacts> PaymentsAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var days = await Query<CashDayRow>(Scoped + Payments + """
            SELECT PaidDate, SUM(PaymentAmount) AS Amount FROM pay WHERE PaidDate <= @AsOf AND PaidDate > DATEADD(DAY, -120, @AsOf) GROUP BY PaidDate
            """, args, ct);
        // Five days' grace: a starting value, the same as PaymentReviews.GraceDays.
        var mix = await Query<PaymentMixRow>(Scoped + Payments + """
            SELECT PropertyCode, MethodCode, COUNT(*) AS Due, SUM(CONVERT(int, IsAutopay)) AS Autopay,
                   SUM(CASE WHEN DATEADD(DAY, 5, DueDate) < CASE WHEN PaidDate <= @AsOf THEN PaidDate ELSE @AsOf END THEN 1 ELSE 0 END) AS Late,
                   SUM(CASE WHEN ReturnedAtUtc < DATEADD(DAY, 1, CONVERT(datetime2, @AsOf)) THEN 1 ELSE 0 END) AS Returned,
                   SUM(CASE WHEN PaidDate <= @AsOf THEN PaymentAmount ELSE 0 END) AS Amount, SUM(CASE WHEN PaidDate <= @AsOf THEN ProcessingCost ELSE 0 END) AS Cost
            FROM pay GROUP BY PropertyCode, MethodCode
            """, args, ct);
        var returns = await Query<ReturnedPaymentRow>(Scoped + Payments + """
            SELECT l.LeaseBusinessCode AS LeaseCode, p.PropertyCode, p.ReturnedAtUtc, p.MethodCode, p.PaymentAmount AS Amount
            FROM pay p JOIN dw.FactLeaseAgreement l ON l.LeaseKey = p.LeaseKey
            WHERE p.ReturnedAtUtc < DATEADD(DAY, 1, CONVERT(datetime2, @AsOf))
            """, args, ct);
        var unpaid = await Query<UnpaidRentRow>(Scoped + Payments + """
            SELECT TOP(400) l.LeaseBusinessCode AS LeaseCode, p.PropertyCode, p.DueDate, p.PaymentAmount AS Amount,
                   (SELECT MIN(a.DisbursementDate) FROM dw.FactAidDisbursement a WHERE a.CampusKey = p.PrimaryCampusKey AND a.DisbursementDate > @AsOf) AS NextAidDate
            FROM pay p JOIN dw.FactLeaseAgreement l ON l.LeaseKey = p.LeaseKey
            WHERE (p.PaidDate IS NULL OR p.PaidDate > @AsOf) AND DATEADD(DAY, 5, p.DueDate) < @AsOf
            ORDER BY p.DueDate, l.LeaseBusinessCode
            """, args, ct);
        var aid = await Query<DateOnly>(Scoped + """
            SELECT DISTINCT a.DisbursementDate FROM dw.FactAidDisbursement a WHERE a.CampusKey IN(SELECT sp.PrimaryCampusKey FROM sp) AND a.DisbursementDate <= @AsOf
            """, args, ct);
        return new PaymentFacts(days, mix, returns, unpaid, aid);
    }
}
