namespace CampusInsights.Api.Data;

// Property tax (E9): three years of assessments, as far as they are known on the as-of date.

/// <summary>Filing, result and reduced value are absent until they have happened.</summary>
public sealed class TaxRow
{
    public string PropertyCode { get; set; } = "";
    public int TaxYear { get; set; }
    public decimal AssessedValue { get; set; }
    public decimal TaxRate { get; set; }
    public decimal BudgetTax { get; set; }
    public DateOnly NoticeDate { get; set; }
    public DateOnly AppealDeadline { get; set; }
    public DateOnly PaymentDueDate { get; set; }
    public DateOnly? FiledDate { get; set; }
    public string? ResultCode { get; set; }
    public decimal? ReducedValue { get; set; }
}

public sealed record TaxFacts(IReadOnlyList<TaxRow> Assessments);

public sealed partial class DapperReviewStore
{
    public async Task<TaxFacts> TaxAsync(ReviewScope scope, CancellationToken ct)
    {
        var rows = await Query<TaxRow>(Scoped + """
            SELECT sp.PropertyCode, t.TaxYear, t.AssessedValue, t.TaxRate, t.BudgetTax, t.NoticeDate, t.AppealDeadline, t.PaymentDueDate,
                   CASE WHEN t.FiledDate <= @AsOf THEN t.FiledDate END AS FiledDate,
                   CASE WHEN t.DecidedDate <= @AsOf THEN t.ResultCode END AS ResultCode,
                   CASE WHEN t.DecidedDate <= @AsOf THEN t.ReducedValue END AS ReducedValue
            FROM dw.FactTaxAssessment t JOIN sp ON sp.PropertyKey = t.PropertyKey
            WHERE t.NoticeDate <= @AsOf
            """, Args(scope), ct);
        return new TaxFacts(rows);
    }
}
