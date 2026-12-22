using System.Data.Common;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A change to a template (CYC-07): a new due day for a built-in step, or an added step.</summary>
public sealed class CycleTemplateChange
{
    public string TemplateCode { get; set; } = "";
    public string StepCode { get; set; } = "";
    public string? Title { get; set; }
    public string? DutyCode { get; set; }
    public int DueDay { get; set; }
    public bool PerProperty { get; set; }
    public string AfterCodes { get; set; } = "";
}

public sealed class CycleRow
{
    public long CycleKey { get; set; }
    public Guid Id { get; set; }
    public string TemplateCode { get; set; } = "";
    public DateOnly PeriodStartDate { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
}

/// <summary>A step as read. The keys stay inside the server.</summary>
public sealed class CycleStepRow
{
    public long CycleKey { get; set; }
    public long StepKey { get; set; }
    public Guid Id { get; set; }
    public string StepCode { get; set; } = "";
    public string Title { get; set; } = "";
    public long? PropertyKey { get; set; }
    public Guid? PropertyId { get; set; }
    public string? PropertyName { get; set; }
    public string? DutyCode { get; set; }
    public string? RoleCode { get; set; }
    public long? OwnerUserKey { get; set; }
    public string? OwnerName { get; set; }
    public DateOnly DueDate { get; set; }
    public string? EvidenceCode { get; set; }
    public string AfterCodes { get; set; } = "";
    public string StateCode { get; set; } = "";
    public DateTime? OpenedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? NoteText { get; set; }
    /// <summary>The person can see the step's property, or it has none.</summary>
    public bool Visible { get; set; }

    public CycleStepState State => new(StepKey, StepCode, PropertyKey, DueDate, StateCode, AfterCodes.Split(',', StringSplitOptions.RemoveEmptyEntries));
}

public interface ICycleStore
{
    Task<IReadOnlyList<CycleTemplateChange>> ChangesAsync(CancellationToken ct);
    Task SaveChangeAsync(long userKey, DateTime now, CycleTemplateChange change, CancellationToken ct);
    Task<IReadOnlyList<CycleRow>> CyclesAsync(CancellationToken ct);
    Task<IReadOnlyList<CycleStepRow>> StepsAsync(long userKey, DateTime now, long? cycleKey, CancellationToken ct);
    /// <summary>Creates the cycle and its steps with their owners. Null when the period already has one.</summary>
    Task<Guid?> StartAsync(long userKey, DateTime now, CycleTemplate template, DateOnly periodStart, CancellationToken ct);
    /// <summary>Completes a step with no evidence by hand; false when it is not open.</summary>
    Task<bool> CompleteAsync(long stepKey, long userKey, DateTime now, string? note, CancellationToken ct);
    /// <summary>Completes what the records show, opens what may start, and tells owners once (CYC-02, 03).</summary>
    Task<int> SweepAsync(DateTime now, DateOnly today, CancellationToken ct);
}

public sealed class DapperCycleStore(IDbConnectionFactory db, ICommHub hub) : ICycleStore
{
    public async Task<IReadOnlyList<CycleTemplateChange>> ChangesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CycleTemplateChange>(new CommandDefinition(
            "SELECT TemplateCode, StepCode, Title, DutyCode, DueDay, PerProperty, AfterCodes FROM app.CycleTemplateStep ORDER BY CycleTemplateStepKey", cancellationToken: ct))).ToList();
    }

    public async Task SaveChangeAsync(long userKey, DateTime now, CycleTemplateChange x, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.CycleTemplateStep SET DueDay = @DueDay, UpdatedByUserKey = @userKey, UpdatedAtUtc = @now WHERE TemplateCode = @TemplateCode AND StepCode = @StepCode;
            IF @@ROWCOUNT = 0
              INSERT app.CycleTemplateStep(TemplateCode, StepCode, Title, DutyCode, DueDay, PerProperty, AfterCodes, UpdatedByUserKey, UpdatedAtUtc)
              VALUES(@TemplateCode, @StepCode, @Title, @DutyCode, @DueDay, @PerProperty, @AfterCodes, @userKey, @now);
            """, new { x.TemplateCode, x.StepCode, x.Title, x.DutyCode, x.DueDay, x.PerProperty, x.AfterCodes, userKey, now }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<CycleRow>> CyclesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CycleRow>(new CommandDefinition(
            "SELECT CycleKey, PublicId AS Id, TemplateCode, PeriodStartDate, CompletedAtUtc FROM app.Cycle ORDER BY PeriodStartDate DESC, CycleKey DESC", cancellationToken: ct))).ToList();
    }

    private const string StepSelect = """
        SELECT s.CycleKey, s.CycleStepKey AS StepKey, s.PublicId AS Id, s.StepCode, s.Title, s.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, s.DutyCode, s.RoleCode,
          s.OwnerUserKey, u.DisplayName AS OwnerName, s.DueDate, s.EvidenceCode, s.AfterCodes, s.StateCode, s.OpenedAtUtc, s.CompletedAtUtc, s.NoteText,
          CAST(CASE WHEN s.PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = s.PropertyKey) THEN 1 ELSE 0 END AS BIT) AS Visible
        FROM app.CycleStep s
        LEFT JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey
        LEFT JOIN app.AppUser u ON u.AppUserKey = s.OwnerUserKey
        """;

    public async Task<IReadOnlyList<CycleStepRow>> StepsAsync(long userKey, DateTime now, long? cycleKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CycleStepRow>(new CommandDefinition(
            StepSelect + " WHERE @cycleKey IS NULL OR s.CycleKey = @cycleKey ORDER BY s.Position, p.PropertyName", new { userKey, now, cycleKey }, cancellationToken: ct))).ToList();
    }

    // Who does a step at a property (or company-wide, when @propertyKey is null): the responsibility map for a duty, otherwise the first holder of the role who can see the property.
    private const string OwnerSql = """
        SELECT CASE
          WHEN @duty IS NOT NULL AND @propertyKey IS NOT NULL THEN (SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(@propertyKey, @duty, @now) ORDER BY CandidateRank)
          WHEN @duty IS NOT NULL THEN (SELECT TOP(1) PrimaryUserKey FROM app.Responsibility WHERE DutyCode = @duty AND ScopeTypeCode = N'ORGANIZATION'
              AND EffectiveStartUtc <= @now AND (EffectiveEndUtc IS NULL OR EffectiveEndUtc > @now) ORDER BY ResponsibilityKey)
          ELSE (SELECT TOP(1) u.AppUserKey FROM app.AppUser u JOIN app.UserRole ur ON ur.AppUserKey = u.AppUserKey JOIN app.Role r ON r.RoleKey = ur.RoleKey
              WHERE r.RoleCode = @role AND u.UserStatusCode = N'ACTIVE' AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now)
                AND (@propertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey))
              ORDER BY u.AppUserKey)
          END
        """;

    public async Task<Guid?> StartAsync(long userKey, DateTime now, CycleTemplate template, DateOnly periodStart, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        if (await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.Cycle WITH (UPDLOCK, HOLDLOCK) WHERE TemplateCode = @Code AND PeriodStartDate = @periodStart",
                new { template.Code, periodStart }, t, cancellationToken: ct)) > 0)
            return null;
        var cycle = await c.QuerySingleAsync<(long Key, Guid Id)>(new CommandDefinition("""
            INSERT app.Cycle(TemplateCode, PeriodStartDate, StartedByUserKey, StartedAtUtc) OUTPUT inserted.CycleKey AS [Key], inserted.PublicId AS Id
            VALUES(@Code, @periodStart, @userKey, @now)
            """, new { template.Code, periodStart, userKey, now }, t, cancellationToken: ct));
        var properties = (await c.QueryAsync<long>(new CommandDefinition("SELECT PropertyKey FROM dw.DimProperty ORDER BY PropertyKey", transaction: t, cancellationToken: ct))).ToList();
        var position = 0;
        foreach (var step in template.Steps)
        {
            position++;
            foreach (var propertyKey in step.PerProperty ? properties.Select(k => (long?)k) : [null])
            {
                var owner = await c.ExecuteScalarAsync<long?>(new CommandDefinition(OwnerSql, new { propertyKey, duty = step.DutyCode, role = step.RoleCode, now }, t, cancellationToken: ct));
                await c.ExecuteAsync(new CommandDefinition("""
                    INSERT app.CycleStep(CycleKey, StepCode, Title, PropertyKey, DutyCode, RoleCode, OwnerUserKey, DueDate, EvidenceCode, AfterCodes, Position, StateCode)
                    VALUES(@cycleKey, @Code, @Title, @propertyKey, @DutyCode, @RoleCode, @owner, @due, @Evidence, @after, @position, N'WAITING')
                    """, new
                    {
                        cycleKey = cycle.Key, step.Code, step.Title, propertyKey, step.DutyCode, step.RoleCode, owner, due = CycleRules.Due(template, periodStart, step.DueDay),
                        step.Evidence, after = string.Join(",", step.After), position,
                    }, t, cancellationToken: ct));
            }
        }
        await t.CommitAsync(ct);
        return cycle.Id;
    }

    public async Task<bool> CompleteAsync(long stepKey, long userKey, DateTime now, string? note, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.CycleStep SET StateCode = N'DONE', CompletedAtUtc = @now, CompletedByUserKey = @userKey, NoteText = @note WHERE CycleStepKey = @stepKey AND StateCode = N'OPEN' AND EvidenceCode IS NULL",
            new { stepKey, userKey, now, note }, cancellationToken: ct)) == 1;
    }

    // The steps of one cycle whose record shows they are done (CYC-03). One branch per CycleRules.Evidence code (src/gates/cycles.test.ts).
    private const string EvidenceSql = """
        WITH s AS(SELECT CycleStepKey, PropertyKey, EvidenceCode FROM app.CycleStep WHERE CycleKey = @cycleKey AND StateCode <> N'DONE' AND EvidenceCode IS NOT NULL),
        block AS(SELECT PropertyKey, SubjectCode, StatusCode FROM app.Commentary WHERE LevelCode = N'PROPERTY' AND PeriodStartDate = @month),
        material AS(
          SELECT x.PropertyKey, x.CategoryCode
          FROM(SELECT PropertyKey, CategoryCode, Amount AS Actual, CAST(0 AS DECIMAL(19,4)) AS Budget FROM sem.fnFinanceActuals(@month, @month)
               WHERE NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')
               UNION ALL
               SELECT PropertyKey, CategoryCode, 0, Amount FROM sem.fnFinanceBudget(@month, @month) WHERE NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')) x
          GROUP BY x.PropertyKey, x.CategoryCode
          HAVING SUM(x.Budget) <> 0 AND ABS(SUM(x.Actual) - SUM(x.Budget)) >= @amount AND ABS(SUM(x.Actual) - SUM(x.Budget)) / ABS(SUM(x.Budget)) * 100 >= @percent)
        SELECT s.CycleStepKey FROM s WHERE
          (s.EvidenceCode = N'DATA_CURRENT' AND NOT EXISTS(SELECT 1 FROM ops.DatasetRefresh d WHERE d.DataStatusCode <> N'CURRENT'))
          OR (s.EvidenceCode = N'CLOSE_TASKS'
              AND EXISTS(SELECT 1 FROM dw.FactCloseTask k WHERE k.PropertyKey = s.PropertyKey AND k.MonthStartDate = @month)
              AND NOT EXISTS(SELECT 1 FROM dw.FactCloseTask k WHERE k.PropertyKey = s.PropertyKey AND k.MonthStartDate = @month AND (k.CompletedDate IS NULL OR k.CompletedDate > @today)
                  AND NOT EXISTS(SELECT 1 FROM app.ReviewRecord r WHERE r.KindCode = N'CLOSE_TASK' AND r.SubjectCode = k.TaskCode)))
          OR (s.EvidenceCode = N'PROPERTY_COMMENTARY' AND EXISTS(SELECT 1 FROM block b WHERE b.PropertyKey = s.PropertyKey AND b.SubjectCode = N'OVERALL' AND b.StatusCode <> N'DRAFT'))
          OR (s.EvidenceCode = N'LEASING_COMMENTARY' AND EXISTS(SELECT 1 FROM block b WHERE b.PropertyKey = s.PropertyKey AND b.SubjectCode = N'LEASING' AND b.StatusCode <> N'DRAFT'))
          OR (s.EvidenceCode = N'VARIANCE_COMMENTARY'
              AND EXISTS(SELECT 1 FROM sem.fnFinanceActuals(@month, @month) a WHERE a.PropertyKey = s.PropertyKey)
              AND NOT EXISTS(SELECT 1 FROM material m WHERE m.PropertyKey = s.PropertyKey
                  AND NOT EXISTS(SELECT 1 FROM block b WHERE b.PropertyKey = m.PropertyKey AND b.SubjectCode = m.CategoryCode AND b.StatusCode <> N'DRAFT')))
          OR (s.EvidenceCode = N'COMMENTARY_REVIEWED' AND EXISTS(SELECT 1 FROM block b WHERE b.PropertyKey = s.PropertyKey)
              AND NOT EXISTS(SELECT 1 FROM block b WHERE b.PropertyKey = s.PropertyKey AND b.StatusCode IN(N'DRAFT', N'SUBMITTED')))
          OR (s.EvidenceCode = N'COMMENTARY_LOCKED' AND EXISTS(SELECT 1 FROM block) AND NOT EXISTS(SELECT 1 FROM block WHERE StatusCode <> N'LOCKED'))
          OR (s.EvidenceCode = N'MEETING_HELD' AND EXISTS(SELECT 1 FROM app.MeetingHeld h JOIN app.MeetingPack m ON m.MeetingPackKey = h.MeetingPackKey WHERE m.CadenceCode = N'MONTHLY' AND h.HeldOn > @to AND h.HeldOn <= @today))
          OR (s.EvidenceCode = N'PARTNER_PACK_DRAFTED' AND EXISTS(SELECT 1 FROM app.PartnerPack k WHERE k.PeriodFromDate >= @from AND k.PeriodToDate <= @to))
          OR (s.EvidenceCode = N'PARTNER_PACK_APPROVED' AND EXISTS(SELECT 1 FROM app.PartnerPack k WHERE k.PeriodFromDate >= @from AND k.PeriodToDate <= @to AND k.StatusCode = N'APPROVED')
              AND NOT EXISTS(SELECT 1 FROM app.PartnerPack k WHERE k.PeriodFromDate >= @from AND k.PeriodToDate <= @to AND k.StatusCode <> N'APPROVED'))
          OR (s.EvidenceCode IN(N'BUDGET_SUBMITTED', N'BUDGET_APPROVED') AND EXISTS(SELECT 1 FROM dw.DimProperty p CROSS APPLY(
                SELECT TOP(1) r.StatusCode FROM app.ReviewRecord r WHERE r.KindCode = N'BUDGET' AND r.SubjectCode = CONCAT(N'BUD-', @year, N'-', p.PropertyCode) ORDER BY r.ReviewRecordKey DESC) b
              WHERE p.PropertyKey = s.PropertyKey AND (s.EvidenceCode = N'BUDGET_SUBMITTED' OR b.StatusCode = N'APPROVED')))
          OR (s.EvidenceCode = N'RATE_APPROVED' AND EXISTS(SELECT 1 FROM app.RateChange r WHERE r.PropertyKey = s.PropertyKey AND r.StatusCode = N'APPROVED' AND r.DecidedAtUtc >= DATEADD(DAY, -30, CAST(@from AS DATETIME2(3)))))
          OR (s.EvidenceCode = N'TURNS_READY' AND EXISTS(SELECT 1 FROM app.TurnBoardItem b WHERE b.PropertyKey = s.PropertyKey AND b.MoveInDate BETWEEN @from AND @to)
              AND NOT EXISTS(SELECT 1 FROM app.TurnBoardItem b WHERE b.PropertyKey = s.PropertyKey AND b.MoveInDate BETWEEN @from AND @to AND b.StageCode <> N'READY'))
        """;

    public async Task<int> SweepAsync(DateTime now, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var cycles = (await c.QueryAsync<CycleRow>(new CommandDefinition(
            "SELECT CycleKey, PublicId AS Id, TemplateCode, PeriodStartDate, CompletedAtUtc FROM app.Cycle WHERE CompletedAtUtc IS NULL", cancellationToken: ct))).ToList();
        var moved = 0;
        foreach (var cycle in cycles)
        {
            if (CycleRules.Find(cycle.TemplateCode) is not { } template) continue;
            await using var t = await c.BeginTransactionAsync(ct);
            var steps = (await c.QueryAsync<CycleStepRow>(new CommandDefinition(StepSelect.Replace("app.CycleStep s", "app.CycleStep s WITH (UPDLOCK)") + " WHERE s.CycleKey = @CycleKey ORDER BY s.Position",
                new { userKey = 0L, now, cycle.CycleKey }, t, cancellationToken: ct))).ToList();
            var from = cycle.PeriodStartDate;
            var to = CycleRules.PeriodEnd(template.Rhythm, from);
            // Commentary is monthly: a quarter's is that of its last month.
            var month = template.Rhythm == CycleRules.Quarterly ? new DateOnly(to.Year, to.Month, 1) : from;
            var evidenced = (await c.QueryAsync<long>(new CommandDefinition(EvidenceSql, new
            {
                cycleKey = cycle.CycleKey, from, to, month, today, year = from.Year, amount = PlanParameters.VarianceAmount, percent = PlanParameters.VariancePercent,
            }, t, cancellationToken: ct))).ToHashSet();
            var (opened, completed) = CycleRules.Advance(steps.Select(s => s.State).ToList(), evidenced);
            if (opened.Count > 0)
                await c.ExecuteAsync(new CommandDefinition("UPDATE app.CycleStep SET StateCode = N'OPEN', OpenedAtUtc = @now WHERE CycleStepKey IN @opened", new { opened, now }, t, cancellationToken: ct));
            if (completed.Count > 0)
                await c.ExecuteAsync(new CommandDefinition("UPDATE app.CycleStep SET StateCode = N'DONE', CompletedAtUtc = @now WHERE CycleStepKey IN @completed", new { completed, now }, t, cancellationToken: ct));
            moved += opened.Count + completed.Count;

            var label = $"{template.Label}, {CycleRules.PeriodLabel(template.Rhythm, from)}";
            var done = steps.Where(s => s.StateCode == CycleRules.Done).Select(s => s.StepKey).Concat(completed).ToHashSet();
            // A step that opened and completed in the same pass needs nobody.
            foreach (var s in steps.Where(s => opened.Contains(s.StepKey) && !done.Contains(s.StepKey) && s.OwnerUserKey is not null))
                await TellAsync(c, t, "CYCLE_STEP_OPEN", cycle, s, label, now, ct);
            var late = steps.Where(s => !done.Contains(s.StepKey) && s.DueDate < today && (s.StateCode == CycleRules.Open || opened.Contains(s.StepKey))).Select(s => s.StepKey).ToList();
            if (late.Count > 0)
            {
                var fresh = (await c.QueryAsync<long>(new CommandDefinition(
                    "UPDATE app.CycleStep SET OverdueToldAtUtc = @now OUTPUT inserted.CycleStepKey WHERE CycleStepKey IN @late AND OverdueToldAtUtc IS NULL", new { late, now }, t, cancellationToken: ct))).ToHashSet();
                foreach (var s in steps.Where(s => fresh.Contains(s.StepKey) && s.OwnerUserKey is not null && !opened.Contains(s.StepKey)))
                    await TellAsync(c, t, "CYCLE_STEP_OVERDUE", cycle, s, label, now, ct);
            }
            if (done.Count == steps.Count)
                await c.ExecuteAsync(new CommandDefinition("UPDATE app.Cycle SET CompletedAtUtc = @now WHERE CycleKey = @CycleKey", new { cycle.CycleKey, now }, t, cancellationToken: ct));
            await t.CommitAsync(ct);
        }
        return moved;
    }

    private Task TellAsync(DbConnection c, DbTransaction t, string code, CycleRow cycle, CycleStepRow step, string label, DateTime now, CancellationToken ct)
    {
        var title = code == "CYCLE_STEP_OPEN" ? step.Title : $"Late: {step.Title}";
        var where = step.PropertyName is null ? label : $"{label}, {step.PropertyName}";
        return hub.PublishAsync(c, t, new CommMessage(code, [step.OwnerUserKey!.Value], title,
            string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{where}. Due {step.DueDate:d MMM yyyy}."), now)
        {
            SubjectId = step.Id, PropertyKey = step.PropertyKey, Route = $"/work/cycles/{cycle.Id:D}", DedupText = $"{code}:{step.Id:D}",
        }, ct);
    }
}
