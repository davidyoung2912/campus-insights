using Dapper;

namespace CampusInsights.Api.Data;

public sealed class MgrPropertyRow { public long PropertyKey { get; set; } public Guid PropertyId { get; set; } public string Name { get; set; } = ""; public string? TimeZone { get; set; } }
public sealed class MgrContactRow { public long PropertyKey { get; set; } public string Kind { get; set; } = ""; public string GivenName { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } public DateTime? AnsweredAtUtc { get; set; } public string FollowUp { get; set; } = ""; public bool Open { get; set; } }
public sealed class MgrWindowRow { public long PropertyKey { get; set; } public int Weekday { get; set; } public int Capacity { get; set; } public string? HostName { get; set; } }
public sealed class MgrBookingRow { public long PropertyKey { get; set; } public DateTime SlotDate { get; set; } public string Status { get; set; } = ""; public string? HostName { get; set; } }
public sealed class MgrHandoffRow { public long PropertyKey { get; set; } public string Status { get; set; } = ""; public DateTime UpdatedAtUtc { get; set; } }
public sealed class MgrConcessionRow { public long PropertyKey { get; set; } public string Name { get; set; } = ""; public decimal AmountPerBed { get; set; } public int BedCap { get; set; } public int BedsUsed { get; set; } public decimal? MaxAmount { get; set; } public int? MaxCap { get; set; } }
public sealed class MgrFindingRow { public long FindingKey { get; set; } public Guid Id { get; set; } public long PropertyKey { get; set; } public string RuleCode { get; set; } = ""; public string RuleName { get; set; } = ""; public int RuleVersion { get; set; } public string Severity { get; set; } = ""; public string State { get; set; } = ""; public string Title { get; set; } = ""; public string Summary { get; set; } = ""; public DateTime OpenedAtUtc { get; set; } }
public sealed class MgrEvidenceRow { public long FindingKey { get; set; } public string Label { get; set; } = ""; public decimal? Actual { get; set; } public decimal? Threshold { get; set; } public string Unit { get; set; } = ""; public string? Period { get; set; } }
public sealed class MgrReviewRow { public long FindingKey { get; set; } public string State { get; set; } = ""; public string? Owner { get; set; } public string? Reason { get; set; } public DateTime? DeferUntil { get; set; } public string By { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class MgrOwnerRow { public long PropertyKey { get; set; } public long UserKey { get; set; } public Guid Id { get; set; } public string Name { get; set; } = ""; }
public sealed class MgrPlanRow { public long PlanKey { get; set; } public Guid Id { get; set; } public long PropertyKey { get; set; } public string Measure { get; set; } = ""; public decimal? Baseline { get; set; } public DateTime BaselineDate { get; set; } public decimal Target { get; set; } public string Owner { get; set; } = ""; public DateTime ReviewOn { get; set; } public string Tactics { get; set; } = ""; public string Status { get; set; } = ""; }
public sealed class MgrMilestoneRow { public long PlanKey { get; set; } public Guid Id { get; set; } public string Title { get; set; } = ""; public DateTime DueDate { get; set; } public bool Done { get; set; } }
public sealed class MgrCheckRow { public long PlanKey { get; set; } public DateTime CheckedOn { get; set; } public decimal? Value { get; set; } public string? Note { get; set; } public string By { get; set; } = ""; }
public sealed class MgrBriefRow { public Guid Id { get; set; } public DateTime WeekStart { get; set; } public string Content { get; set; } = ""; public string Status { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } public DateTime? ApprovedAtUtc { get; set; } }

public sealed record ManagerOperationsRows(IReadOnlyList<MgrPropertyRow> Properties, IReadOnlyList<MgrContactRow> Contacts, IReadOnlyList<MgrWindowRow> Windows, IReadOnlyList<MgrBookingRow> Bookings,
    IReadOnlyList<MgrHandoffRow> Handoffs, IReadOnlyList<MgrConcessionRow> Concessions);
public sealed record ManagerRecoveryRows(IReadOnlyList<MgrPropertyRow> Properties, IReadOnlyList<MgrOwnerRow> Owners, IReadOnlyList<MgrFindingRow> Findings, IReadOnlyList<MgrEvidenceRow> Evidence,
    IReadOnlyList<MgrReviewRow> Reviews, IReadOnlyList<MgrPlanRow> Plans, IReadOnlyList<MgrMilestoneRow> Milestones, IReadOnlyList<MgrCheckRow> Checks, IReadOnlyList<MgrBriefRow> Briefs);
public sealed record NewRecoveryPlan(long PropertyKey, string Measure, decimal? Baseline, DateOnly BaselineDate, decimal Target, long OwnerKey, DateOnly ReviewOn, string Tactics, IReadOnlyList<(string Title, DateOnly DueOn)> Milestones);

/// <summary>
/// The leasing manager's records (LSG15). Every read and write is limited to the signed-in person's properties through <c>app.fnAllowedProperty</c> in SQL; a brief is its author's alone.
/// A write answers false (or null) when the record is not there for this person or is no longer as expected.
/// </summary>
public interface ILeasingManagerStore
{
    Task<ManagerOperationsRows> OperationsAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, DateOnly from, DateOnly to, CancellationToken ct);
    Task<ManagerRecoveryRows> RecoveryAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    Task<bool> ReviewFindingAsync(long userKey, long findingKey, string state, long? ownerKey, string? reason, DateOnly? deferUntil, DateTime nowUtc, CancellationToken ct);
    Task<Guid?> AddPlanAsync(long userKey, NewRecoveryPlan plan, DateTime nowUtc, CancellationToken ct);
    Task<bool> SetMilestoneAsync(long userKey, Guid planId, Guid milestoneId, bool done, DateTime nowUtc, CancellationToken ct);
    Task<bool> AddCheckAsync(long userKey, Guid planId, DateOnly today, decimal? value, string? note, DateTime nowUtc, CancellationToken ct);
    Task<bool> ClosePlanAsync(long userKey, Guid planId, string status, DateTime nowUtc, CancellationToken ct);
    Task<Guid> AddBriefAsync(long userKey, DateOnly weekStart, string content, DateTime nowUtc, CancellationToken ct);
    Task<bool> ApproveBriefAsync(long userKey, Guid briefId, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperLeasingManagerStore(IDbConnectionFactory db) : ILeasingManagerStore
{
    private const string Mine = " JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = ";
    private const string PropertiesSql = "SELECT p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName AS Name, p.PropertyTimeZone AS TimeZone FROM dw.DimProperty p" + Mine + "p.PropertyKey WHERE p.IsActive = 1 ORDER BY p.PropertyName";
    /// <summary>True when the plan is at one of the person's properties and still open.</summary>
    private const string OwnOpenPlan = " FROM app.LeasingRecoveryPlan pl" + Mine + "pl.PropertyKey WHERE pl.PublicId = @planId AND pl.StatusCode = N'OPEN' ";

    public async Task<ManagerOperationsRows> OperationsAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, DateOnly from, DateOnly to, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, nowUtc, sinceUtc, from = from.ToDateTime(TimeOnly.MinValue), to = to.ToDateTime(TimeOnly.MinValue) };
        async Task<List<T>> Read<T>(string sql) => (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();

        // A first human response is the earlier of "marked contacted" and the first recorded outbound contact. An automated acknowledgement is neither.
        var leads = await Read<MgrContactRow>("""
            SELECT l.PropertyKey, N'Lead' AS Kind, l.GivenName, l.CreatedAtUtc, l.FollowUpCode AS FollowUp, CAST(CASE WHEN l.StatusCode = N'NEW' THEN 1 ELSE 0 END AS BIT) AS [Open],
                   (SELECT MIN(x.Moment) FROM (VALUES (l.ContactedAtUtc), ((SELECT MIN(i.AtUtc) FROM app.LeasingInteraction i WHERE i.PropertyKey = l.PropertyKey AND i.Email = l.Email AND i.DirectionCode = N'OUT' AND i.AtUtc >= l.CreatedAtUtc))) x(Moment)) AS AnsweredAtUtc
            FROM app.LeasingLead l JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = l.PropertyKey
            WHERE l.CreatedAtUtc >= @sinceUtc AND l.CreatedAtUtc <= @nowUtc
            UNION ALL
            SELECT q.PropertyKey, N'Question', q.GivenName, q.CreatedAtUtc, q.FollowUpCode, CAST(CASE WHEN q.StatusCode = N'NEW' THEN 1 ELSE 0 END AS BIT), q.AnsweredAtUtc
            FROM app.LeasingQuestion q JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = q.PropertyKey
            WHERE q.CreatedAtUtc >= @sinceUtc AND q.CreatedAtUtc <= @nowUtc
            """);
        return new ManagerOperationsRows(
            await Read<MgrPropertyRow>(PropertiesSql),
            leads,
            await Read<MgrWindowRow>("SELECT w.PropertyKey, w.WeekdayNumber AS Weekday, w.Capacity, w.HostName FROM app.LeasingTourWindow w" + Mine + "w.PropertyKey"),
            await Read<MgrBookingRow>("SELECT b.PropertyKey, b.SlotDate, b.StatusCode AS Status, b.HostName FROM app.LeasingTourBooking b" + Mine + "b.PropertyKey WHERE b.SlotDate BETWEEN @from AND @to"),
            await Read<MgrHandoffRow>("SELECT h.PropertyKey, h.StatusCode AS Status, h.UpdatedAtUtc FROM app.LeasingHandoff h" + Mine + "h.PropertyKey WHERE h.UpdatedAtUtc >= @sinceUtc"),
            await Read<MgrConcessionRow>("""
                SELECT x.PropertyKey, x.ProgramName AS Name, x.AmountPerBed, x.BedCap, x.BedsUsed, o.MaxAmountPerBed AS MaxAmount, o.MaxBedCap AS MaxCap
                FROM app.ConcessionProgram x JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = x.PropertyKey
                OUTER APPLY (SELECT TOP(1) p.MaxAmountPerBed, p.MaxBedCap FROM app.LeasingOfferPolicy p WHERE p.PropertyKey = x.PropertyKey AND p.EffectiveDate <= CAST(@nowUtc AS DATE) ORDER BY p.EffectiveDate DESC) o
                WHERE x.StatusCode = N'ACTIVE' ORDER BY x.ProgramName
                """));
    }

    public async Task<ManagerRecoveryRows> RecoveryAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, nowUtc };
        async Task<List<T>> Read<T>(string sql) => (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
        const string Findings = " FROM mycroft.Finding f JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey = f.MonitorRuleVersionKey JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = v.MonitorRuleKey"
            + Mine + "f.PropertyKey WHERE r.FamilyCode = N'LEASING' AND f.StateCode IN(N'ACTIVE',N'ACKNOWLEDGED',N'IN_PROGRESS',N'MONITORING_RECOVERY',N'QUALIFIED',N'BASELINED',N'ESCALATED',N'REOPENED')";

        return new ManagerRecoveryRows(
            await Read<MgrPropertyRow>(PropertiesSql),
            await Read<MgrOwnerRow>("""
                SELECT p.PropertyKey, u.AppUserKey AS UserKey, u.PublicId AS Id, u.DisplayName AS Name
                FROM app.AppUser u
                CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @nowUtc) p
                JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey
                WHERE u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = N'LEASING_STAFF'
                ORDER BY u.DisplayName
                """),
            await Read<MgrFindingRow>("SELECT f.FindingKey, f.PublicId AS Id, f.PropertyKey, r.RuleCode, r.RuleName, v.VersionNumber AS RuleVersion, f.SeverityCode AS Severity, f.StateCode AS State, f.TitleText AS Title, f.SummaryText AS Summary, f.OpenedAtUtc" + Findings + " ORDER BY f.OpenedAtUtc DESC"),
            await Read<MgrEvidenceRow>("SELECT e.FindingKey, e.LabelText AS Label, e.ActualValue AS Actual, e.ThresholdValue AS Threshold, e.UnitCode AS Unit, e.PeriodText AS Period FROM mycroft.FindingEvidence e WHERE e.FindingKey IN (SELECT f.FindingKey" + Findings + ") ORDER BY e.FindingKey, e.EvidenceSequence"),
            await Read<MgrReviewRow>("SELECT x.FindingKey, x.StateCode AS State, o.DisplayName AS Owner, x.ReasonCode AS Reason, x.DeferUntil, b.DisplayName AS [By], x.AtUtc FROM app.LeasingFindingReview x JOIN app.AppUser b ON b.AppUserKey = x.ByUserKey LEFT JOIN app.AppUser o ON o.AppUserKey = x.OwnerUserKey WHERE x.FindingKey IN (SELECT f.FindingKey" + Findings + ") ORDER BY x.LeasingFindingReviewKey DESC"),
            await Read<MgrPlanRow>("SELECT pl.LeasingRecoveryPlanKey AS PlanKey, pl.PublicId AS Id, pl.PropertyKey, pl.MeasureCode AS Measure, pl.BaselineValue AS Baseline, pl.BaselineDate, pl.TargetValue AS Target, u.DisplayName AS Owner, pl.ReviewOn, pl.TacticCodes AS Tactics, pl.StatusCode AS Status FROM app.LeasingRecoveryPlan pl JOIN app.AppUser u ON u.AppUserKey = pl.OwnerUserKey" + Mine + "pl.PropertyKey ORDER BY pl.LeasingRecoveryPlanKey DESC"),
            await Read<MgrMilestoneRow>("SELECT m.LeasingRecoveryPlanKey AS PlanKey, m.PublicId AS Id, m.TitleText AS Title, m.DueDate, CAST(CASE WHEN m.DoneAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Done FROM app.LeasingRecoveryMilestone m JOIN app.LeasingRecoveryPlan pl ON pl.LeasingRecoveryPlanKey = m.LeasingRecoveryPlanKey" + Mine + "pl.PropertyKey ORDER BY m.DueDate, m.LeasingRecoveryMilestoneKey"),
            await Read<MgrCheckRow>("SELECT k.LeasingRecoveryPlanKey AS PlanKey, k.CheckedOn, k.MeasureValue AS [Value], k.NoteText AS Note, u.DisplayName AS [By] FROM app.LeasingRecoveryCheck k JOIN app.LeasingRecoveryPlan pl ON pl.LeasingRecoveryPlanKey = k.LeasingRecoveryPlanKey JOIN app.AppUser u ON u.AppUserKey = k.ByUserKey" + Mine + "pl.PropertyKey ORDER BY k.LeasingRecoveryCheckKey DESC"),
            await Read<MgrBriefRow>("SELECT TOP(10) PublicId AS Id, WeekStart, ContentJson AS Content, StatusCode AS Status, CreatedAtUtc, ApprovedAtUtc FROM app.LeasingBrief WHERE CreatedByUserKey = @userKey ORDER BY LeasingBriefKey DESC"));
    }

    public async Task<bool> ReviewFindingAsync(long userKey, long findingKey, string state, long? ownerKey, string? reason, DateOnly? deferUntil, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingFindingReview(FindingKey, StateCode, OwnerUserKey, ReasonCode, DeferUntil, ByUserKey, AtUtc)
            SELECT f.FindingKey, @state, @ownerKey, @reason, @deferUntil, @userKey, @nowUtc
            FROM mycroft.Finding f JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = f.PropertyKey
            WHERE f.FindingKey = @findingKey
            """, new { userKey, findingKey, state, ownerKey, reason, deferUntil = deferUntil?.ToDateTime(TimeOnly.MinValue), nowUtc }, cancellationToken: ct)) == 1;
    }

    public async Task<Guid?> AddPlanAsync(long userKey, NewRecoveryPlan plan, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<(long Key, Guid Id)?>(new CommandDefinition("""
            INSERT INTO app.LeasingRecoveryPlan(PropertyKey, MeasureCode, BaselineValue, BaselineDate, TargetValue, OwnerUserKey, ReviewOn, TacticCodes, CreatedByUserKey, CreatedAtUtc)
            OUTPUT INSERTED.LeasingRecoveryPlanKey, INSERTED.PublicId
            SELECT al.PropertyKey, @Measure, @Baseline, @baselineDate, @Target, @OwnerKey, @reviewOn, @Tactics, @userKey, @nowUtc
            FROM app.fnAllowedProperty(@userKey, @nowUtc) al WHERE al.PropertyKey = @PropertyKey
            """, new { userKey, nowUtc, plan.PropertyKey, plan.Measure, plan.Baseline, baselineDate = plan.BaselineDate.ToDateTime(TimeOnly.MinValue), plan.Target, plan.OwnerKey, reviewOn = plan.ReviewOn.ToDateTime(TimeOnly.MinValue), plan.Tactics }, tx, cancellationToken: ct));
        if (row is not { } made) return null;
        foreach (var (title, dueOn) in plan.Milestones)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.LeasingRecoveryMilestone(LeasingRecoveryPlanKey, TitleText, DueDate) VALUES(@key, @title, @due)",
                new { key = made.Key, title, due = dueOn.ToDateTime(TimeOnly.MinValue) }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return made.Id;
    }

    public async Task<bool> SetMilestoneAsync(long userKey, Guid planId, Guid milestoneId, bool done, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE m SET DoneAtUtc = CASE WHEN @done = 1 THEN @nowUtc END FROM app.LeasingRecoveryMilestone m WHERE m.PublicId = @milestoneId AND m.LeasingRecoveryPlanKey IN (SELECT pl.LeasingRecoveryPlanKey" + OwnOpenPlan + ")",
            new { userKey, planId, milestoneId, done, nowUtc }, cancellationToken: ct)) == 1;
    }

    public async Task<bool> AddCheckAsync(long userKey, Guid planId, DateOnly today, decimal? value, string? note, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "INSERT INTO app.LeasingRecoveryCheck(LeasingRecoveryPlanKey, CheckedOn, MeasureValue, NoteText, ByUserKey, AtUtc) SELECT pl.LeasingRecoveryPlanKey, @today, @value, @note, @userKey, @nowUtc" + OwnOpenPlan,
            new { userKey, planId, today = today.ToDateTime(TimeOnly.MinValue), value, note, nowUtc }, cancellationToken: ct)) == 1;
    }

    public async Task<bool> ClosePlanAsync(long userKey, Guid planId, string status, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE pl SET StatusCode = @status, ClosedAtUtc = @nowUtc" + OwnOpenPlan,
            new { userKey, planId, status, nowUtc }, cancellationToken: ct)) == 1;
    }

    public async Task<Guid> AddBriefAsync(long userKey, DateOnly weekStart, string content, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<Guid>(new CommandDefinition(
            "INSERT INTO app.LeasingBrief(WeekStart, ContentJson, CreatedByUserKey, CreatedAtUtc) OUTPUT INSERTED.PublicId VALUES(@weekStart, @content, @userKey, @nowUtc)",
            new { userKey, weekStart = weekStart.ToDateTime(TimeOnly.MinValue), content, nowUtc }, cancellationToken: ct));
    }

    public async Task<bool> ApproveBriefAsync(long userKey, Guid briefId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingBrief SET StatusCode = N'APPROVED', ApprovedAtUtc = @nowUtc WHERE PublicId = @briefId AND CreatedByUserKey = @userKey AND StatusCode = N'DRAFT'",
            new { userKey, briefId, nowUtc }, cancellationToken: ct)) == 1;
    }
}
