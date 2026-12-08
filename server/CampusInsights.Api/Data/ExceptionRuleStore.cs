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

public sealed class DapperExceptionRuleStore(IDbConnectionFactory db) : IExceptionRuleStore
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
            default:
                return [];
        }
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
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.AppNotification(AppUserKey, NotificationTypeCode, Title, Summary, TargetRoute, RelatedEntityPublicId, CreatedAtUtc)
            VALUES(@UserKey, @TypeCode, LEFT(@Title, 160), LEFT(@Summary, 500), @Route, @RelatedId, @now)
            """, notices.Select(n => new { n.UserKey, n.TypeCode, n.Title, n.Summary, n.Route, n.RelatedId, now }), cancellationToken: ct));
    }
}
