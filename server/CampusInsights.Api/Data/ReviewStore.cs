using CampusInsights.Api.Domain;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CampusInsights.Api.Data;

/// <summary>Who is reading, when, and which property the page is narrowed to.</summary>
public sealed record ReviewScope(long UserKey, DateTime Now, DateOnly AsOf, Guid? PropertyId);

public sealed class ReviewPropertyRow
{
    public Guid PropertyId { get; set; }
    public string PropertyCode { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string CampusName { get; set; } = "";
    public int Beds { get; set; }
}

public sealed class ReviewRecordRow
{
    /// <summary>Order of creation within this read. Not a key.</summary>
    public long Sequence { get; set; }
    public Guid RecordId { get; set; }
    public string KindCode { get; set; } = "";
    public Guid? PropertyId { get; set; }
    public string? PropertyName { get; set; }
    public Guid? ProjectId { get; set; }
    public string? ProjectName { get; set; }
    public string? SubjectCode { get; set; }
    public string Title { get; set; } = "";
    public decimal? Amount { get; set; }
    public decimal? SecondAmount { get; set; }
    public decimal? ThirdAmount { get; set; }
    public decimal? FourthAmount { get; set; }
    public decimal? FifthAmount { get; set; }
    public DateOnly? DecidedDate { get; set; }
    public DateOnly? TargetDate { get; set; }
    public string? ChoiceCode { get; set; }
    public string? Note { get; set; }
    public string StatusCode { get; set; } = "";
    public DateOnly RequestedDate { get; set; }
    public string RequestedByName { get; set; } = "";
    public bool IsMine { get; set; }
}

/// <summary>A record waiting for somebody, for the approvals inbox.</summary>
public sealed class WaitingReviewRow
{
    public string ReviewCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Place { get; set; } = "";
    public decimal? Amount { get; set; }
    public string StatusCode { get; set; } = "";
    public string RequestedByName { get; set; } = "";
    public DateOnly RequestedDate { get; set; }
    public bool IsMine { get; set; }
}

public sealed class ContractRow
{
    public string ContractCode { get; set; } = "";
    public string VendorName { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    public decimal AnnualValue { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateOnly InsuranceExpiryDate { get; set; }
}

public sealed class SpendRow
{
    public string CategoryCode { get; set; } = "";
    public decimal Budget { get; set; }
    public decimal Invoiced { get; set; }
    public decimal Committed { get; set; }
}

public sealed class InvoiceRow
{
    public string InvoiceCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string VendorName { get; set; } = "";
    public DateOnly ReceivedDate { get; set; }
    public decimal Amount { get; set; }
    public bool HasOrder { get; set; }
    public bool SharedReference { get; set; }
}

public sealed class VendorTotalRow
{
    public string VendorName { get; set; } = "";
    public decimal Spend { get; set; }
}

/// <summary>Days from receipt to payment, summed over the invoices paid in one month.</summary>
public sealed class PaymentMonthRow
{
    public DateOnly MonthStartDate { get; set; }
    public int Days { get; set; }
    public int Invoices { get; set; }
}

/// <summary>One vendor's year at one property: what the scorecard is read from.</summary>
public sealed class VendorScoreRow
{
    public string VendorCode { get; set; } = "";
    public string VendorName { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public decimal Spend { get; set; }
    public int Invoices { get; set; }
    public int ToCheck { get; set; }
    public int PaidDays { get; set; }
    public int Paid { get; set; }
}

public sealed record ContractFacts(IReadOnlyList<ContractRow> Contracts, IReadOnlyList<SpendRow> Spend, IReadOnlyList<InvoiceRow> Invoices, IReadOnlyList<VendorTotalRow> Vendors,
    IReadOnlyList<PaymentMonthRow> Payments, IReadOnlyList<VendorScoreRow> Scores);

public sealed class UtilityRow
{
    public string PropertyCode { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public string UtilityCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public decimal Consumption { get; set; }
    public decimal Cost { get; set; }
    public bool IsEstimated { get; set; }
    public int DegreeDays { get; set; }
}

public sealed class OccupiedMonthRow
{
    public DateOnly MonthStartDate { get; set; }
    public int OccupiedBeds { get; set; }
}

public sealed class OverageRow
{
    public string OverageCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public string UtilityCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public decimal CapQuantity { get; set; }
    public decimal ActualQuantity { get; set; }
    public decimal OverageAmount { get; set; }
    public int AccountCount { get; set; }
}

public sealed class TariffRow
{
    public string UtilityCode { get; set; } = "";
    public DateOnly EffectiveFromDate { get; set; }
    public decimal LowRate { get; set; }
    public decimal HighRate { get; set; }
}

public sealed record UtilityFacts(IReadOnlyList<UtilityRow> Readings, IReadOnlyList<OccupiedMonthRow> Occupied, IReadOnlyList<OverageRow> Overage, IReadOnlyList<TariffRow> Tariffs);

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

public sealed class LoanRow
{
    public string LoanCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string LenderName { get; set; } = "";
    public decimal Balance { get; set; }
    public decimal RatePercent { get; set; }
    public DateOnly MaturityDate { get; set; }
    public decimal MinimumDscr { get; set; }
}

public sealed class CovenantRow
{
    public string LoanCode { get; set; } = "";
    public DateOnly TestDate { get; set; }
    public decimal TrailingNoi { get; set; }
    public decimal TrailingDebtService { get; set; }
}

public sealed class ReviewProjectRow
{
    public Guid ProjectId { get; set; }
    public string ProjectCode { get; set; } = "";
    public string ProjectName { get; set; } = "";
    public decimal ApprovedBudget { get; set; }
    public decimal ContingencyBudget { get; set; }
    public decimal PercentComplete { get; set; }
    public DateOnly BaselineStartDate { get; set; }
    public DateOnly BaselineEndDate { get; set; }
    public DateOnly? ForecastEndDate { get; set; }
}

/// <summary>A property's internal value estimate at one date.</summary>
public sealed class ReviewValuationRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly ValuationDate { get; set; }
    public decimal ValueAmount { get; set; }
}

/// <summary>This year's cash in and out across the properties in scope. Capital spend is only of projects the person has a grant for.</summary>
public sealed class CashRow
{
    public decimal Noi { get; set; }
    public decimal Interest { get; set; }
    public decimal Principal { get; set; }
    public decimal Reserve { get; set; }
    public decimal CapitalSpend { get; set; }
}

public sealed record CapitalFacts(IReadOnlyList<LoanRow> Loans, IReadOnlyList<CovenantRow> Tests, IReadOnlyList<ReviewProjectRow> Projects, IReadOnlyList<ReviewValuationRow>? Valuations = null, CashRow? Cash = null);

public sealed class CloseTaskRow
{
    public string TaskCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public string TaskName { get; set; } = "";
    public DateOnly DueDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
}

public sealed class VarianceRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public string CategoryCode { get; set; } = "";
    public decimal Actual { get; set; }
    public decimal Budget { get; set; }
}

public sealed class BaseYearRow
{
    public string PropertyCode { get; set; } = "";
    public decimal Revenue { get; set; }
    public decimal Expense { get; set; }
    public int OccupiedBeds { get; set; }
    public int RentableBeds { get; set; }
    public decimal Payroll { get; set; }
    public decimal Utilities { get; set; }
}

/// <summary>One month's actual, budget or forecast for a category, added over the properties in scope.</summary>
public sealed class PlanLineRow
{
    public string SourceCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public string NoiClassCode { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    public decimal Amount { get; set; }
}

public sealed record CloseFacts(IReadOnlyList<CloseTaskRow> Tasks, IReadOnlyList<VarianceRow> Variances, IReadOnlyList<BaseYearRow> BaseYear, IReadOnlyList<PlanLineRow> Plan);

public sealed class StaffPositionRow
{
    public string PropertyCode { get; set; } = "";
    public string RoleCode { get; set; } = "";
    public decimal BudgetedFte { get; set; }
    public decimal FilledFte { get; set; }
}

public sealed class StaffWeekRow
{
    public string PropertyCode { get; set; } = "";
    public string RoleCode { get; set; } = "";
    public DateOnly WeekStartDate { get; set; }
    public decimal ScheduledHours { get; set; }
    public decimal OvertimeHours { get; set; }
    public int WorkItems { get; set; }
}

/// <summary>A property's payroll and benefits over the last 12 whole months, from the ledger and the approved budget.</summary>
public sealed class PayrollRow
{
    public string PropertyCode { get; set; } = "";
    public decimal Actual { get; set; }
    public decimal Budget { get; set; }
}

public sealed record PeopleFacts(IReadOnlyList<StaffPositionRow> Positions, IReadOnlyList<StaffWeekRow> Weeks, IReadOnlyList<PayrollRow> Payroll);

public sealed class IncidentRow
{
    public string IncidentCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateOnly IncidentDate { get; set; }
    public string CategoryCode { get; set; } = "";
    public string SeverityCode { get; set; } = "";
}

public sealed class InspectionRow
{
    public string InspectionCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string InspectionTypeCode { get; set; } = "";
    public DateOnly DueDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
    public string? ResultCode { get; set; }
}

public sealed class PolicyRow
{
    public string PolicyCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string CoverCode { get; set; } = "";
    public decimal AnnualPremium { get; set; }
    public decimal LimitAmount { get; set; }
    public DateOnly ExpiryDate { get; set; }
}

public sealed class ClaimRow
{
    public DateOnly ClaimDate { get; set; }
    public decimal Amount { get; set; }
    public string ClaimStatusCode { get; set; } = "";
}

public sealed class RiskItemRow
{
    public string RiskCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string Title { get; set; } = "";
    public int Likelihood { get; set; }
    public int Impact { get; set; }
    public string OwnerRoleCode { get; set; } = "";
    public DateOnly NextReviewDate { get; set; }
}

public sealed record RiskFacts(IReadOnlyList<IncidentRow> Incidents, IReadOnlyList<InspectionRow> Inspections, IReadOnlyList<PolicyRow> Policies, IReadOnlyList<ClaimRow> Claims,
    IReadOnlyList<RiskItemRow> Risks);

public sealed record NewReviewRecord(string ReviewCode, string KindCode, Guid? PropertyId, Guid? ProjectId, string? SubjectCode, string Title, ReviewValues Values, string StatusCode);

/// <summary>The read half of the review store, for callers that must not write (the tool drawer).</summary>
public interface IReviewFactsReader
{
    Task<IReadOnlyList<ReviewPropertyRow>> PropertiesAsync(ReviewScope scope, CancellationToken ct);
    Task<IReadOnlyList<ReviewRecordRow>> RecordsAsync(ReviewScope scope, string reviewCode, CancellationToken ct);

    Task<ContractFacts> ContractsAsync(ReviewScope scope, CancellationToken ct);
    Task<UtilityFacts> UtilitiesAsync(ReviewScope scope, CancellationToken ct);
    Task<MarketFacts> MarketAsync(ReviewScope scope, CancellationToken ct);
    Task<ExperienceFacts> ExperienceAsync(ReviewScope scope, CancellationToken ct);
    Task<CapitalFacts> CapitalAsync(ReviewScope scope, CancellationToken ct);
    Task<CloseFacts> CloseAsync(ReviewScope scope, CancellationToken ct);
    Task<PeopleFacts> PeopleAsync(ReviewScope scope, CancellationToken ct);
    Task<RiskFacts> RiskAsync(ReviewScope scope, CancellationToken ct);
}

public interface IReviewStore : IReviewFactsReader
{
    Task<IReadOnlyList<WaitingReviewRow>> WaitingAsync(long userKey, DateTime now, CancellationToken ct);

    /// <summary>False when the property or project is out of reach, or a live record already covers the subject.</summary>
    Task<bool> InsertAsync(ReviewScope scope, NewReviewRecord record, CancellationToken ct);
    /// <summary>Moves a record on from one of <paramref name="from"/>. False when it has already moved, or the caller asked and may not answer.</summary>
    Task<bool> TransitionAsync(ReviewScope scope, Guid recordId, IReadOnlyList<string> from, string to, bool secondPerson, ReviewValues values, CancellationToken ct);
}

public sealed class DapperReviewStore(IDbConnectionFactory db) : IReviewStore
{
    /// <summary>The properties the caller may see, narrowed to the page's one. Every fact below joins to this, so nothing outside it is read.</summary>
    private const string Scoped = """
        WITH sp AS(SELECT p.PropertyKey, p.PublicId, p.PropertyCode, p.PropertyName, p.PrimaryCampusKey, p.TotalBedCapacity FROM dw.DimProperty p
                   JOIN app.fnAllowedProperty(@UserKey, @Now) al ON al.PropertyKey = p.PropertyKey
                   WHERE @PropertyId IS NULL OR p.PublicId = @PropertyId)

        """;

    private async Task<IReadOnlyList<T>> Query<T>(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
    }

    private static object Args(ReviewScope s) => new
    {
        s.UserKey, s.Now, s.AsOf, s.PropertyId,
        YearStart = new DateOnly(s.AsOf.Year, 1, 1),
        UtilityFrom = new DateOnly(s.AsOf.Year, s.AsOf.Month, 1).AddMonths(-25),
        YearAgo = s.AsOf.AddMonths(-12),
        TwoYearsAgo = s.AsOf.AddYears(-2),
    };

    public Task<IReadOnlyList<ReviewPropertyRow>> PropertiesAsync(ReviewScope scope, CancellationToken ct)
        => Query<ReviewPropertyRow>(Scoped + """
            SELECT sp.PublicId AS PropertyId, sp.PropertyCode, sp.PropertyName, c.CampusName, sp.TotalBedCapacity AS Beds FROM sp JOIN dw.DimCampus c ON c.CampusKey = sp.PrimaryCampusKey ORDER BY sp.PropertyName
            """, Args(scope), ct);

    public Task<IReadOnlyList<ReviewRecordRow>> RecordsAsync(ReviewScope scope, string reviewCode, CancellationToken ct)
        => Query<ReviewRecordRow>("""
            SELECT ROW_NUMBER() OVER(ORDER BY r.RequestedDate, r.ReviewRecordKey) AS Sequence, r.PublicId AS RecordId, r.KindCode, p.PublicId AS PropertyId, p.PropertyName,
                   pr.PublicId AS ProjectId, pr.ProjectName, r.SubjectCode, r.Title, r.Amount, r.SecondAmount, r.ThirdAmount, r.FourthAmount, r.FifthAmount, r.DecidedDate, r.TargetDate, r.ChoiceCode, r.Note, r.StatusCode,
                   r.RequestedDate, u.DisplayName AS RequestedByName, CAST(CASE WHEN r.RequestedByUserKey = @UserKey THEN 1 ELSE 0 END AS BIT) AS IsMine
            FROM app.ReviewRecord r
            JOIN app.AppUser u ON u.AppUserKey = r.RequestedByUserKey
            LEFT JOIN dw.DimProject pr ON pr.ProjectKey = r.ProjectKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = COALESCE(r.PropertyKey, pr.PropertyKey)
            WHERE r.ReviewCode = @reviewCode
              AND ((r.ProjectKey IS NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@UserKey, @Now) a WHERE a.PropertyKey = r.PropertyKey))
                OR (r.ProjectKey IS NOT NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProject(@UserKey, @Now) j WHERE j.ProjectKey = r.ProjectKey)))
              AND (@PropertyId IS NULL OR p.PublicId = @PropertyId)
            """, new { scope.UserKey, scope.Now, scope.PropertyId, reviewCode }, ct);

    public Task<IReadOnlyList<WaitingReviewRow>> WaitingAsync(long userKey, DateTime now, CancellationToken ct)
        => Query<WaitingReviewRow>("""
            SELECT r.ReviewCode, r.KindCode, r.Title, COALESCE(pr.ProjectName, p.PropertyName, N'') AS Place, r.Amount, r.StatusCode, u.DisplayName AS RequestedByName, r.RequestedDate,
                   CAST(CASE WHEN r.RequestedByUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS IsMine
            FROM app.ReviewRecord r
            JOIN app.AppUser u ON u.AppUserKey = r.RequestedByUserKey
            LEFT JOIN dw.DimProject pr ON pr.ProjectKey = r.ProjectKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey
            WHERE r.StatusCode IN(N'PENDING', N'REVIEWED')
              AND ((r.ProjectKey IS NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) a WHERE a.PropertyKey = r.PropertyKey))
                OR (r.ProjectKey IS NOT NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProject(@userKey, @now) j WHERE j.ProjectKey = r.ProjectKey)))
            ORDER BY r.RequestedDate DESC
            """, new { userKey, now }, ct);

    public async Task<ContractFacts> ContractsAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var contracts = await Query<ContractRow>(Scoped + """
            SELECT k.ContractCode, v.VendorName, sp.PropertyCode, k.CategoryCode, k.AnnualValue, k.StartDate, k.EndDate, k.InsuranceExpiryDate
            FROM dw.FactVendorContract k JOIN sp ON sp.PropertyKey = k.PropertyKey JOIN dw.DimVendor v ON v.VendorKey = k.VendorKey
            """, args, ct);
        var spend = await Query<SpendRow>(Scoped + """
            SELECT x.CategoryCode, SUM(x.Budget) AS Budget, SUM(x.Invoiced) AS Invoiced, SUM(x.Committed) AS Committed
            FROM(SELECT b.CategoryCode, b.BudgetAmount AS Budget, CAST(0 AS DECIMAL(19,4)) AS Invoiced, CAST(0 AS DECIMAL(19,4)) AS Committed
                 FROM dw.FactCategoryBudget b JOIN sp ON sp.PropertyKey = b.PropertyKey WHERE b.FiscalYear = YEAR(@AsOf)
                 UNION ALL
                 SELECT o.CategoryCode, 0, i.Amount, 0 FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey
                 JOIN dw.FactPurchaseOrder o ON o.PurchaseOrderKey = i.PurchaseOrderKey WHERE i.ReceivedDate BETWEEN @YearStart AND @AsOf
                 UNION ALL
                 SELECT o.CategoryCode, 0, 0, o.Amount FROM dw.FactPurchaseOrder o JOIN sp ON sp.PropertyKey = o.PropertyKey
                 WHERE o.OrderDate BETWEEN @YearStart AND @AsOf
                   AND NOT EXISTS(SELECT 1 FROM dw.FactVendorInvoice i WHERE i.PurchaseOrderKey = o.PurchaseOrderKey AND i.ReceivedDate <= @AsOf)) x
            GROUP BY x.CategoryCode ORDER BY x.CategoryCode
            """, args, ct);
        var invoices = await Query<InvoiceRow>(Scoped + """
            SELECT i.InvoiceCode, sp.PropertyCode, v.VendorName, i.ReceivedDate, i.Amount,
                   CAST(CASE WHEN i.PurchaseOrderKey IS NULL THEN 0 ELSE 1 END AS BIT) AS HasOrder, CAST(d.Shared AS BIT) AS SharedReference
            FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey JOIN dw.DimVendor v ON v.VendorKey = i.VendorKey
            CROSS APPLY(SELECT CASE WHEN EXISTS(SELECT 1 FROM dw.FactVendorInvoice o WHERE o.VendorKey = i.VendorKey AND o.VendorReference = i.VendorReference
                                                  AND o.VendorInvoiceKey <> i.VendorInvoiceKey AND o.ReceivedDate <= @AsOf) THEN 1 ELSE 0 END AS Shared) d
            WHERE i.ReceivedDate <= @AsOf AND (i.PurchaseOrderKey IS NULL OR d.Shared = 1)
            """, args, ct);
        var vendors = await Query<VendorTotalRow>(Scoped + """
            SELECT v.VendorName, SUM(i.Amount) AS Spend FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey JOIN dw.DimVendor v ON v.VendorKey = i.VendorKey
            WHERE i.PurchaseOrderKey IS NOT NULL AND i.ReceivedDate BETWEEN @YearStart AND @AsOf GROUP BY v.VendorName
            """, args, ct);
        var payments = await Query<PaymentMonthRow>(Scoped + """
            SELECT DATEFROMPARTS(YEAR(i.PaidDate), MONTH(i.PaidDate), 1) AS MonthStartDate, SUM(DATEDIFF(DAY, i.ReceivedDate, i.PaidDate)) AS Days, COUNT(*) AS Invoices
            FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey
            WHERE i.PaidDate BETWEEN @YearStart AND @AsOf GROUP BY DATEFROMPARTS(YEAR(i.PaidDate), MONTH(i.PaidDate), 1)
            """, args, ct);
        var scores = await Query<VendorScoreRow>(Scoped + """
            SELECT v.VendorCode, v.VendorName, sp.PropertyCode, SUM(i.Amount) AS Spend, COUNT(*) AS Invoices,
                   SUM(CASE WHEN i.PurchaseOrderKey IS NULL THEN 1 ELSE 0 END) AS ToCheck,
                   SUM(CASE WHEN i.PaidDate <= @AsOf THEN DATEDIFF(DAY, i.ReceivedDate, i.PaidDate) ELSE 0 END) AS PaidDays,
                   SUM(CASE WHEN i.PaidDate <= @AsOf THEN 1 ELSE 0 END) AS Paid
            FROM dw.FactVendorInvoice i JOIN sp ON sp.PropertyKey = i.PropertyKey JOIN dw.DimVendor v ON v.VendorKey = i.VendorKey
            WHERE i.ReceivedDate BETWEEN @YearStart AND @AsOf GROUP BY v.VendorCode, v.VendorName, sp.PropertyCode
            """, args, ct);
        return new ContractFacts(contracts, spend, invoices, vendors, payments, scores);
    }

    public async Task<UtilityFacts> UtilitiesAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var readings = await Query<UtilityRow>(Scoped + """
            SELECT sp.PropertyCode, b.BuildingCode, u.UtilityCode, u.MonthStartDate, u.Consumption, u.Cost, u.IsEstimated, u.DegreeDays
            FROM dw.FactUtilityReading u JOIN sp ON sp.PropertyKey = u.PropertyKey JOIN dw.DimBuilding b ON b.BuildingKey = u.BuildingKey
            WHERE u.MonthStartDate >= @UtilityFrom AND u.MonthStartDate < @AsOf
            """, args, ct);
        var occupied = await Query<OccupiedMonthRow>(Scoped + """
            SELECT x.MonthStartDate, SUM(x.OccupiedBeds) AS OccupiedBeds
            FROM(SELECT d.MonthStartDate, o.PropertyKey, MAX(o.PhysicalOccupiedBeds) AS OccupiedBeds
                 FROM dw.FactPropertyOperatingSnapshot o JOIN dw.DimDate d ON d.DateKey = o.SnapshotDateKey JOIN sp ON sp.PropertyKey = o.PropertyKey
                 WHERE d.DateValue >= @UtilityFrom AND d.DateValue < @AsOf GROUP BY d.MonthStartDate, o.PropertyKey) x
            GROUP BY x.MonthStartDate
            """, args, ct);
        var overage = await Query<OverageRow>(Scoped + """
            SELECT o.OverageCode, sp.PropertyCode, b.BuildingCode, o.UtilityCode, o.MonthStartDate, o.CapQuantity, o.ActualQuantity, o.OverageAmount, o.AccountCount
            FROM dw.FactUtilityOverage o JOIN sp ON sp.PropertyKey = o.PropertyKey JOIN dw.DimBuilding b ON b.BuildingKey = o.BuildingKey WHERE o.MonthStartDate < @AsOf
            """, args, ct);
        var tariffs = await Query<TariffRow>(Scoped + """
            SELECT t.UtilityCode, t.EffectiveFromDate, MIN(t.UnitRate) AS LowRate, MAX(t.UnitRate) AS HighRate
            FROM dw.FactUtilityTariff t JOIN sp ON sp.PropertyKey = t.PropertyKey WHERE t.EffectiveFromDate <= @AsOf GROUP BY t.UtilityCode, t.EffectiveFromDate
            """, args, ct);
        return new UtilityFacts(readings, occupied, overage, tariffs);
    }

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

    public async Task<CapitalFacts> CapitalAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var loans = await Query<LoanRow>(Scoped + """
            SELECT l.LoanCode, sp.PropertyCode, l.LenderName, l.Balance, l.RatePercent, l.MaturityDate, l.MinimumDscr FROM dw.FactLoan l JOIN sp ON sp.PropertyKey = l.PropertyKey
            """, args, ct);
        var tests = await Query<CovenantRow>(Scoped + """
            SELECT l.LoanCode, t.TestDate, t.TrailingNoi, t.TrailingDebtService
            FROM dw.FactCovenantTest t JOIN dw.FactLoan l ON l.LoanKey = t.LoanKey JOIN sp ON sp.PropertyKey = l.PropertyKey WHERE t.TestDate <= @AsOf
            """, args, ct);
        // A project is reached only through a grant of its own, never through property or region access.
        var projects = await Query<ReviewProjectRow>("""
            SELECT pr.PublicId AS ProjectId, pr.ProjectCode, pr.ProjectName, pr.ApprovedBudget, k.ContingencyBudget, k.PercentComplete, pr.BaselineStartDate, pr.BaselineEndDate,
                   (SELECT MAX(m.ForecastDate) FROM sem.fnProjectMilestones(@AsOf) m WHERE m.ProjectKey = pr.ProjectKey) AS ForecastEndDate
            FROM dw.DimProject pr JOIN app.fnAllowedProject(@UserKey, @Now) j ON j.ProjectKey = pr.ProjectKey
            JOIN dw.FactProjectContingency k ON k.ProjectKey = pr.ProjectKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = pr.PropertyKey
            WHERE @PropertyId IS NULL OR p.PublicId = @PropertyId
            """, args, ct);
        var valuations = await Query<ReviewValuationRow>(Scoped + """
            SELECT sp.PropertyCode, v.ValuationDate, v.ValueAmount FROM dw.FactPropertyValuation v JOIN sp ON sp.PropertyKey = v.PropertyKey WHERE v.ValuationDate <= @AsOf
            """, args, ct);
        // Closed months only, so income and debt service cover the same months.
        var cash = await Query<CashRow>(Scoped + """
            , closed AS(SELECT DISTINCT a.PropertyKey, a.MonthStartDate FROM sem.fnFinanceActuals(DATEFROMPARTS(YEAR(@AsOf), 1, 1), DATEFROMPARTS(YEAR(@AsOf), MONTH(@AsOf), 1)) a
                        WHERE a.MonthStartDate < DATEFROMPARTS(YEAR(@AsOf), MONTH(@AsOf), 1))
            SELECT
              (SELECT COALESCE(SUM(CASE WHEN a.NoiClassCode = N'REVENUE' THEN a.Amount WHEN a.NoiClassCode IN(N'CONTRA_REVENUE', N'OPERATING_EXPENSE') THEN -a.Amount ELSE 0 END), 0)
                 FROM sem.fnFinanceActuals(DATEFROMPARTS(YEAR(@AsOf), 1, 1), DATEFROMPARTS(YEAR(@AsOf), MONTH(@AsOf), 1)) a
                 JOIN sp ON sp.PropertyKey = a.PropertyKey JOIN closed c ON c.PropertyKey = a.PropertyKey AND c.MonthStartDate = a.MonthStartDate) AS Noi,
              (SELECT COALESCE(SUM(d.InterestAmount), 0) FROM dw.FactDebtService d JOIN sp ON sp.PropertyKey = d.PropertyKey JOIN closed c ON c.PropertyKey = d.PropertyKey AND c.MonthStartDate = d.MonthStartDate) AS Interest,
              (SELECT COALESCE(SUM(d.PrincipalAmount), 0) FROM dw.FactDebtService d JOIN sp ON sp.PropertyKey = d.PropertyKey JOIN closed c ON c.PropertyKey = d.PropertyKey AND c.MonthStartDate = d.MonthStartDate) AS Principal,
              (SELECT COALESCE(SUM(d.ReplacementReserve), 0) FROM dw.FactDebtService d JOIN sp ON sp.PropertyKey = d.PropertyKey JOIN closed c ON c.PropertyKey = d.PropertyKey AND c.MonthStartDate = d.MonthStartDate) AS Reserve,
              (SELECT COALESCE(SUM(x.SpentCost), 0) FROM sem.fnCapitalProjects(@AsOf) x JOIN app.fnAllowedProject(@UserKey, @Now) j ON j.ProjectKey = x.ProjectKey
                 JOIN dw.DimProject pr ON pr.ProjectKey = x.ProjectKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = pr.PropertyKey
                 WHERE @PropertyId IS NULL OR p.PublicId = @PropertyId) AS CapitalSpend
            """, args, ct);
        return new CapitalFacts(loans, tests, projects, valuations, cash.FirstOrDefault());
    }

    public async Task<CloseFacts> CloseAsync(ReviewScope scope, CancellationToken ct)
    {
        var tasks = await Query<CloseTaskRow>(Scoped + """
            SELECT k.TaskCode, sp.PropertyCode, k.MonthStartDate, k.TaskName, k.DueDate, k.CompletedDate
            FROM dw.FactCloseTask k JOIN sp ON sp.PropertyKey = k.PropertyKey WHERE k.MonthStartDate < @AsOf
            """, Args(scope), ct);
        if (tasks.Count == 0) return new CloseFacts(tasks, [], [], []);
        var month = tasks.Max(t => t.MonthStartDate);
        var args = new { scope.UserKey, scope.Now, scope.AsOf, scope.PropertyId, month, from = month.AddMonths(-11), yearStart = new DateOnly(month.Year, 1, 1), yearEnd = new DateOnly(month.Year, 12, 1) };
        var variances = await Query<VarianceRow>(Scoped + """
            SELECT sp.PropertyCode, @month AS MonthStartDate, x.CategoryCode, SUM(x.Actual) AS Actual, SUM(x.Budget) AS Budget
            FROM(SELECT a.PropertyKey, a.CategoryCode, a.Amount AS Actual, CAST(0 AS DECIMAL(19,4)) AS Budget FROM sem.fnFinanceActuals(@month, @month) a
                 WHERE a.NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')
                 UNION ALL
                 SELECT b.PropertyKey, b.CategoryCode, 0, b.Amount FROM sem.fnFinanceBudget(@month, @month) b
                 WHERE b.NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')) x
            JOIN sp ON sp.PropertyKey = x.PropertyKey
            GROUP BY sp.PropertyCode, x.CategoryCode
            """, args, ct);
        var baseYear = await Query<BaseYearRow>(Scoped + """
            SELECT sp.PropertyCode, f.Revenue, f.Expense, f.Payroll, f.Utilities, ISNULL(o.PhysicalOccupiedBeds, 0) AS OccupiedBeds, ISNULL(o.RentableBeds, 0) AS RentableBeds
            FROM(SELECT a.PropertyKey,
                        SUM(CASE a.NoiClassCode WHEN N'REVENUE' THEN a.Amount WHEN N'CONTRA_REVENUE' THEN -a.Amount ELSE 0 END) AS Revenue,
                        SUM(CASE a.NoiClassCode WHEN N'OPERATING_EXPENSE' THEN a.Amount ELSE 0 END) AS Expense,
                        SUM(CASE WHEN a.NoiClassCode = N'OPERATING_EXPENSE' AND a.CategoryCode = N'PAYROLL' THEN a.Amount ELSE 0 END) AS Payroll,
                        SUM(CASE WHEN a.NoiClassCode = N'OPERATING_EXPENSE' AND a.CategoryCode = N'UTILITIES' THEN a.Amount ELSE 0 END) AS Utilities
                 FROM sem.fnFinanceActuals(@from, @month) a GROUP BY a.PropertyKey) f
            JOIN sp ON sp.PropertyKey = f.PropertyKey
            LEFT JOIN sem.fnOccupancyInventoryAsOf(@AsOf) o ON o.PropertyKey = f.PropertyKey
            """, args, ct);
        var plan = await Query<PlanLineRow>(Scoped + """
            SELECT x.SourceCode, x.MonthStartDate, x.NoiClassCode, x.CategoryCode, SUM(x.Amount) AS Amount
            FROM(SELECT N'ACTUAL' AS SourceCode, a.PropertyKey, a.MonthStartDate, a.NoiClassCode, a.CategoryCode, a.Amount FROM sem.fnFinanceActuals(@yearStart, @month) a
                 UNION ALL SELECT N'BUDGET', b.PropertyKey, b.MonthStartDate, b.NoiClassCode, b.CategoryCode, b.Amount FROM sem.fnFinanceBudget(@yearStart, @yearEnd) b
                 UNION ALL SELECT N'FORECAST', c.PropertyKey, c.MonthStartDate, c.NoiClassCode, c.CategoryCode, c.Amount FROM sem.fnFinanceForecast(@yearStart, @yearEnd) c) x
            JOIN sp ON sp.PropertyKey = x.PropertyKey
            WHERE x.NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')
            GROUP BY x.SourceCode, x.MonthStartDate, x.NoiClassCode, x.CategoryCode
            """, args, ct);
        return new CloseFacts(tasks, variances, baseYear, plan);
    }

    public async Task<PeopleFacts> PeopleAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var positions = await Query<StaffPositionRow>(Scoped + """
            SELECT sp.PropertyCode, s.RoleCode, s.BudgetedFte, s.FilledFte FROM dw.FactStaffPosition s JOIN sp ON sp.PropertyKey = s.PropertyKey
            """, args, ct);
        var weeks = await Query<StaffWeekRow>(Scoped + """
            SELECT sp.PropertyCode, w.RoleCode, w.WeekStartDate, w.ScheduledHours, w.OvertimeHours, w.WorkItems
            FROM dw.FactStaffWeek w JOIN sp ON sp.PropertyKey = w.PropertyKey WHERE w.WeekStartDate <= @AsOf
            """, args, ct);
        var thisMonth = new DateOnly(scope.AsOf.Year, scope.AsOf.Month, 1);
        var payroll = await Query<PayrollRow>(Scoped + """
            SELECT sp.PropertyCode, SUM(x.Actual) AS Actual, SUM(x.Budget) AS Budget
            FROM(SELECT a.PropertyKey, a.Amount AS Actual, CAST(0 AS DECIMAL(19,4)) AS Budget FROM sem.fnFinanceActuals(@from, @to) a WHERE a.CategoryCode = N'PAYROLL'
                 UNION ALL SELECT b.PropertyKey, 0, b.Amount FROM sem.fnFinanceBudget(@from, @to) b WHERE b.CategoryCode = N'PAYROLL') x
            JOIN sp ON sp.PropertyKey = x.PropertyKey GROUP BY sp.PropertyCode
            """, new { scope.UserKey, scope.Now, scope.AsOf, scope.PropertyId, from = thisMonth.AddMonths(-12), to = thisMonth.AddMonths(-1) }, ct);
        return new PeopleFacts(positions, weeks, payroll);
    }

    public async Task<RiskFacts> RiskAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var incidents = await Query<IncidentRow>(Scoped + """
            SELECT i.IncidentCode, sp.PropertyCode, i.IncidentDate, i.CategoryCode, i.SeverityCode FROM dw.FactSafetyIncident i JOIN sp ON sp.PropertyKey = i.PropertyKey
            WHERE i.IncidentDate > @YearAgo AND i.IncidentDate <= @AsOf
            """, args, ct);
        var inspections = await Query<InspectionRow>(Scoped + """
            SELECT i.InspectionCode, sp.PropertyCode, i.InspectionTypeCode, i.DueDate, i.CompletedDate, i.ResultCode FROM dw.FactSafetyInspection i JOIN sp ON sp.PropertyKey = i.PropertyKey
            WHERE i.DueDate >= @TwoYearsAgo
            """, args, ct);
        var policies = await Query<PolicyRow>(Scoped + """
            SELECT k.PolicyCode, sp.PropertyCode, k.CoverCode, k.AnnualPremium, k.LimitAmount, k.ExpiryDate FROM dw.FactInsurancePolicy k JOIN sp ON sp.PropertyKey = k.PropertyKey
            """, args, ct);
        var claims = await Query<ClaimRow>(Scoped + """
            SELECT c.ClaimDate, c.Amount, c.ClaimStatusCode FROM dw.FactInsuranceClaim c
            JOIN dw.FactInsurancePolicy k ON k.InsurancePolicyKey = c.InsurancePolicyKey JOIN sp ON sp.PropertyKey = k.PropertyKey WHERE c.ClaimDate <= @AsOf
            """, args, ct);
        var risks = await Query<RiskItemRow>(Scoped + """
            SELECT r.RiskCode, sp.PropertyCode, r.Title, r.Likelihood, r.Impact, r.OwnerRoleCode, r.NextReviewDate FROM dw.FactRiskItem r JOIN sp ON sp.PropertyKey = r.PropertyKey
            """, args, ct);
        return new RiskFacts(incidents, inspections, policies, claims, risks);
    }

    public async Task<bool> InsertAsync(ReviewScope scope, NewReviewRecord record, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var v = record.Values;
        try
        {
            var rows = await c.ExecuteAsync(new CommandDefinition("""
                INSERT INTO app.ReviewRecord(ReviewCode, KindCode, PropertyKey, ProjectKey, SubjectCode, Title, Amount, SecondAmount, ThirdAmount, FourthAmount, FifthAmount, TargetDate, ChoiceCode, Note,
                                             StatusCode, RequestedByUserKey, RequestedDate, UpdatedAtUtc)
                SELECT @ReviewCode, @KindCode, p.PropertyKey, pr.ProjectKey, @SubjectCode, LEFT(@Title, 160), @Amount, @SecondAmount, @ThirdAmount, @FourthAmount, @FifthAmount, @TargetDate, @Choice, @Note,
                       @StatusCode, @UserKey, @AsOf, @Now
                FROM (VALUES(1)) one(x)
                LEFT JOIN dw.DimProperty p ON @ProjectId IS NULL AND p.PublicId = @PropertyId
                     AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@UserKey, @Now) a WHERE a.PropertyKey = p.PropertyKey)
                LEFT JOIN dw.DimProject pr ON pr.PublicId = @ProjectId
                     AND EXISTS(SELECT 1 FROM app.fnAllowedProject(@UserKey, @Now) j WHERE j.ProjectKey = pr.ProjectKey)
                WHERE p.PropertyKey IS NOT NULL OR pr.ProjectKey IS NOT NULL
                """, new
                {
                    record.ReviewCode, record.KindCode, record.PropertyId, record.ProjectId, record.SubjectCode, record.Title, v.Amount, v.SecondAmount, v.ThirdAmount, v.FourthAmount, v.FifthAmount, v.TargetDate,
                    v.Choice, v.Note, record.StatusCode, scope.UserKey, scope.AsOf, scope.Now,
                }, cancellationToken: ct));
            return rows == 1;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return false;
        }
    }

    public async Task<bool> TransitionAsync(ReviewScope scope, Guid recordId, IReadOnlyList<string> from, string to, bool secondPerson, ReviewValues values, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ReviewRecord SET StatusCode = @to, Note = COALESCE(@Note, Note), SecondAmount = COALESCE(@SecondAmount, SecondAmount),
                   ThirdAmount = COALESCE(@ThirdAmount, ThirdAmount),
                   ReviewedByUserKey = CASE WHEN @to = N'REVIEWED' THEN @UserKey ELSE ReviewedByUserKey END,
                   DecidedByUserKey = CASE WHEN @to IN(N'APPROVED', N'REJECTED', N'DONE') THEN @UserKey ELSE NULL END,
                   DecidedDate = CASE WHEN @to IN(N'APPROVED', N'REJECTED', N'DONE') THEN @AsOf ELSE NULL END, UpdatedAtUtc = @Now
            WHERE PublicId = @recordId AND StatusCode IN @from AND (@secondPerson = 0 OR RequestedByUserKey <> @UserKey)
            """, new { to, from, recordId, secondPerson, values.Note, values.SecondAmount, values.ThirdAmount, scope.UserKey, scope.AsOf, scope.Now }, cancellationToken: ct));
        return rows == 1;
    }
}
