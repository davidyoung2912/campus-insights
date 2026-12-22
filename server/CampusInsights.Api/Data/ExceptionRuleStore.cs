using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ExceptionRuleRow
{
    public string RuleCode { get; set; } = "";
    public string RuleName { get; set; } = "";
    public string RuleKindCode { get; set; } = "";
    public string ExceptionTypeCode { get; set; } = "";
    public string? MetricCode { get; set; }
    public string? DatasetCode { get; set; }
    public string SeverityCode { get; set; } = "";
    public decimal ThresholdValue { get; set; }
    public bool IsEnabled { get; set; }
    public int OpenExceptions { get; set; }
    public int RaisedExceptions { get; set; }
    public DateTime? LastRaisedAtUtc { get; set; }
}

/// <summary>Reads rules, applies threshold changes, observes every active property for one rule kind and raises exceptions. The rules run for the system, not for a user: they see every property, and what they raise is then seen through each reader's scope like any other exception.</summary>
public interface IExceptionRuleStore
{
    Task<IReadOnlyList<ExceptionRuleRow>> RulesAsync(CancellationToken ct);
    Task<bool> UpdateRuleAsync(string ruleCode, bool? isEnabled, decimal? threshold, string? severity, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<RuleObservation>> ObserveAsync(string kind, string? datasetCode, DateOnly asOf, CancellationToken ct);
    /// <summary>Inserts the exception unless the rule has already raised one for this property and month. Returns its public id, or null for a duplicate (or an unknown rule or property).</summary>
    Task<Guid?> RaiseAsync(string ruleCode, string exceptionCode, RaisedException e, DateOnly period, DateTime now, CancellationToken ct);
    /// <summary>Active people holding one of the roles today, with each of the given properties their scope includes.</summary>
    Task<IReadOnlyList<NoticeRecipient>> RecipientsAsync(IReadOnlyList<string> roleCodes, IReadOnlyList<Guid> propertyIds, DateTime now, CancellationToken ct);
    Task NotifyAsync(IReadOnlyList<ExceptionNotice> notices, DateTime now, CancellationToken ct);
}

public sealed class DapperExceptionRuleStore(IDbConnectionFactory db, ICommHub hub) : IExceptionRuleStore
{
    public async Task<IReadOnlyList<ExceptionRuleRow>> RulesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<ExceptionRuleRow>(new CommandDefinition("""
            SELECT r.RuleCode, r.RuleName, r.RuleKindCode, r.ExceptionTypeCode, r.MetricCode, r.DatasetCode, r.SeverityCode, r.ThresholdValue, r.IsEnabled,
                   COALESCE(x.OpenExceptions, 0) AS OpenExceptions, COALESCE(x.RaisedExceptions, 0) AS RaisedExceptions, x.LastRaisedAtUtc
            FROM ops.ExceptionRule r
            OUTER APPLY(SELECT SUM(CASE WHEN e.StatusCode IN (N'OPEN', N'IN_PROGRESS') THEN 1 ELSE 0 END) AS OpenExceptions, COUNT(*) AS RaisedExceptions, MAX(e.DetectedAtUtc) AS LastRaisedAtUtc
                        FROM app.Exception e WHERE e.ExceptionRuleKey = r.ExceptionRuleKey) x
            ORDER BY r.RuleCode
            """, cancellationToken: ct))).ToList();
        foreach (var r in rows) if (r.LastRaisedAtUtc is { } t) r.LastRaisedAtUtc = DateTime.SpecifyKind(t, DateTimeKind.Utc);
        return rows;
    }

    public async Task<bool> UpdateRuleAsync(string ruleCode, bool? isEnabled, decimal? threshold, string? severity, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE ops.ExceptionRule SET IsEnabled = COALESCE(@isEnabled, IsEnabled), ThresholdValue = COALESCE(@threshold, ThresholdValue),
                   SeverityCode = COALESCE(@severity, SeverityCode), UpdatedAtUtc = @now
            WHERE RuleCode = @ruleCode
            """, new { ruleCode, isEnabled, threshold, severity, now }, cancellationToken: ct));
        return rows == 1;
    }

    public async Task<IReadOnlyList<RuleObservation>> ObserveAsync(string kind, string? datasetCode, DateOnly asOf, CancellationToken ct)
    {
        var asOfDate = asOf.ToDateTime(TimeOnly.MinValue);
        var monthStart = new DateTime(asOf.Year, asOf.Month, 1);
        var args = new
        {
            asOfDate, monthStart, yearStart = new DateTime(asOf.Year, 1, 1), recentFrom = monthStart.AddMonths(-3), earlierFrom = monthStart.AddMonths(-9),
            critical = FacilitiesParameters.CriticalSlaDays, high = FacilitiesParameters.HighSlaDays,
        };
        await using var c = await db.OpenAsync(ct);
        switch (kind)
        {
            case ExceptionRules.OccupancyBelow:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode, CAST(o.PhysicalOccupiedBeds AS DECIMAL(19,4)) AS Numerator,
                           CAST(o.RentableBeds AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM sem.fnOccupancyInventoryAsOf(@asOfDate) o JOIN dw.DimProperty p ON p.PropertyKey = o.PropertyKey
                    """, new { asOfDate }, cancellationToken: ct))).ToList();
            case ExceptionRules.PastDueAbove:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, x.CurrencyCode, x.Delinquent AS Numerator, x.OpenBalance AS Denominator, x.Delinquent AS Exposure
                    FROM(SELECT r.PropertyKey, r.CurrencyCode, SUM(r.OpenBalance) AS OpenBalance,
                                SUM(CASE WHEN r.AgingBucketCode IN (N'31_60', N'61_90', N'90_PLUS') THEN r.OpenBalance ELSE 0 END) AS Delinquent
                         FROM sem.fnReceivablesAsOf(@asOfDate) r GROUP BY r.PropertyKey, r.CurrencyCode) x
                    JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey
                    """, new { asOfDate }, cancellationToken: ct))).ToList();
            case ExceptionRules.OverdueWorkOrdersAbove:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode, CAST(SUM(b.OverdueCount) AS DECIMAL(19,4)) AS Numerator,
                           CAST(NULL AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM sem.fnWorkOrderBacklog(@asOfDate, @critical, @high, @medium, @low) b JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
                    GROUP BY p.PublicId, p.PropertyName
                    """, new { asOfDate, critical = FacilitiesParameters.CriticalSlaDays, high = FacilitiesParameters.HighSlaDays, medium = FacilitiesParameters.MediumSlaDays, low = FacilitiesParameters.LowSlaDays },
                    cancellationToken: ct))).ToList();
            case ExceptionRules.DatasetStatusAtLeast:
                // A dataset has no property of its own: every active property reads it, so each gets the exception (deduplicated by rule, property and month).
                var status = await c.QuerySingleOrDefaultAsync<string>(new CommandDefinition("SELECT DataStatusCode FROM ops.DatasetRefresh WHERE DatasetCode = @datasetCode", new { datasetCode }, cancellationToken: ct));
                if (status is null) return [];
                var rank = DataOps.Rank(status);
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode, CAST(@rank AS DECIMAL(19,4)) AS Numerator,
                           CAST(NULL AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM dw.DimProperty p WHERE p.IsActive = 1
                    """, new { rank }, cancellationToken: ct))).ToList();
            case ExceptionRules.TurnsAtRiskAbove:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode, CAST(x.Found AS DECIMAL(19,4)) AS Numerator,
                           CAST(NULL AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM(SELECT i.PropertyKey, COUNT(*) AS Found FROM app.TurnBoardItem i
                         WHERE i.StageCode <> N'READY' AND DATEDIFF(DAY, @asOfDate, i.MoveInDate)
                               < @perStage * CASE i.StageCode WHEN N'INSPECT' THEN 6 WHEN N'REPAIR' THEN 5 WHEN N'PAINT' THEN 4 WHEN N'CLEAN' THEN 3 WHEN N'FURNISH' THEN 2 ELSE 1 END
                         GROUP BY i.PropertyKey) x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey
                    """, new { asOfDate, perStage = TurnParameters.DaysPerStage }, cancellationToken: ct))).ToList();
            case ExceptionRules.PreventiveOverdueAbove:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode, CAST(x.Found AS DECIMAL(19,4)) AS Numerator,
                           CAST(NULL AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM(SELECT e.PropertyKey, COUNT(*) AS Found FROM app.PreventiveTask t JOIN dw.DimEquipment e ON e.EquipmentKey = t.EquipmentKey
                         WHERE t.CompletedDate IS NULL AND t.DueDate < @asOfDate GROUP BY e.PropertyKey) x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey
                    """, new { asOfDate }, cancellationToken: ct))).ToList();
            case ExceptionRules.BrokenPromisesAbove:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode, CAST(x.Found AS DECIMAL(19,4)) AS Numerator,
                           CAST(NULL AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM(SELECT a.PropertyKey, COUNT(*) AS Found FROM app.CollectionCase k JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = k.ResidentAccountKey
                         WHERE k.PromiseDate < @asOfDate AND k.StageCode <> N'CLOSED'
                           AND EXISTS(SELECT 1 FROM app.ResidentCharge r WHERE r.ResidentAccountKey = k.ResidentAccountKey AND r.DueDate < @asOfDate AND r.Amount - r.PaidAmount - r.WrittenOffAmount > 0)
                         GROUP BY a.PropertyKey) x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey
                    """, new { asOfDate }, cancellationToken: ct))).ToList();
            case ExceptionRules.VendorUninsuredAbove:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode, CAST(x.Found AS DECIMAL(19,4)) AS Numerator,
                           CAST(NULL AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM(SELECT k.PropertyKey, COUNT(*) AS Found FROM dw.FactVendorContract k WHERE k.InsuranceExpiryDate < @asOfDate AND k.EndDate >= @asOfDate GROUP BY k.PropertyKey) x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey
                    """, new { asOfDate }, cancellationToken: ct))).ToList();
            case ExceptionRules.InspectionsOverdueAbove:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode, CAST(x.Found AS DECIMAL(19,4)) AS Numerator,
                           CAST(NULL AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM(SELECT i.PropertyKey, COUNT(*) AS Found FROM dw.FactSafetyInspection i
                         WHERE i.DueDate < @asOfDate AND (i.CompletedDate IS NULL OR i.CompletedDate > @asOfDate) GROUP BY i.PropertyKey) x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey
                    """, new { asOfDate }, cancellationToken: ct))).ToList();
            case ExceptionRules.VacantPositionsAbove:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode, CAST(x.Found AS DECIMAL(19,4)) AS Numerator,
                           CAST(NULL AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM(SELECT s.PropertyKey, SUM(s.BudgetedFte - s.FilledFte) AS Found FROM dw.FactStaffPosition s GROUP BY s.PropertyKey) x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey
                    """, new { asOfDate }, cancellationToken: ct))).ToList();
            case ExceptionRules.CovenantHeadroomBelow:
                return (await c.QueryAsync<RuleObservation>(new CommandDefinition("""
                    SELECT p.PublicId AS PropertyId, p.PropertyName, CAST(NULL AS CHAR(3)) AS CurrencyCode,
                           CAST(SUM(t.TrailingNoi - l.MinimumDscr * t.TrailingDebtService) AS DECIMAL(19,4)) AS Numerator,
                           CAST(SUM(t.TrailingDebtService) AS DECIMAL(19,4)) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM dw.FactLoan l JOIN dw.DimProperty p ON p.PropertyKey = l.PropertyKey
                    CROSS APPLY(SELECT TOP(1) x.TrailingNoi, x.TrailingDebtService FROM dw.FactCovenantTest x
                                WHERE x.LoanKey = l.LoanKey AND x.TestDate <= @asOfDate ORDER BY x.TestDate DESC) t
                    GROUP BY p.PublicId, p.PropertyName
                    """, new { asOfDate }, cancellationToken: ct))).ToList();
            case ExceptionRules.BudgetCommittedAbove:
                return await Observed(c, """
                    SELECT x.PropertyKey, SUM(x.Used) AS Numerator, SUM(x.Budget) AS Denominator, CAST(NULL AS DECIMAL(19,4)) AS Exposure
                    FROM(SELECT b.PropertyKey, b.BudgetAmount AS Budget, CAST(0 AS DECIMAL(19,4)) AS Used FROM dw.FactCategoryBudget b WHERE b.FiscalYear = YEAR(@asOfDate)
                         UNION ALL SELECT i.PropertyKey, 0, i.Amount FROM dw.FactVendorInvoice i WHERE i.PurchaseOrderKey IS NOT NULL AND i.ReceivedDate BETWEEN @yearStart AND @asOfDate
                         UNION ALL SELECT o.PropertyKey, 0, o.Amount FROM dw.FactPurchaseOrder o WHERE o.OrderDate BETWEEN @yearStart AND @asOfDate
                              AND NOT EXISTS(SELECT 1 FROM dw.FactVendorInvoice i WHERE i.PurchaseOrderKey = o.PurchaseOrderKey AND i.ReceivedDate <= @asOfDate)) x
                    GROUP BY x.PropertyKey
                    """, args, ct);
            case ExceptionRules.ContractsUnreviewedAbove:
                return await Observed(c, """
                    SELECT k.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(k.AnnualValue) AS Exposure FROM dw.FactVendorContract k
                    WHERE k.EndDate >= @asOfDate AND k.EndDate <= DATEADD(DAY, 120, @asOfDate)
                      AND NOT EXISTS(SELECT 1 FROM app.ReviewRecord r WHERE r.ReviewCode = N'contracts' AND r.KindCode = N'CONTRACT_RENEWAL' AND r.SubjectCode = k.ContractCode)
                    GROUP BY k.PropertyKey
                    """, args, ct);
            case ExceptionRules.DuplicateInvoicesAbove:
                return await Observed(c, """
                    SELECT i.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(i.Amount) AS Exposure FROM dw.FactVendorInvoice i
                    WHERE i.ReceivedDate <= @asOfDate
                      AND EXISTS(SELECT 1 FROM dw.FactVendorInvoice o WHERE o.VendorKey = i.VendorKey AND o.VendorReference = i.VendorReference AND o.VendorInvoiceKey <> i.VendorInvoiceKey AND o.ReceivedDate <= @asOfDate)
                      AND NOT EXISTS(SELECT 1 FROM app.ReviewRecord r WHERE r.ReviewCode = N'contracts' AND r.KindCode = N'INVOICE_CHECK' AND r.SubjectCode = i.InvoiceCode)
                    GROUP BY i.PropertyKey
                    """, args, ct);
            case ExceptionRules.NewSupplyAbove:
                return await Observed(c, """
                    SELECT pp.PropertyKey, SUM(s.Beds) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.DimProperty pp
                    JOIN dw.FactSupplyPipeline s ON s.CampusKey = pp.PrimaryCampusKey
                    WHERE s.DistanceKm <= 1.5 AND s.SourceDate <= @asOfDate AND s.DeliveryYear >= YEAR(@asOfDate) GROUP BY pp.PropertyKey
                    """, args, ct);
            case ExceptionRules.EnrolmentChangeBelow:
                return await Observed(c, """
                    SELECT pp.PropertyKey, n.Enrolment - t.Enrolment AS Numerator, t.Enrolment AS Denominator, NULL AS Exposure FROM dw.DimProperty pp
                    CROSS APPLY(SELECT TOP(1) e.FallYear, e.Enrolment FROM dw.FactCampusEnrolment e WHERE e.CampusKey = pp.PrimaryCampusKey AND e.SourceDate <= @asOfDate ORDER BY e.FallYear DESC) n
                    JOIN dw.FactCampusEnrolment t ON t.CampusKey = pp.PrimaryCampusKey AND t.FallYear = n.FallYear - 1
                    """, args, ct);
            case ExceptionRules.NoTourSpendAbove:
                return await Observed(c, """
                    SELECT k.PropertyKey, SUM(k.Spend) AS Numerator, NULL AS Denominator, SUM(k.Spend) AS Exposure FROM dw.FactCampaign k
                    WHERE k.StartDate <= @asOfDate AND k.EndDate >= @asOfDate AND k.Tours = 0 GROUP BY k.PropertyKey
                    """, args, ct);
            case ExceptionRules.ScoreDropAbove:
                return await Observed(c, """
                    SELECT y.PropertyKey, CAST(y.EarlierSum AS DECIMAL(19,4)) * y.RecentCount - CAST(y.RecentSum AS DECIMAL(19,4)) * y.EarlierCount AS Numerator,
                           CAST(y.RecentCount AS DECIMAL(19,4)) * y.EarlierCount AS Denominator, NULL AS Exposure
                    FROM(SELECT s.PropertyKey,
                                SUM(CASE WHEN s.MonthStartDate >= @recentFrom THEN s.ScoreSum ELSE 0 END) AS RecentSum, SUM(CASE WHEN s.MonthStartDate >= @recentFrom THEN s.ResponseCount ELSE 0 END) AS RecentCount,
                                SUM(CASE WHEN s.MonthStartDate < @recentFrom THEN s.ScoreSum ELSE 0 END) AS EarlierSum, SUM(CASE WHEN s.MonthStartDate < @recentFrom THEN s.ResponseCount ELSE 0 END) AS EarlierCount
                         FROM dw.FactResidentSurvey s WHERE s.MonthStartDate >= @earlierFrom AND s.MonthStartDate < @monthStart GROUP BY s.PropertyKey) y
                    """, args, ct);
            case ExceptionRules.DebtMaturingAbove:
                return await Observed(c, """
                    SELECT l.PropertyKey, SUM(l.Balance) AS Numerator, NULL AS Denominator, SUM(l.Balance) AS Exposure FROM dw.FactLoan l
                    WHERE l.MaturityDate <= DATEADD(MONTH, 18, @asOfDate) GROUP BY l.PropertyKey
                    """, args, ct);
            case ExceptionRules.ConcessionOverCapAbove:
                return await Observed(c, """
                    SELECT x.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM app.ConcessionProgram x
                    WHERE x.StatusCode = N'ACTIVE' AND x.BedsUsed > x.BedCap GROUP BY x.PropertyKey
                    """, args, ct);
            case ExceptionRules.CollectionRateBelow:
                return await Observed(c, """
                    SELECT r.PropertyKey, SUM(CASE WHEN r.PaidDate <= @asOfDate THEN r.PaidAmount ELSE 0 END) AS Numerator, SUM(r.Amount - r.WrittenOffAmount) AS Denominator, NULL AS Exposure
                    FROM app.ResidentCharge r WHERE r.DueDate >= DATEADD(MONTH, -2, @monthStart) AND r.DueDate < DATEADD(MONTH, -1, @monthStart) GROUP BY r.PropertyKey
                    """, args, ct);
            case ExceptionRules.RollTo60Above:
                return await Observed(c, """
                    SELECT n.PropertyKey, n.Balance - t.Balance AS Numerator, t.Balance AS Denominator, NULL AS Exposure
                    FROM(SELECT r.PropertyKey, SUM(r.OpenBalance) AS Balance FROM sem.fnReceivablesAsOf(@asOfDate) r WHERE r.AgingBucketCode = N'31_60' GROUP BY r.PropertyKey) n
                    JOIN(SELECT r.PropertyKey, SUM(r.OpenBalance) AS Balance FROM sem.fnReceivablesAsOf(DATEADD(MONTH, -1, @asOfDate)) r WHERE r.AgingBucketCode = N'31_60' GROUP BY r.PropertyKey) t
                      ON t.PropertyKey = n.PropertyKey
                    """, args, ct);
            case ExceptionRules.TurnsStuckAbove:
                return await Observed(c, """
                    SELECT i.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM app.TurnBoardItem i
                    WHERE i.StageCode <> N'READY' AND i.StageEnteredDate < DATEADD(DAY, -4, @asOfDate) AND i.MoveOutDate <= @asOfDate GROUP BY i.PropertyKey
                    """, args, ct);
            case ExceptionRules.TurnFailuresAbove:
                return await Observed(c, """
                    SELECT i.PropertyKey, SUM(CASE WHEN i.FailedInspections > 0 THEN 1 ELSE 0 END) AS Numerator, COUNT(*) AS Denominator, NULL AS Exposure FROM app.TurnBoardItem i
                    WHERE i.MoveOutDate <= @asOfDate GROUP BY i.PropertyKey
                    """, args, ct);
            case ExceptionRules.RepeatFailuresAbove:
                return await Observed(c, """
                    SELECT y.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure
                    FROM(SELECT w.PropertyKey, w.UnitKey, w.CategoryCode FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey = w.OpenedDateKey
                         WHERE w.UnitKey IS NOT NULL AND w.StatusCode <> N'CANCELLED' AND d.DateValue > DATEADD(DAY, -90, @asOfDate) AND d.DateValue <= @asOfDate
                         GROUP BY w.PropertyKey, w.UnitKey, w.CategoryCode HAVING COUNT(*) >= 3) y
                    GROUP BY y.PropertyKey
                    """, args, ct);
            case ExceptionRules.LeadsUnansweredAbove:
                return await Observed(c, """
                    SELECT p.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactProspect p JOIN dw.DimDate d ON d.DateKey = p.FirstInquiryDateKey
                    WHERE d.DateValue > DATEADD(DAY, -90, @asOfDate) AND d.DateValue < @asOfDate
                      AND EXISTS(SELECT 1 FROM dw.FactLeadContact c WHERE c.ProspectKey = p.ProspectKey AND c.DirectionCode = N'IN')
                      AND NOT EXISTS(SELECT 1 FROM dw.FactLeadContact c WHERE c.ProspectKey = p.ProspectKey AND c.DirectionCode = N'OUT' AND c.ContactAtUtc < DATEADD(DAY, 1, CONVERT(datetime2, @asOfDate)))
                      AND NOT EXISTS(SELECT 1 FROM dw.FactLeadLoss x WHERE x.ProspectKey = p.ProspectKey AND x.LostDate <= @asOfDate)
                    GROUP BY p.PropertyKey
                    """, args, ct);
            case ExceptionRules.RenewalsLapsedAbove:
                return await Observed(c, """
                    SELECT o.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactRenewalOffer o
                    WHERE o.DeadlineDate < @asOfDate AND o.DeadlineDate > DATEADD(DAY, -60, @asOfDate) AND (o.ResponseDate IS NULL OR o.ResponseDate > @asOfDate)
                    GROUP BY o.PropertyKey
                    """, args, ct);
            case ExceptionRules.RentUnbilledAbove:
                return await Observed(c, """
                    SELECT l.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(c.ChargeAmount) AS Exposure FROM dw.FactLeaseAgreement l
                    JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.StartDate <= @asOfDate AND t.StartDate > DATEADD(YEAR, -1, @asOfDate)
                    JOIN dw.FactLeaseChargeSchedule c ON c.LeaseKey = l.LeaseKey AND c.ChargeTypeCode = N'BASE_RENT'
                    JOIN dw.DimDate d ON d.DateKey = c.ChargeDateKey AND d.DateValue <= @asOfDate
                    WHERE l.LeaseStatusCode <> N'CANCELLED' AND NOT EXISTS(SELECT 1 FROM dw.FactLeaseBilling b WHERE b.LeaseKey = l.LeaseKey AND b.ChargeDate = d.DateValue)
                    GROUP BY l.PropertyKey
                    """, args, ct);
            case ExceptionRules.ChecksStaleAbove:
                return await Observed(c, """
                    SELECT k.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactApplicationCheck k
                    WHERE k.RequestedDate < DATEADD(DAY, -14, @asOfDate) AND (k.CompletedDate IS NULL OR k.CompletedDate > @asOfDate)
                    GROUP BY k.PropertyKey
                    """, args, ct);
            case ExceptionRules.ArrivalsUnconfirmedAbove:
                return await Observed(c, """
                    SELECT l.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactLeaseAgreement l
                    JOIN dw.DimDate x ON x.DateKey = l.ExecutedDateKey AND x.DateValue <= @asOfDate
                    JOIN dw.DimDate s ON s.DateKey = l.LeaseStartDateKey AND s.DateValue > @asOfDate AND s.DateValue <= DATEADD(DAY, 60, @asOfDate)
                    WHERE NOT EXISTS(SELECT 1 FROM dw.FactArrivalConfirmation a WHERE a.LeaseKey = l.LeaseKey AND a.ConfirmedDate <= @asOfDate)
                      AND NOT EXISTS(SELECT 1 FROM dw.FactLeaseChange g WHERE g.LeaseKey = l.LeaseKey AND g.ChangeDate <= @asOfDate AND g.ChangeTypeCode <> N'TRANSFER')
                    GROUP BY l.PropertyKey
                    """, args, ct);
            case ExceptionRules.DepositsOverdueAbove:
                return await Observed(c, """
                    SELECT x.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(x.HeldAmount) AS Exposure FROM dw.FactDeposit x
                    WHERE x.DeadlineDate < @asOfDate AND (x.ReturnedDate IS NULL OR x.ReturnedDate > @asOfDate)
                    GROUP BY x.PropertyKey
                    """, args, ct);
            case ExceptionRules.PaymentsReturnedAbove:
                return await Observed(c, """
                    SELECT x.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(x.PaymentAmount) AS Exposure FROM dw.FactRentPayment x
                    WHERE x.ReturnedAtUtc >= DATEADD(DAY, -30, CONVERT(datetime2, @asOfDate)) AND x.ReturnedAtUtc < DATEADD(DAY, 1, CONVERT(datetime2, @asOfDate))
                    GROUP BY x.PropertyKey
                    """, args, ct);
            case ExceptionRules.AddOnsUnbilledAbove:
                return await Observed(c, """
                    SELECT u.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(i.MonthlyPrice) AS Exposure FROM dw.FactAddOnUse u
                    JOIN dw.FactAddOnInventory i ON i.PropertyKey = u.PropertyKey AND i.KindCode = u.KindCode
                    WHERE u.IsBilled = 0 AND u.IsWaiting = 0 AND u.StartDate <= @asOfDate
                    GROUP BY u.PropertyKey
                    """, args, ct);
            case ExceptionRules.StayConflictsAbove:
                return await Observed(c, """
                    SELECT s.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactShortStay s
                    WHERE s.HeldDate <= @asOfDate AND s.ArrivalDate > @asOfDate AND s.DepartureDate >= DATEFROMPARTS(YEAR(s.ArrivalDate), 8, 1)
                    GROUP BY s.PropertyKey
                    """, args, ct);
            case ExceptionRules.ArrivalSlotsOverAbove:
                return await Observed(c, """
                    SELECT s.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactArrivalSlot s
                    WHERE s.SlotStart >= CONVERT(datetime2, @asOfDate)
                      AND (SELECT COUNT(*) FROM dw.FactArrival a WHERE a.PropertyKey = s.PropertyKey AND a.SlotStart = s.SlotStart AND a.BookedDate <= @asOfDate) > s.Capacity
                    GROUP BY s.PropertyKey
                    """, args, ct);
            case ExceptionRules.TaxAppealsClosingAbove:
                return await Observed(c, """
                    SELECT t.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(t.AssessedValue * t.TaxRate) AS Exposure FROM dw.FactTaxAssessment t
                    WHERE t.NoticeDate <= @asOfDate AND t.AppealDeadline >= @asOfDate AND t.AppealDeadline <= DATEADD(DAY, 30, @asOfDate) AND (t.FiledDate IS NULL OR t.FiledDate > @asOfDate)
                    GROUP BY t.PropertyKey
                    """, args, ct);
            case ExceptionRules.ReservesShortAbove:
                return await Observed(c, """
                    SELECT r.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(r.RequiredAmount - r.BalanceAmount) AS Exposure FROM dw.FactReserve r
                    WHERE r.BalanceAmount < r.RequiredAmount AND r.AsOfDate = (SELECT MAX(x.AsOfDate) FROM dw.FactReserve x WHERE x.PropertyKey = r.PropertyKey AND x.ReserveCode = r.ReserveCode AND x.AsOfDate <= @asOfDate)
                    GROUP BY r.PropertyKey
                    """, args, ct);
            case ExceptionRules.DiligenceOverdueAbove:
                return await Observed(c, """
                    SELECT d.AnchorPropertyKey AS PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactDealDiligence i JOIN dw.FactDeal d ON d.DealKey = i.DealKey
                    WHERE i.OpenedDate <= @asOfDate AND i.DueDate < @asOfDate AND (i.CompletedDate IS NULL OR i.CompletedDate > @asOfDate)
                      AND NOT EXISTS(SELECT 1 FROM dw.FactDealStage s WHERE s.DealKey = d.DealKey AND s.EnteredDate <= @asOfDate AND s.StageCode IN(N'CLOSED', N'DROPPED'))
                    GROUP BY d.AnchorPropertyKey
                    """, args, ct);
            case ExceptionRules.ServiceMeasuresMissedAbove:
                return await Observed(c, """
                    SELECT a.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(r.Deduction) AS Exposure FROM dw.FactServiceResult r JOIN dw.FactAgreement a ON a.AgreementKey = r.AgreementKey
                    WHERE r.Deduction > 0 AND r.MonthStart = DATEADD(MONTH, -1, DATEFROMPARTS(YEAR(@asOfDate), MONTH(@asOfDate), 1))
                    GROUP BY a.PropertyKey
                    """, args, ct);
            case ExceptionRules.ContinuityLapsedAbove:
                return await Observed(c, """
                    SELECT c.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactContinuityPlan c
                    WHERE c.PlanReviewedDate IS NULL OR c.PlanReviewedDate < DATEADD(DAY, -365, @asOfDate) OR c.LastDrillDate IS NULL OR c.LastDrillDate < DATEADD(DAY, -182, @asOfDate)
                    GROUP BY c.PropertyKey
                    """, args, ct);
            case ExceptionRules.EnergyFilingsOverdueAbove:
                return await Observed(c, """
                    SELECT e.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactEnergyYear e
                    WHERE e.FilingDueDate < @asOfDate AND (e.FiledDate IS NULL OR e.FiledDate > @asOfDate) AND e.CalendarYear < YEAR(@asOfDate)
                    GROUP BY e.PropertyKey
                    """, args, ct);
            case ExceptionRules.LicencesExpiredAbove:
                return await Observed(c, """
                    SELECT l.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactLicence l
                    WHERE l.ExpiryDate < @asOfDate AND l.IssuedDate = (SELECT MAX(x.IssuedDate) FROM dw.FactLicence x WHERE x.PropertyKey = l.PropertyKey AND x.TypeCode = l.TypeCode AND x.IssuedDate <= @asOfDate)
                    GROUP BY l.PropertyKey
                    """, args, ct);
            case ExceptionRules.UnitIssuesLateAbove:
                return await Observed(c, """
                    SELECT i.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactUnitIssue i
                    WHERE i.ReportedDate < DATEADD(DAY, -14, @asOfDate) AND (i.ClearedDate IS NULL OR i.ClearedDate > @asOfDate)
                    GROUP BY i.PropertyKey
                    """, args, ct);
            case ExceptionRules.OpeningItemsLateAbove:
                return await Observed(c, """
                    SELECT o.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactOpeningItem i JOIN dw.FactOpening o ON o.OpeningKey = i.OpeningKey
                    CROSS APPLY(SELECT TOP 1 x.ForecastDate FROM dw.FactOpeningForecast x WHERE x.OpeningItemKey = i.OpeningItemKey AND x.ForecastOn <= @asOfDate ORDER BY x.ForecastOn DESC) f
                    WHERE f.ForecastDate > i.PlannedDate AND (i.CompletedDate IS NULL OR i.CompletedDate > @asOfDate)
                    GROUP BY o.PropertyKey
                    """, args, ct);
            case ExceptionRules.ListingsMissingFeesAbove:
                return await Observed(c, """
                    SELECT c.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactListingCheck c
                    WHERE c.CheckedDate = (SELECT MAX(x.CheckedDate) FROM dw.FactListingCheck x WHERE x.PropertyKey = c.PropertyKey AND x.ChannelCode = c.ChannelCode AND x.CheckedDate <= @asOfDate)
                      AND c.MandatoryShown < (SELECT COUNT(*) FROM dw.FactFee f WHERE f.PropertyKey = c.PropertyKey AND f.IsMandatory = 1)
                    GROUP BY c.PropertyKey
                    """, args, ct);
            case ExceptionRules.RequestsUnrepliedAbove:
                return await Observed(c, """
                    SELECT r.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactServiceRequest r
                    WHERE r.OpenedAtUtc < DATEADD(HOUR, -8, DATEADD(DAY, 1, CAST(@asOfDate AS DATETIME2))) AND r.OpenedAtUtc >= DATEADD(YEAR, -1, CAST(@asOfDate AS DATETIME2))
                      AND (r.FirstReplyAtUtc IS NULL OR r.FirstReplyAtUtc >= DATEADD(DAY, 1, CAST(@asOfDate AS DATETIME2)))
                    GROUP BY r.PropertyKey
                    """, args, ct);
            case ExceptionRules.ProgrammeThinAbove:
                return await Observed(c, """
                    SELECT e.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, SUM(e.ActualCost) AS Exposure FROM dw.FactProgrammeEvent e
                    WHERE e.EventDate <= @asOfDate AND e.EventDate > DATEADD(YEAR, -1, @asOfDate) AND e.ActualCost > 0 AND e.Attendance < 15
                    GROUP BY e.PropertyKey
                    """, args, ct);
            case ExceptionRules.LowReviewsUnansweredAbove:
                return await Observed(c, """
                    SELECT r.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactPublicReview r
                    WHERE r.Stars <= 2 AND r.PostedDate <= @asOfDate AND r.PostedDate > DATEADD(DAY, -90, @asOfDate) AND (r.RespondedDate IS NULL OR r.RespondedDate > @asOfDate)
                    GROUP BY r.PropertyKey
                    """, args, ct);
            case ExceptionRules.NetworkBreachDaysAbove:
                return await Observed(c, """
                    SELECT d.PropertyKey, COUNT(DISTINCT d.ServiceDate) AS Numerator, NULL AS Denominator, COUNT(DISTINCT d.ServiceDate) * MAX(s.CreditPerDay) AS Exposure
                    FROM dw.FactNetworkDay d JOIN dw.FactNetworkService s ON s.PropertyKey = d.PropertyKey
                    WHERE d.ServiceDate <= @asOfDate AND d.ServiceDate > DATEADD(DAY, -30, @asOfDate) AND d.UptimeShare < s.UptimeTarget
                    GROUP BY d.PropertyKey
                    """, args, ct);
            case ExceptionRules.LiveFobsAbove:
                return await Observed(c, """
                    SELECT k.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactAccessKey k
                    WHERE k.KindCode = N'FOB' AND k.MoveOutDate <= @asOfDate AND (k.DeactivatedDate IS NULL OR k.DeactivatedDate > @asOfDate)
                    GROUP BY k.PropertyKey
                    """, args, ct);
            case ExceptionRules.ServiceWorkLateAbove:
                return await Observed(c, """
                    SELECT w.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactServiceWork w
                    WHERE w.MonthStartDate = DATEADD(MONTH, -1, DATEFROMPARTS(YEAR(@asOfDate), MONTH(@asOfDate), 1)) AND w.ElapsedHours > w.Volume * w.TargetHours
                    GROUP BY w.PropertyKey
                    """, args, ct);
            case ExceptionRules.UrgentPartWaitsAbove:
                return await Observed(c, """
                    SELECT w.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactWaitingWork w
                    WHERE w.IsUrgent = 1 AND w.SinceDate <= @asOfDate AND (w.ResolvedDate IS NULL OR w.ResolvedDate > @asOfDate)
                    GROUP BY w.PropertyKey
                    """, args, ct);
            case ExceptionRules.LargeEventsAheadAbove:
                return await Observed(c, """
                    SELECT p.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactCampusEvent e JOIN dw.DimProperty p ON p.PrimaryCampusKey = e.CampusKey
                    WHERE e.ExpectedCrowd >= 15000 AND e.EventDate >= @asOfDate AND e.EventDate <= DATEADD(DAY, 60, @asOfDate)
                    GROUP BY p.PropertyKey
                    """, args, ct);
            case ExceptionRules.UrgentElectricalAbove:
                return await Observed(c, """
                    SELECT w.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM dw.FactWorkOrder w
                    JOIN dw.DimDate o ON o.DateKey = w.OpenedDateKey LEFT JOIN dw.DimDate d ON d.DateKey = w.CompletedDateKey
                    WHERE w.CategoryCode = N'ELECTRICAL' AND w.PriorityCode IN(N'CRITICAL', N'HIGH') AND w.StatusCode <> N'CANCELLED'
                      AND (d.DateValue IS NULL OR d.DateValue > @asOfDate) AND DATEDIFF(DAY, o.DateValue, @asOfDate) > CASE w.PriorityCode WHEN N'CRITICAL' THEN @critical ELSE @high END
                    GROUP BY w.PropertyKey
                    """, args, ct);
            case ExceptionRules.ResidentRequestsOverdueAbove:
                return await Observed(c, $"""
                    SELECT x.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM ({ResidentItems}) x
                    WHERE x.KindCode IN (N'REQUEST', N'ACKNOWLEDGEMENT') AND x.StatusCode IN (N'CREATED', N'DELIVERED', N'SEEN') AND x.DueOn < @asOfDate
                    GROUP BY x.PropertyKey
                    """, args, ct);
            case ExceptionRules.ResidentDisputesAbove:
                return await Observed(c, $"""
                    SELECT x.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM ({ResidentItems}) x
                    WHERE x.StatusCode = N'DISPUTED' GROUP BY x.PropertyKey
                    """, args, ct);
            case ExceptionRules.ResidentLowPulsesAbove:
                return await Observed(c, $"""
                    SELECT x.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM ({ResidentItems}) x
                    WHERE x.KindCode = N'PULSE' AND x.StatusCode = N'ANSWERED' AND x.Rating <= @lowPulse
                      AND x.IssuedOn > DATEADD(DAY, -@lowWindow, @asOfDate) AND x.IssuedOn <= @asOfDate
                    GROUP BY x.PropertyKey
                    """, new { asOfDate, lowPulse = ResidentCommsParameters.LowPulseRating, lowWindow = ResidentCommsParameters.LowPulseWindowDays }, ct);
            case ExceptionRules.ResidentUrgentUnansweredAbove:
                // An urgent notice only needs reading, so it counts while it is unopened; an urgent request or acknowledgement counts while it has no answer.
                return await Observed(c, $"""
                    SELECT x.PropertyKey, COUNT(*) AS Numerator, NULL AS Denominator, NULL AS Exposure FROM ({ResidentItems}) x
                    WHERE x.CategoryCode = N'URGENT' AND x.StatusCode IN (N'CREATED', N'DELIVERED', N'SEEN') AND (x.KindCode <> N'NOTICE' OR x.StatusCode IN (N'CREATED', N'DELIVERED'))
                      AND x.IssuedOn <= DATEADD(DAY, -@urgentDays, @asOfDate)
                    GROUP BY x.PropertyKey
                    """, new { asOfDate, urgentDays = ResidentCommsParameters.UrgentUnansweredDays }, ct);
            case ExceptionRules.PlansNotSellingAbove:
            case ExceptionRules.PlansSoldEarlyAbove:
                return await FloorPlansAsync(c, kind, asOf, ct);
            default:
                return [];
        }
    }

    /// <summary>Every touchpoint with its property and its dates worked out (a demonstration resident's dates are the as-of date plus the stored offsets).</summary>
    private const string ResidentItems = """
        SELECT a.PropertyKey, t.KindCode, t.CategoryCode, t.StatusCode, CAST(t.ResponseRating AS INT) AS Rating,
               COALESCE(t.IssuedDate, DATEADD(DAY, t.IssuedOffsetDays, @asOfDate)) AS IssuedOn, COALESCE(t.DueDate, DATEADD(DAY, t.DueOffsetDays, @asOfDate)) AS DueOn
        FROM app.ResidentTouchpoint t JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = t.ResidentProfileKey JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
        """;

    /// <summary>Runs a query of one row a property (PropertyKey, Numerator, Denominator, Exposure) and puts the property's name, public id and currency on it.</summary>
    private static async Task<IReadOnlyList<RuleObservation>> Observed(System.Data.Common.DbConnection c, string perProperty, object args, CancellationToken ct) =>
        (await c.QueryAsync<RuleObservation>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyName, cur.CurrencyCode, CAST(q.Numerator AS DECIMAL(19,4)) AS Numerator,
                   CAST(q.Denominator AS DECIMAL(19,4)) AS Denominator, CAST(q.Exposure AS DECIMAL(19,4)) AS Exposure
            FROM({perProperty}) q JOIN dw.DimProperty p ON p.PropertyKey = q.PropertyKey JOIN ref.Currency cur ON cur.CurrencyId = p.CurrencyId
            """, args, cancellationToken: ct))).ToList();

    private sealed class PlanRow
    {
        public Guid PropertyId { get; set; }
        public string PropertyName { get; set; } = "";
        public long FloorPlanKey { get; set; }
        public int TotalBeds { get; set; }
        public int SignedBeds { get; set; }
        public DateOnly? TermStart { get; set; }
    }

    private sealed class PlanSigningRow
    {
        public long FloorPlanKey { get; set; }
        public int DaysBeforeStart { get; set; }
        public int Beds { get; set; }
    }

    /// <summary>The same sell-out projection the pricing page shows, run over every floor plan, then counted by property.</summary>
    private static async Task<IReadOnlyList<RuleObservation>> FloorPlansAsync(System.Data.Common.DbConnection c, string kind, DateOnly asOf, CancellationToken ct)
    {
        var today = asOf.ToDateTime(TimeOnly.MinValue);
        const string Years = """
            DECLARE @currentKey BIGINT = (SELECT TOP(1) AcademicYearKey FROM dw.DimAcademicYear WHERE StartDate <= @today ORDER BY StartDate DESC);
            DECLARE @nextKey BIGINT = (SELECT TOP(1) y.AcademicYearKey FROM dw.DimAcademicYear y WHERE y.StartDate > (SELECT StartDate FROM dw.DimAcademicYear WHERE AcademicYearKey = @currentKey) ORDER BY y.StartDate);

            """;
        var plans = (await c.QueryAsync<PlanRow>(new CommandDefinition(Years + """
            SELECT p.PublicId AS PropertyId, p.PropertyName, fp.FloorPlanKey,
                   (SELECT COUNT(*) FROM dw.DimBed b JOIN dw.DimUnit u ON u.UnitKey = b.UnitKey WHERE u.FloorPlanKey = fp.FloorPlanKey AND b.IsRentable = 1) AS TotalBeds,
                   (SELECT COALESCE(SUM(l.AllocatedBedCount), 0) FROM dw.FactLeaseAgreement l
                    JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.AcademicYearKey = @nextKey
                    JOIN dw.BridgeLeaseSpaceAllocation x ON x.LeaseKey = l.LeaseKey JOIN dw.DimUnit u ON u.UnitKey = x.UnitKey
                    JOIN dw.DimDate e ON e.DateKey = l.ExecutedDateKey AND e.DateValue <= @today
                    WHERE u.FloorPlanKey = fp.FloorPlanKey AND l.LeaseStatusCode <> N'CANCELLED') AS SignedBeds,
                   (SELECT TOP(1) t.StartDate FROM dw.DimAcademicTerm t WHERE t.CampusKey = p.PrimaryCampusKey AND t.TermTypeCode = N'FALL' AND t.AcademicYearKey = @nextKey) AS TermStart
            FROM dw.DimFloorPlan fp JOIN dw.DimProperty p ON p.PropertyKey = fp.PropertyKey
            """, new { today }, cancellationToken: ct))).ToList();
        var signings = (await c.QueryAsync<PlanSigningRow>(new CommandDefinition(Years + """
            SELECT u.FloorPlanKey, DATEDIFF(DAY, e.DateValue, t.StartDate) AS DaysBeforeStart, SUM(l.AllocatedBedCount) AS Beds
            FROM dw.FactLeaseAgreement l
            JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.AcademicYearKey = @currentKey
            JOIN dw.DimDate e ON e.DateKey = l.ExecutedDateKey
            JOIN dw.BridgeLeaseSpaceAllocation x ON x.LeaseKey = l.LeaseKey JOIN dw.DimUnit u ON u.UnitKey = x.UnitKey
            WHERE l.LeaseStatusCode <> N'CANCELLED'
            GROUP BY u.FloorPlanKey, DATEDIFF(DAY, e.DateValue, t.StartDate)
            """, new { today }, cancellationToken: ct))).ToLookup(r => r.FloorPlanKey, r => new SigningDay(r.DaysBeforeStart, r.Beds));
        return plans.GroupBy(p => (p.PropertyId, p.PropertyName)).Select(g => new RuleObservation(g.Key.PropertyId, g.Key.PropertyName, null, g.Count(p =>
        {
            var projection = SellOutProjection.Project(p.TotalBeds, p.SignedBeds, asOf, p.TermStart, signings[p.FloorPlanKey].ToList());
            return kind == ExceptionRules.PlansNotSellingAbove
                ? projection.FillPercent < SellOutParameters.SoldOutPercent
                : projection.Date is { } sold && p.TermStart is { } start && start.DayNumber - sold.DayNumber >= ExceptionRuleParameters.EarlySellOutDays;
        }), null, null)).ToList();
    }

    public async Task<Guid?> RaiseAsync(string ruleCode, string exceptionCode, RaisedException e, DateOnly period, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var periodDate = period.ToDateTime(TimeOnly.MinValue);
        try
        {
            return await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
                INSERT INTO app.Exception(ExceptionCode, ExceptionTypeCode, SeverityCode, StatusCode, PropertyKey, MetricCode, Title, Description, EstimatedExposure, CurrencyId, DetectedAtUtc, IsSynthetic,
                                          ExceptionRuleKey, PeriodMonthStartDate, ObservedValue, ThresholdValue)
                OUTPUT inserted.PublicId
                SELECT @exceptionCode, r.ExceptionTypeCode, r.SeverityCode, N'OPEN', p.PropertyKey, r.MetricCode, @title, @description, @exposure,
                       CASE WHEN @exposure IS NULL THEN NULL ELSE p.CurrencyId END, @now, 1, r.ExceptionRuleKey, @periodDate, @observed, r.ThresholdValue
                FROM ops.ExceptionRule r JOIN dw.DimProperty p ON p.PublicId = @propertyId
                WHERE r.RuleCode = @ruleCode
                  AND NOT EXISTS(SELECT 1 FROM app.Exception x WHERE x.ExceptionRuleKey = r.ExceptionRuleKey AND x.PropertyKey = p.PropertyKey AND x.PeriodMonthStartDate = @periodDate)
                """, new { ruleCode, exceptionCode, propertyId = e.PropertyId, title = e.Title, description = e.Description, exposure = e.Exposure, observed = e.ObservedValue, periodDate, now }, cancellationToken: ct));
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2601 or 2627)
        {
            // A concurrent run raised the same exception between the check and the insert: the unique index held, so this is a duplicate.
            return null;
        }
    }

    public async Task<IReadOnlyList<NoticeRecipient>> RecipientsAsync(IReadOnlyList<string> roleCodes, IReadOnlyList<Guid> propertyIds, DateTime now, CancellationToken ct)
    {
        if (roleCodes.Count == 0 || propertyIds.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<NoticeRecipient>(new CommandDefinition("""
            SELECT DISTINCT u.AppUserKey AS UserKey, r.RoleCode, p.PublicId AS PropertyId
            FROM app.AppUser u
            JOIN app.UserRole ur ON ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now)
            JOIN app.Role r ON r.RoleKey = ur.RoleKey
            CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @now) a
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE u.UserStatusCode = N'ACTIVE' AND r.RoleCode IN @roleCodes AND p.PublicId IN @propertyIds
            """, new { roleCodes, propertyIds, now }, cancellationToken: ct))).ToList();
    }

    public async Task NotifyAsync(IReadOnlyList<ExceptionNotice> notices, DateTime now, CancellationToken ct)
    {
        if (notices.Count == 0) return;
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        foreach (var n in notices)
            await hub.PublishAsync(c, tx, new CommMessage(n.TypeCode, [n.UserKey], n.Title, n.Summary, now) { SubjectId = n.RelatedId, Route = n.Route }, ct);
        await tx.CommitAsync(ct);
    }
}
