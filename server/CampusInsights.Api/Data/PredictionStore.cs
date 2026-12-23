using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

public interface IPredictionStore
{
    /// <summary>The past values of one prediction, complete periods only, for the properties the person may see.</summary>
    Task<IReadOnlyList<PastValue>> HistoryAsync(string code, long userKey, DateTime nowUtc, DateOnly today, CancellationToken ct);
}

public sealed class DapperPredictionStore(IDbConnectionFactory db) : IPredictionStore
{
    private const string Allowed = "JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey";

    private static readonly IReadOnlyDictionary<string, string> Queries = new Dictionary<string, string>
    {
        // The last snapshot of each fall term that has started.
        [PredictionCatalog.Melt] = $"""
            SELECT p.PropertyName AS Subject, CAST(t.AcademicYearKey AS INT) AS Period, CAST(s.CancelledBeds AS FLOAT) / s.GrossLeasedBeds AS Value
            FROM dw.FactLeasingPaceSnapshot s JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey {Allowed} = s.PropertyKey
            JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = s.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.StartDate <= @today
            WHERE s.GrossLeasedBeds > 0 AND s.SnapshotDateKey = (SELECT MAX(x.SnapshotDateKey) FROM dw.FactLeasingPaceSnapshot x
                  WHERE x.PropertyKey = s.PropertyKey AND x.AcademicTermKey = s.AcademicTermKey)
            """,
        [PredictionCatalog.Turns] = $"""
            SELECT p.PropertyName AS Subject, CAST(d.CalendarYear * 100 + d.MonthNumber AS INT) AS Period,
                   CAST(AVG(CASE WHEN r.DateValue IS NULL OR r.DateValue > u.RequiredReadyDate THEN 1.0 ELSE 0.0 END) AS FLOAT) AS Value
            FROM dw.FactUnitTurn u JOIN dw.DimProperty p ON p.PropertyKey = u.PropertyKey {Allowed} = u.PropertyKey
            JOIN dw.DimDate d ON d.DateKey = u.MoveOutDateKey
            LEFT JOIN dw.DimDate r ON r.DateKey = u.ReadyDateKey AND r.DateValue <= @today
            WHERE u.RequiredReadyDate < @today
            GROUP BY p.PropertyName, d.CalendarYear, d.MonthNumber
            """,
        // Every complete half year since the first repair, so a half with none counts as none.
        [PredictionCatalog.Equipment] = $"""
            WITH halves AS(
                SELECT DISTINCT d.CalendarYear * 10 + CASE WHEN d.MonthNumber <= 6 THEN 1 ELSE 2 END AS Period,
                       DATEFROMPARTS(d.CalendarYear, CASE WHEN d.MonthNumber <= 6 THEN 1 ELSE 7 END, 1) AS StartDate
                FROM dw.DimDate d WHERE d.DateValue >= (SELECT MIN(RepairDate) FROM dw.FactEquipmentRepair) AND d.DateValue < @today),
            systems AS(SELECT DISTINCT e.PropertyKey, e.SystemCode FROM dw.DimEquipment e {Allowed} = e.PropertyKey)
            SELECT CONCAT(p.PropertyName, N', ', s.SystemCode) AS Subject, h.Period, CAST(COUNT(r.EquipmentRepairKey) AS FLOAT) AS Value
            FROM systems s CROSS JOIN halves h JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey
            LEFT JOIN dw.DimEquipment e ON e.PropertyKey = s.PropertyKey AND e.SystemCode = s.SystemCode
            LEFT JOIN dw.FactEquipmentRepair r ON r.EquipmentKey = e.EquipmentKey AND r.RepairDate >= h.StartDate AND r.RepairDate < DATEADD(MONTH, 6, h.StartDate)
            WHERE DATEADD(MONTH, 6, h.StartDate) <= @today
            GROUP BY p.PropertyName, s.SystemCode, h.Period
            """,
        [PredictionCatalog.Renewal] = $"""
            SELECT CONCAT(p.PropertyName, N', ', f.RenewalCohortCode) AS Subject, CAST(t.AcademicYearKey AS INT) AS Period, CAST(SUM(f.AcceptedBeds) AS FLOAT) / SUM(f.EligibleBeds) AS Value
            FROM dw.FactRenewalEvent f JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey {Allowed} = f.PropertyKey
            JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = f.AcademicTermKey AND t.StartDate <= @today
            GROUP BY p.PropertyName, f.RenewalCohortCode, t.AcademicYearKey HAVING SUM(f.EligibleBeds) > 0
            """,
        [PredictionCatalog.Cash] = $"""
            SELECT CONCAT(p.PropertyName, CASE WHEN DAY(c.WeekStart) <= 7 THEN N', first week of a month' ELSE N', other weeks' END) AS Subject,
                   DATEDIFF(DAY, '20200101', c.WeekStart) AS Period, CAST(SUM(c.Receipts - c.Payments) AS FLOAT) AS Value
            FROM dw.FactCashWeek c JOIN dw.DimProperty p ON p.PropertyKey = c.PropertyKey {Allowed} = c.PropertyKey
            WHERE DATEADD(DAY, 7, c.WeekStart) <= @today
            GROUP BY p.PropertyName, c.WeekStart
            """,
    };

    public async Task<IReadOnlyList<PastValue>> HistoryAsync(string code, long userKey, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PastValue>(new CommandDefinition(Queries[code], new { userKey, nowUtc, today }, cancellationToken: ct))).AsList();
    }
}
