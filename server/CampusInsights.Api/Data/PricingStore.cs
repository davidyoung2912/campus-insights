using Dapper;

namespace CampusInsights.Api.Data;

public sealed class FloorPlanPricingRow
{
    public string FloorPlanCode { get; set; } = "";
    public string FloorPlanName { get; set; } = "";
    public int Bedrooms { get; set; }
    public int TotalBeds { get; set; }
    public decimal? CurrentRate { get; set; }
    public decimal? NextRate { get; set; }
    public decimal? CompLow { get; set; }
    public decimal? CompAverage { get; set; }
    public decimal? CompHigh { get; set; }
    public int LastYearBeds { get; set; }
    public int NextYearBeds { get; set; }
    public long FloorPlanKey { get; set; }
}

/// <summary>Beds signed last cycle on one day, counted back from that cycle's term start.</summary>
public sealed class SigningDayRow
{
    public long FloorPlanKey { get; set; }
    public int DaysBeforeStart { get; set; }
    public int Beds { get; set; }
}

public sealed class RateChangeRow
{
    public Guid RateChangeId { get; set; }
    public string FloorPlanCode { get; set; } = "";
    public string FloorPlanName { get; set; } = "";
    public decimal CurrentRate { get; set; }
    public decimal ProposedRate { get; set; }
    public string ReasonCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string RequestedByName { get; set; } = "";
    public DateTime RequestedAtUtc { get; set; }
    public string? DecidedByName { get; set; }
    public long RequesterKey { get; set; }
}

public sealed class ConcessionRow
{
    public Guid ConcessionId { get; set; }
    public string? FloorPlanName { get; set; }
    public string ProgramName { get; set; } = "";
    public decimal AmountPerBed { get; set; }
    public int BedCap { get; set; }
    public int BedsUsed { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string StatusCode { get; set; } = "";
}

public sealed record PricingSheet(string PropertyName, string? CurrencyCode, string CurrentYearName, string NextYearName, IReadOnlyList<FloorPlanPricingRow> FloorPlans,
    IReadOnlyList<RateChangeRow> RateChanges, IReadOnlyList<ConcessionRow> Concessions, DateOnly? NextTermStart, IReadOnlyList<SigningDayRow> LastCycle, CampusInsights.Api.Metrics.RentBridgeFacts? Rent = null,
    IReadOnlyList<CampusInsights.Api.Metrics.PlanYearRate>? RateHistory = null, IReadOnlyList<CampusInsights.Api.Metrics.PlanRate>? Spread = null);

public enum PricingResult { Ok, NotFound, Conflict, SelfDecision, OutOfLimit }

public interface IPricingStore
{
    Task<PricingSheet?> SheetAsync(long userKey, DateTime now, DateOnly today, Guid propertyId, CancellationToken ct);
    /// <summary>Adds a pending change against the next year's effective rate. <paramref name="allowed"/> checks the move against that rate.</summary>
    Task<(PricingResult Result, Guid? Id)> ProposeAsync(long userKey, DateTime now, DateOnly today, Guid propertyId, string floorPlanCode, decimal proposed, string reason, Func<decimal, decimal, bool> allowed, CancellationToken ct);
    Task<(PricingResult Result, Guid? PropertyId)> DecideAsync(long userKey, DateTime now, Guid rateChangeId, bool approve, CancellationToken ct);
    Task<(PricingResult Result, Guid? PropertyId)> WithdrawAsync(long userKey, DateTime now, Guid rateChangeId, CancellationToken ct);
    Task<Guid?> CreateConcessionAsync(long userKey, DateTime now, DateOnly today, Guid propertyId, string name, decimal amount, int cap, CancellationToken ct);
    Task<(PricingResult Result, Guid? PropertyId)> EndConcessionAsync(long userKey, DateTime now, DateOnly today, Guid concessionId, CancellationToken ct);
}

public sealed class DapperPricingStore(IDbConnectionFactory db) : IPricingStore
{
    private sealed class RentRow
    {
        public decimal SignedMonthlyRent { get; set; }
        public decimal Concessions { get; set; }
        public decimal BadDebt { get; set; }
    }

    private sealed class Years
    {
        public long CurrentKey { get; set; }
        public string CurrentName { get; set; } = "";
        public long NextKey { get; set; }
        public string NextName { get; set; } = "";
    }

    // The year in progress (the latest to have started) and the one that follows it.
    private const string YearsSql = """
        SELECT c.AcademicYearKey AS CurrentKey, c.AcademicYearName AS CurrentName, n.AcademicYearKey AS NextKey, n.AcademicYearName AS NextName
        FROM (SELECT TOP (1) * FROM dw.DimAcademicYear WHERE StartDate <= @today ORDER BY StartDate DESC) c
        CROSS APPLY (SELECT TOP (1) * FROM dw.DimAcademicYear y WHERE y.StartDate > c.StartDate ORDER BY y.StartDate) n
        """;

    // A year's effective rate: the latest approved change, else the latest rate card.
    private const string EffectiveRate = """
        COALESCE((SELECT TOP (1) r.ProposedRate FROM app.RateChange r WHERE r.FloorPlanKey = fp.FloorPlanKey AND r.AcademicYearKey = {0} AND r.StatusCode = N'APPROVED' ORDER BY r.DecidedAtUtc DESC),
                 (SELECT TOP (1) k.MonthlyRatePerBed FROM dw.FactRateCard k WHERE k.FloorPlanKey = fp.FloorPlanKey AND k.AcademicYearKey = {0} ORDER BY k.EffectiveFromDate DESC))
        """;

    private const string SignedBeds = """
        (SELECT COALESCE(SUM(l.AllocatedBedCount), 0) FROM dw.FactLeaseAgreement l
         JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.AcademicYearKey = {0}
         JOIN dw.BridgeLeaseSpaceAllocation x ON x.LeaseKey = l.LeaseKey JOIN dw.DimUnit u ON u.UnitKey = x.UnitKey
         JOIN dw.DimDate e ON e.DateKey = l.ExecutedDateKey AND e.DateValue <= @today
         WHERE l.PropertyKey = @propertyKey AND u.FloorPlanKey = fp.FloorPlanKey AND l.LeaseStatusCode <> N'CANCELLED')
        """;

    public async Task<PricingSheet?> SheetAsync(long userKey, DateTime now, DateOnly today, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var p = await VisibleProperty.FindAsync(c, null, userKey, now, propertyId, ct);
        if (p is null) return null;
        var y = await c.QuerySingleOrDefaultAsync<Years>(new CommandDefinition(YearsSql, new { today }, cancellationToken: ct));
        if (y is null) return null;
        var args = new { propertyKey = p.PropertyKey, currentKey = y.CurrentKey, nextKey = y.NextKey, today };
        var plans = (await c.QueryAsync<FloorPlanPricingRow>(new CommandDefinition($"""
            SELECT fp.FloorPlanKey, fp.FloorPlanCode, fp.FloorPlanName, CAST(fp.BedroomCount AS INT) AS Bedrooms,
                   (SELECT COUNT(*) FROM dw.DimBed b JOIN dw.DimUnit u ON u.UnitKey = b.UnitKey WHERE u.FloorPlanKey = fp.FloorPlanKey AND b.IsRentable = 1) AS TotalBeds,
                   {string.Format(EffectiveRate, "@currentKey")} AS CurrentRate,
                   {string.Format(EffectiveRate, "@nextKey")} AS NextRate,
                   m.CompLow, m.CompAverage, m.CompHigh,
                   {string.Format(SignedBeds, "@currentKey")} AS LastYearBeds,
                   {string.Format(SignedBeds, "@nextKey")} AS NextYearBeds
            FROM dw.DimFloorPlan fp
            OUTER APPLY (SELECT MIN(k.MonthlyRatePerBed) AS CompLow, AVG(k.MonthlyRatePerBed) AS CompAverage, MAX(k.MonthlyRatePerBed) AS CompHigh FROM dw.FactMarketComp k
                         WHERE k.PropertyKey = fp.PropertyKey AND k.BedroomCount = fp.BedroomCount
                           AND k.SurveyedDate = (SELECT MAX(z.SurveyedDate) FROM dw.FactMarketComp z WHERE z.PropertyKey = fp.PropertyKey)) m
            WHERE fp.PropertyKey = @propertyKey
            ORDER BY fp.BedroomCount, fp.FloorPlanCode
            """, args, cancellationToken: ct))).ToList();
        var changes = (await c.QueryAsync<RateChangeRow>(new CommandDefinition("""
            SELECT TOP (20) r.PublicId AS RateChangeId, fp.FloorPlanCode, fp.FloorPlanName, r.CurrentRate, r.ProposedRate, r.ReasonCode, r.StatusCode,
                   u.DisplayName AS RequestedByName, r.RequestedAtUtc, d.DisplayName AS DecidedByName, r.RequestedByUserKey AS RequesterKey
            FROM app.RateChange r JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey = r.FloorPlanKey JOIN app.AppUser u ON u.AppUserKey = r.RequestedByUserKey
            LEFT JOIN app.AppUser d ON d.AppUserKey = r.DecidedByUserKey
            WHERE r.PropertyKey = @propertyKey ORDER BY CASE WHEN r.StatusCode = N'PENDING' THEN 0 ELSE 1 END, r.RequestedAtUtc DESC
            """, args, cancellationToken: ct))).ToList();
        var concessions = (await c.QueryAsync<ConcessionRow>(new CommandDefinition("""
            SELECT x.PublicId AS ConcessionId, fp.FloorPlanName, x.ProgramName, x.AmountPerBed, x.BedCap, x.BedsUsed, x.StartDate, x.EndDate, x.StatusCode
            FROM app.ConcessionProgram x LEFT JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey = x.FloorPlanKey
            WHERE x.PropertyKey = @propertyKey ORDER BY x.StatusCode, x.StartDate DESC
            """, args, cancellationToken: ct))).ToList();
        var nextStart = await c.QuerySingleOrDefaultAsync<DateOnly?>(new CommandDefinition("""
            SELECT TOP (1) t.StartDate FROM dw.DimProperty p JOIN dw.DimAcademicTerm t ON t.CampusKey = p.PrimaryCampusKey
            WHERE p.PropertyKey = @propertyKey AND t.TermTypeCode = N'FALL' AND t.AcademicYearKey = @nextKey
            """, args, cancellationToken: ct));
        var lastCycle = (await c.QueryAsync<SigningDayRow>(new CommandDefinition("""
            SELECT u.FloorPlanKey, DATEDIFF(DAY, e.DateValue, t.StartDate) AS DaysBeforeStart, SUM(l.AllocatedBedCount) AS Beds
            FROM dw.FactLeaseAgreement l
            JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.AcademicYearKey = @currentKey
            JOIN dw.DimDate e ON e.DateKey = l.ExecutedDateKey
            JOIN dw.BridgeLeaseSpaceAllocation x ON x.LeaseKey = l.LeaseKey JOIN dw.DimUnit u ON u.UnitKey = x.UnitKey
            WHERE l.PropertyKey = @propertyKey AND l.LeaseStatusCode <> N'CANCELLED'
            GROUP BY u.FloorPlanKey, DATEDIFF(DAY, e.DateValue, t.StartDate)
            """, args, cancellationToken: ct))).ToList();
        var rent = await c.QuerySingleAsync<RentRow>(new CommandDefinition("""
            SELECT
              (SELECT COALESCE(SUM(l.ContractualMonthlyRent), 0) FROM dw.FactLeaseAgreement l
               JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.AcademicYearKey = @currentKey
               JOIN dw.DimDate e ON e.DateKey = l.ExecutedDateKey AND e.DateValue <= @today
               WHERE l.PropertyKey = @propertyKey AND l.LeaseStatusCode <> N'CANCELLED') AS SignedMonthlyRent,
              (SELECT COALESCE(SUM(a.Amount), 0) FROM sem.fnFinanceActuals(@fromMonth, @toMonth) a WHERE a.PropertyKey = @propertyKey AND a.CategoryCode = N'CONCESSION') AS Concessions,
              (SELECT COALESCE(SUM(a.Amount), 0) FROM sem.fnFinanceActuals(@fromMonth, @toMonth) a WHERE a.PropertyKey = @propertyKey AND a.CategoryCode = N'BAD_DEBT') AS BadDebt
            """, new { propertyKey = p.PropertyKey, currentKey = y.CurrentKey, today, fromMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-12), toMonth = new DateOnly(today.Year, today.Month, 1).AddMonths(-1) }, cancellationToken: ct));
        var history = (await c.QueryAsync<CampusInsights.Api.Metrics.PlanYearRate>(new CommandDefinition($"""
            SELECT fp.FloorPlanName, ay.AcademicYearName, {string.Format(EffectiveRate, "ay.AcademicYearKey")} AS Rate
            FROM dw.DimFloorPlan fp CROSS JOIN dw.DimAcademicYear ay
            WHERE fp.PropertyKey = @propertyKey AND ay.StartDate <= (SELECT StartDate FROM dw.DimAcademicYear WHERE AcademicYearKey = @nextKey)
            ORDER BY fp.FloorPlanName, ay.StartDate
            """, args, cancellationToken: ct))).ToList();
        // Every property the person can see that prices in this property's currency; nothing is converted.
        var spread = (await c.QueryAsync<CampusInsights.Api.Metrics.PlanRate>(new CommandDefinition($"""
            SELECT fp.FloorPlanName, {string.Format(EffectiveRate, "@nextKey")} AS Rate
            FROM dw.DimFloorPlan fp
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = fp.PropertyKey
            JOIN dw.DimProperty d ON d.PropertyKey = fp.PropertyKey
            WHERE d.CurrencyId = (SELECT CurrencyId FROM dw.DimProperty WHERE PropertyKey = @propertyKey)
            """, new { userKey, now, propertyKey = p.PropertyKey, nextKey = y.NextKey }, cancellationToken: ct))).ToList();
        foreach (var r in changes) r.RequestedAtUtc = DateTime.SpecifyKind(r.RequestedAtUtc, DateTimeKind.Utc);
        return new PricingSheet(p.PropertyName, p.CurrencyCode, y.CurrentName, y.NextName, plans, changes, concessions, nextStart, lastCycle,
            new CampusInsights.Api.Metrics.RentBridgeFacts(rent.SignedMonthlyRent, rent.Concessions, rent.BadDebt), history, spread);
    }

    public async Task<(PricingResult Result, Guid? Id)> ProposeAsync(long userKey, DateTime now, DateOnly today, Guid propertyId, string floorPlanCode, decimal proposed, string reason, Func<decimal, decimal, bool> allowed, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var p = await VisibleProperty.FindAsync(c, tx, userKey, now, propertyId, ct);
        if (p is null) return (PricingResult.NotFound, null);
        var y = await c.QuerySingleOrDefaultAsync<Years>(new CommandDefinition(YearsSql, new { today }, tx, cancellationToken: ct));
        if (y is null) return (PricingResult.NotFound, null);
        var plan = await c.QuerySingleOrDefaultAsync<(long Key, decimal? Rate)?>(new CommandDefinition($"""
            SELECT fp.FloorPlanKey AS [Key], {string.Format(EffectiveRate, "@nextKey")} AS Rate FROM dw.DimFloorPlan fp WHERE fp.PropertyKey = @propertyKey AND fp.FloorPlanCode = @floorPlanCode
            """, new { propertyKey = p.PropertyKey, floorPlanCode, nextKey = y.NextKey }, tx, cancellationToken: ct));
        if (plan is null || plan.Value.Rate is not { } current) return (PricingResult.NotFound, null);
        if (!allowed(current, proposed)) return (PricingResult.OutOfLimit, null);
        try
        {
            var id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
                DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
                INSERT INTO app.RateChange(PropertyKey, FloorPlanKey, AcademicYearKey, CurrentRate, ProposedRate, ReasonCode, StatusCode, RequestedByUserKey, RequestedAtUtc)
                OUTPUT inserted.PublicId INTO @out
                VALUES(@propertyKey, @planKey, @yearKey, @current, @proposed, @reason, N'PENDING', @userKey, @now);
                SELECT PublicId FROM @out;
                """, new { propertyKey = p.PropertyKey, planKey = plan.Value.Key, yearKey = y.NextKey, current, proposed, reason, userKey, now }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return (PricingResult.Ok, id);
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return (PricingResult.Conflict, null);
        }
    }

    private sealed class Pending
    {
        public Guid PropertyId { get; set; }
        public string StatusCode { get; set; } = "";
        public long RequesterKey { get; set; }
    }

    private static Task<Pending?> FindChangeAsync(System.Data.Common.DbConnection c, long userKey, DateTime now, Guid id, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<Pending?>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, r.StatusCode, r.RequestedByUserKey AS RequesterKey FROM app.RateChange r
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = r.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey
            WHERE r.PublicId = @id
            """, new { userKey, now, id }, cancellationToken: ct));

    public async Task<(PricingResult Result, Guid? PropertyId)> DecideAsync(long userKey, DateTime now, Guid rateChangeId, bool approve, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var r = await FindChangeAsync(c, userKey, now, rateChangeId, ct);
        if (r is null) return (PricingResult.NotFound, null);
        if (r.RequesterKey == userKey) return (PricingResult.SelfDecision, null);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.RateChange SET StatusCode = @status, DecidedByUserKey = @userKey, DecidedAtUtc = @now WHERE PublicId = @rateChangeId AND StatusCode = N'PENDING'
            """, new { status = approve ? "APPROVED" : "REJECTED", userKey, now, rateChangeId }, cancellationToken: ct));
        return rows == 1 ? (PricingResult.Ok, r.PropertyId) : (PricingResult.Conflict, null);
    }

    public async Task<(PricingResult Result, Guid? PropertyId)> WithdrawAsync(long userKey, DateTime now, Guid rateChangeId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var r = await FindChangeAsync(c, userKey, now, rateChangeId, ct);
        if (r is null || r.RequesterKey != userKey) return (PricingResult.NotFound, null);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.RateChange SET StatusCode = N'WITHDRAWN', DecidedByUserKey = @userKey, DecidedAtUtc = @now WHERE PublicId = @rateChangeId AND StatusCode = N'PENDING'
            """, new { userKey, now, rateChangeId }, cancellationToken: ct));
        return rows == 1 ? (PricingResult.Ok, r.PropertyId) : (PricingResult.Conflict, null);
    }

    public async Task<Guid?> CreateConcessionAsync(long userKey, DateTime now, DateOnly today, Guid propertyId, string name, decimal amount, int cap, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.ConcessionProgram(PropertyKey, ProgramName, AmountPerBed, BedCap, StartDate, StatusCode, CreatedByUserKey)
            OUTPUT inserted.PublicId INTO @out
            SELECT p.PropertyKey, @name, @amount, @cap, @today, N'ACTIVE', @userKey
            FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId;
            SELECT PublicId FROM @out;
            """, new { userKey, now, today, propertyId, name, amount, cap }, cancellationToken: ct));
    }

    public async Task<(PricingResult Result, Guid? PropertyId)> EndConcessionAsync(long userKey, DateTime now, DateOnly today, Guid concessionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var propertyId = await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            SELECT p.PublicId FROM app.ConcessionProgram x JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = x.PropertyKey
            JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey WHERE x.PublicId = @concessionId
            """, new { userKey, now, concessionId }, cancellationToken: ct));
        if (propertyId is null) return (PricingResult.NotFound, null);
        var rows = await c.ExecuteAsync(new CommandDefinition("UPDATE app.ConcessionProgram SET StatusCode = N'ENDED', EndDate = @today WHERE PublicId = @concessionId AND StatusCode = N'ACTIVE'",
            new { today, concessionId }, cancellationToken: ct));
        return rows == 1 ? (PricingResult.Ok, propertyId) : (PricingResult.Conflict, null);
    }
}
