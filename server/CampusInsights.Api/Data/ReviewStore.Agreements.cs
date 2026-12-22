namespace CampusInsights.Api.Data;

// Management agreements (E12): the agreements running on the as-of date, their fees and service results for a year, onboarding and owner requests raised by then.

public sealed class AgreementRow
{
    public string AgreementCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string OwnerName { get; set; } = "";
    public decimal FeePercent { get; set; }
    public DateOnly EndDate { get; set; }
    public int NoticeDays { get; set; }
}

public sealed class AgreementFeeRow
{
    public string AgreementCode { get; set; } = "";
    public DateOnly MonthStart { get; set; }
    public decimal BaseFee { get; set; }
    public decimal IncentiveFee { get; set; }
    public decimal Deduction { get; set; }
}

public sealed class ServiceResultRow
{
    public string AgreementCode { get; set; } = "";
    public DateOnly MonthStart { get; set; }
    public string MeasureCode { get; set; } = "";
    public decimal Actual { get; set; }
    public decimal Threshold { get; set; }
    public bool HigherIsBetter { get; set; }
    public decimal Deduction { get; set; }
}

public sealed class OnboardingTaskRow
{
    public string AgreementCode { get; set; } = "";
    public string TaskCode { get; set; } = "";
    public string Title { get; set; } = "";
    public DateOnly DueDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
}

public sealed class OwnerRequestRow
{
    public string RequestCode { get; set; } = "";
    public string AgreementCode { get; set; } = "";
    public string TopicCode { get; set; } = "";
    public DateOnly RaisedDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly? AnsweredDate { get; set; }
}

public sealed record AgreementFacts(IReadOnlyList<AgreementRow> Agreements, IReadOnlyList<AgreementFeeRow> Fees, IReadOnlyList<ServiceResultRow> Results,
    IReadOnlyList<OnboardingTaskRow> Tasks, IReadOnlyList<OwnerRequestRow> Requests);

public sealed partial class DapperReviewStore
{
    private const string Agreed = " FROM dw.FactAgreement a JOIN sp ON sp.PropertyKey = a.PropertyKey ";

    public async Task<AgreementFacts> AgreementsAsync(ReviewScope scope, CancellationToken ct)
    {
        var agreements = await Query<AgreementRow>(Scoped + "SELECT a.AgreementCode, sp.PropertyCode, a.OwnerName, a.FeePercent, a.EndDate, a.NoticeDays" + Agreed
            + "WHERE a.StartDate <= @AsOf AND a.EndDate >= @AsOf", Args(scope), ct);
        var fees = await Query<AgreementFeeRow>(Scoped + "SELECT a.AgreementCode, f.MonthStart, f.BaseFee, f.IncentiveFee, f.Deduction" + Agreed
            + "JOIN dw.FactAgreementFee f ON f.AgreementKey = a.AgreementKey WHERE f.MonthStart <= DATEADD(MONTH, -1, @AsOf) AND f.MonthStart > DATEADD(MONTH, -14, @AsOf)", Args(scope), ct);
        var results = await Query<ServiceResultRow>(Scoped + "SELECT a.AgreementCode, r.MonthStart, r.MeasureCode, r.Actual, r.Threshold, r.HigherIsBetter, r.Deduction" + Agreed
            + "JOIN dw.FactServiceResult r ON r.AgreementKey = a.AgreementKey WHERE r.MonthStart <= DATEADD(MONTH, -1, @AsOf) AND r.MonthStart > DATEADD(MONTH, -8, @AsOf)", Args(scope), ct);
        var tasks = await Query<OnboardingTaskRow>(Scoped + "SELECT a.AgreementCode, t.TaskCode, t.Title, t.DueDate, CASE WHEN t.CompletedDate <= @AsOf THEN t.CompletedDate END AS CompletedDate" + Agreed
            + "JOIN dw.FactOnboardingTask t ON t.AgreementKey = a.AgreementKey", Args(scope), ct);
        var requests = await Query<OwnerRequestRow>(Scoped + "SELECT q.RequestCode, a.AgreementCode, q.TopicCode, q.RaisedDate, q.DueDate, CASE WHEN q.AnsweredDate <= @AsOf THEN q.AnsweredDate END AS AnsweredDate" + Agreed
            + "JOIN dw.FactOwnerRequest q ON q.AgreementKey = a.AgreementKey WHERE q.RaisedDate <= @AsOf", Args(scope), ct);
        return new AgreementFacts(agreements, fees, results, tasks, requests);
    }
}
