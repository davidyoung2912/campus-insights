using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record PlannerProperty(long PropertyKey, string Name);

public sealed class SavedPlanRow
{
    public Guid PlanId { get; set; }
    public string PlannerCode { get; set; } = "";
    public string? PropertyName { get; set; }
    public string Goal { get; set; } = "";
    public string ByName { get; set; } = "";
    public DateOnly BusinessDate { get; set; }
    public int Lines { get; set; }
}

public interface IPlannerStore
{
    /// <summary>Null when the property is not in the person's scope.</summary>
    Task<PlannerProperty?> PropertyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct);
    Task<IReadOnlyList<TurnInput>> TurnsAsync(long propertyKey, DateOnly today, CancellationToken ct);
    /// <summary>The slots of the first day with arrival slots on or after today.</summary>
    Task<(DateOnly? Day, IReadOnlyList<SlotInput> Slots)> MoveDayAsync(long propertyKey, DateOnly today, CancellationToken ct);
    Task<IReadOnlyList<JobInput>> JobsAsync(long propertyKey, DateOnly today, CancellationToken ct);
    Task<IReadOnlyList<QuoteInput>> QuotesAsync(long propertyKey, DateOnly today, CancellationToken ct);
    Task<IReadOnlyList<CapitalInput>> CapitalAsync(long userKey, DateTime now, long? propertyKey, CancellationToken ct);
    Task<Guid> SaveAsync(string plannerCode, long? propertyKey, string goal, long userKey, DateOnly today, DateTime now, IReadOnlyList<(string Code, string Detail)> lines, CancellationToken ct);
    Task<IReadOnlyList<SavedPlanRow>> ListAsync(long userKey, DateTime now, IReadOnlyList<string> plannerCodes, int take, CancellationToken ct);
}

public sealed class DapperPlannerStore(IDbConnectionFactory db) : IPlannerStore
{
    private async Task<IReadOnlyList<T>> Query<T>(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
    }

    private sealed class TurnRow { public string UnitCode { get; set; } = ""; public string Stage { get; set; } = ""; public DateOnly MoveInDate { get; set; } }
    private sealed class SlotRow { public DateTime SlotStart { get; set; } public int Capacity { get; set; } public int Booked { get; set; } }
    private sealed class JobRow { public string Code { get; set; } = ""; public string Building { get; set; } = ""; public string Priority { get; set; } = ""; public DateOnly Opened { get; set; } public bool OnHold { get; set; } public string Summary { get; set; } = ""; }
    private sealed class QuoteRow { public string Code { get; set; } = ""; public string Summary { get; set; } = ""; public string VendorName { get; set; } = ""; public decimal Amount { get; set; } public int LeadDays { get; set; } public DateOnly ValidUntil { get; set; } public DateOnly? InsuranceExpires { get; set; } public int CompletedJobs { get; set; } }
    private sealed class CapitalRow { public Guid Id { get; set; } public string Title { get; set; } = ""; public decimal? Cost { get; set; } public decimal? Benefit { get; set; } public string? Reason { get; set; } public DateOnly? NeededBy { get; set; } }

    public async Task<PlannerProperty?> PropertyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct) => (await Query<PlannerProperty>("""
        SELECT p.PropertyKey, p.PropertyName AS Name FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId
        """, new { userKey, now, propertyId }, ct)).FirstOrDefault();

    public async Task<IReadOnlyList<TurnInput>> TurnsAsync(long propertyKey, DateOnly today, CancellationToken ct) => (await Query<TurnRow>("""
        SELECT u.UnitCode, t.StageCode AS Stage, t.MoveInDate FROM app.TurnBoardItem t JOIN dw.DimUnit u ON u.UnitKey = t.UnitKey
        WHERE t.PropertyKey = @propertyKey AND t.StageCode <> N'READY' AND t.MoveInDate >= DATEADD(DAY, -30, @today)
        """, new { propertyKey, today }, ct)).Select(r => new TurnInput(r.UnitCode, r.Stage, r.MoveInDate)).ToList();

    public async Task<(DateOnly? Day, IReadOnlyList<SlotInput> Slots)> MoveDayAsync(long propertyKey, DateOnly today, CancellationToken ct)
    {
        var rows = await Query<SlotRow>("""
            SELECT s.SlotStart, s.Capacity, (SELECT COUNT(*) FROM dw.FactArrival a WHERE a.PropertyKey = s.PropertyKey AND a.SlotStart = s.SlotStart AND a.BookedDate <= @today) AS Booked
            FROM dw.FactArrivalSlot s
            WHERE s.PropertyKey = @propertyKey
              AND CAST(s.SlotStart AS DATE) = (SELECT MIN(CAST(x.SlotStart AS DATE)) FROM dw.FactArrivalSlot x WHERE x.PropertyKey = @propertyKey AND x.SlotStart >= @today)
            """, new { propertyKey, today }, ct);
        return (rows.Count == 0 ? null : DateOnly.FromDateTime(rows[0].SlotStart), rows.Select(r => new SlotInput(r.SlotStart, r.Capacity, r.Booked)).ToList());
    }

    public async Task<IReadOnlyList<JobInput>> JobsAsync(long propertyKey, DateOnly today, CancellationToken ct) => (await Query<JobRow>("""
        SELECT w.WorkOrderCode AS Code, COALESCE(b.BuildingName, N'No building') AS Building, COALESCE(t.PriorityCode, w.PriorityCode) AS Priority, d.DateValue AS Opened,
               CAST(CASE WHEN COALESCE(t.StatusCode, w.StatusCode) = N'ON_HOLD' THEN 1 ELSE 0 END AS BIT) AS OnHold, w.Summary
        FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey = w.OpenedDateKey LEFT JOIN app.WorkOrderTriage t ON t.WorkOrderKey = w.WorkOrderKey
        LEFT JOIN dw.DimUnit u ON u.UnitKey = w.UnitKey LEFT JOIN dw.DimBuilding b ON b.BuildingKey = u.BuildingKey
        WHERE w.PropertyKey = @propertyKey AND d.DateValue <= @today AND COALESCE(t.StatusCode, w.StatusCode) IN (N'OPEN', N'IN_PROGRESS', N'ON_HOLD')
        """, new { propertyKey, today }, ct)).Select(r => new JobInput(r.Code, r.Building, r.Priority, r.Opened, r.OnHold, r.Summary)).ToList();

    public async Task<IReadOnlyList<QuoteInput>> QuotesAsync(long propertyKey, DateOnly today, CancellationToken ct) => (await Query<QuoteRow>("""
        SELECT w.WorkOrderCode AS Code, w.Summary, v.VendorName, q.Amount, q.LeadDays, q.ValidUntilDate AS ValidUntil,
               (SELECT MAX(c.InsuranceExpiryDate) FROM dw.FactVendorContract c WHERE c.VendorKey = v.VendorKey) AS InsuranceExpires,
               (SELECT COUNT(*) FROM dw.FactWorkOrder x JOIN dw.DimDate xd ON xd.DateKey = x.CompletedDateKey WHERE x.VendorKey = v.VendorKey AND xd.DateValue <= @today) AS CompletedJobs
        FROM app.VendorQuote q JOIN dw.FactWorkOrder w ON w.WorkOrderKey = q.WorkOrderKey JOIN dw.DimVendor v ON v.VendorKey = q.VendorKey
        WHERE w.PropertyKey = @propertyKey AND q.QuotedDate <= @today AND w.StatusCode IN (N'OPEN', N'IN_PROGRESS', N'ON_HOLD')
        """, new { propertyKey, today }, ct))
        .Select(r => new QuoteInput(r.Code, r.Summary, r.VendorName, r.Amount, r.LeadDays, r.ValidUntil, r.InsuranceExpires, r.CompletedJobs)).ToList();

    public async Task<IReadOnlyList<CapitalInput>> CapitalAsync(long userKey, DateTime now, long? propertyKey, CancellationToken ct) => (await Query<CapitalRow>("""
        SELECT r.PublicId AS Id, r.Title, r.Amount AS Cost, r.SecondAmount AS Benefit, r.ChoiceCode AS Reason, r.TargetDate AS NeededBy
        FROM app.ReviewRecord r JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = r.PropertyKey
        WHERE r.ReviewCode = N'capital' AND r.KindCode = N'CAPITAL_REQUEST' AND r.StatusCode = N'PENDING' AND (@propertyKey IS NULL OR r.PropertyKey = @propertyKey)
        """, new { userKey, now, propertyKey }, ct)).Select(r => new CapitalInput(r.Id.ToString(), r.Title, r.Cost ?? 0, r.Benefit ?? 0, r.Reason ?? "", r.NeededBy)).ToList();

    public async Task<Guid> SaveAsync(string plannerCode, long? propertyKey, string goal, long userKey, DateOnly today, DateTime now, IReadOnlyList<(string Code, string Detail)> lines, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var id = Guid.NewGuid();
        var key = await c.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO app.AcceptedPlan(PublicId, PlannerCode, PropertyKey, GoalText, AcceptedByUserKey, BusinessDate, CreatedAtUtc)
            VALUES(@id, @plannerCode, @propertyKey, @goal, @userKey, @today, @now);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
            """, new { id, plannerCode, propertyKey, goal, userKey, today, now }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.AcceptedPlanLine(AcceptedPlanKey, SortOrder, SubjectCode, DetailText) VALUES(@key, @order, @code, @detail)",
            lines.Select((l, i) => new { key, order = i + 1, code = l.Code, detail = l.Detail }), tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<IReadOnlyList<SavedPlanRow>> ListAsync(long userKey, DateTime now, IReadOnlyList<string> plannerCodes, int take, CancellationToken ct) => plannerCodes.Count == 0 ? [] : await Query<SavedPlanRow>("""
        SELECT TOP (@take) a.PublicId AS PlanId, a.PlannerCode, p.PropertyName, a.GoalText AS Goal, u.DisplayName AS ByName, a.BusinessDate,
               (SELECT COUNT(*) FROM app.AcceptedPlanLine l WHERE l.AcceptedPlanKey = a.AcceptedPlanKey) AS Lines
        FROM app.AcceptedPlan a JOIN app.AppUser u ON u.AppUserKey = a.AcceptedByUserKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        WHERE a.PlannerCode IN @plannerCodes
          AND (a.AcceptedByUserKey = @userKey OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = a.PropertyKey))
        ORDER BY a.CreatedAtUtc DESC
        """, new { userKey, now, plannerCodes, take }, ct);
}
