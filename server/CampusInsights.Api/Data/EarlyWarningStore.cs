using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A property the person can see. The key stays inside the server.</summary>
public sealed record EarlyPlace(long Key, Guid Id, string Name);

/// <summary>Something a knock-on rule found. <see cref="SubjectCode"/> makes it one alert a week; the label is a vendor, project, campus or feed name, never a person.</summary>
public sealed class KnockOnFinding
{
    public string RuleCode { get; set; } = "";
    public string SubjectCode { get; set; } = "";
    public long? PropertyKey { get; set; }
    public string? Label { get; set; }
    public int Count { get; set; }
}

public interface IEarlyWarningStore
{
    Task<IReadOnlyList<EarlyPlace>> PlacesAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>Dated things from every source inside the window, plus late ones still open, for the person's properties.</summary>
    Task<IReadOnlyList<HorizonFact>> FactsAsync(long userKey, DateTime now, DateOnly today, DateOnly until, CancellationToken ct);
    /// <summary>The property and duty pairs that have someone named.</summary>
    Task<IReadOnlySet<(long PropertyKey, string Duty)>> OwnedAsync(long userKey, DateTime now, CancellationToken ct);

    /// <summary>Raises what the enabled rules find and tells the receivers, in one transaction. Returns how many alerts were new.</summary>
    Task<int> RaiseAsync(DateTime now, DateOnly today, CancellationToken ct);
    Task<IReadOnlyList<KnockOnAlertData>> AlertsAsync(long userKey, DateTime since, CancellationToken ct);
    /// <summary>False when the alert is not the person's.</summary>
    Task<bool> RespondAsync(long userKey, Guid alertId, string response, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<KnockOnRuleData>> RulesAsync(CancellationToken ct);
    Task<bool> SetRuleAsync(string code, bool enabled, DateTime now, CancellationToken ct);

    Task<IReadOnlyList<HeadsUpData>> HeadsUpsAsync(long userKey, DateTime now, bool mayManage, CancellationToken ct);
    Task<Guid> RaiseHeadsUpAsync(long userKey, DateTime now, EarlyPlace place, string dutyCode, string text, DateOnly expected, CancellationToken ct);
    /// <summary>Null when the person cannot see it; false when it is already closed or not theirs to close.</summary>
    Task<bool?> CloseHeadsUpAsync(long userKey, DateTime now, Guid id, string outcome, bool mayManage, CancellationToken ct);
}

public sealed class DapperEarlyWarningStore(IDbConnectionFactory db, ICommHub hub) : IEarlyWarningStore
{
    private const string Allowed = "SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @now)";

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);
    private static int Key(DateOnly d) => d.Year * 10000 + d.Month * 100 + d.Day;

    public async Task<IReadOnlyList<EarlyPlace>> PlacesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(long Key, Guid Id, string Name)>(new CommandDefinition(
                "SELECT p.PropertyKey, p.PublicId, p.PropertyName FROM app.fnAllowedProperty(@userKey, @now) a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey WHERE p.IsActive = 1 ORDER BY p.PropertyName",
                new { userKey, now }, cancellationToken: ct)))
            .Select(x => new EarlyPlace(x.Key, x.Id, x.Name)).ToList();
    }

    private sealed class FactRow
    {
        public string Kind { get; set; } = "";
        public long? PropertyKey { get; set; }
        public DateOnly Date { get; set; }
        public int Count { get; set; }
        public string? Label { get; set; }
        public bool WillMiss { get; set; }
        public bool? HasActivity { get; set; }
        public string? Basis { get; set; }
    }

    private sealed class TurnRow
    {
        public long PropertyKey { get; set; }
        public string StageCode { get; set; } = "";
        public DateOnly MoveInDate { get; set; }
        public DateOnly StageEnteredDate { get; set; }
    }

    // Each branch gives Kind, PropertyKey (null for company-wide things), Date, Count, Label, WillMiss, HasActivity and Basis. Only what was known at the business date.
    private const string FactSql = $"""
        SELECT N'MOVE_IN' AS Kind, l.PropertyKey, CONVERT(DATE, CONVERT(CHAR(8), l.LeaseStartDateKey), 112) AS [Date], COUNT(*) AS [Count], CAST(NULL AS NVARCHAR(200)) AS Label,
          CAST(0 AS BIT) AS WillMiss, CAST(NULL AS BIT) AS HasActivity, CAST(NULL AS NVARCHAR(200)) AS Basis
        FROM dw.FactLeaseAgreement l WHERE l.LeaseStatusCode = N'EXECUTED' AND l.ExecutedDateKey <= @todayKey AND l.LeaseStartDateKey BETWEEN @todayKey AND @untilKey AND l.PropertyKey IN({Allowed})
        GROUP BY l.PropertyKey, l.LeaseStartDateKey
        UNION ALL
        SELECT N'MOVE_OUT', l.PropertyKey, CONVERT(DATE, CONVERT(CHAR(8), l.LeaseEndDateKey), 112), COUNT(*), NULL, 0, NULL, NULL
        FROM dw.FactLeaseAgreement l WHERE l.LeaseStatusCode = N'EXECUTED' AND l.ExecutedDateKey <= @todayKey AND l.LeaseEndDateKey BETWEEN @todayKey AND @untilKey AND l.PropertyKey IN({Allowed})
        GROUP BY l.PropertyKey, l.LeaseEndDateKey
        UNION ALL
        SELECT N'RENEWAL', f.PropertyKey, f.DeadlineDate, COUNT(*), NULL, 0, NULL, NULL
        FROM dw.FactRenewalOffer f WHERE f.OfferDate <= @today AND (f.ResponseDate IS NULL OR f.ResponseDate > @today) AND f.DeadlineDate BETWEEN @lateFrom AND @until AND f.PropertyKey IN({Allowed})
        GROUP BY f.PropertyKey, f.DeadlineDate
        UNION ALL
        SELECT N'CONTRACT', k.PropertyKey, k.EndDate, 1, v.VendorName, 0, NULL, NULL
        FROM dw.FactVendorContract k JOIN dw.DimVendor v ON v.VendorKey = k.VendorKey WHERE k.StartDate <= @today AND k.EndDate BETWEEN @today AND @until AND k.PropertyKey IN({Allowed})
        UNION ALL
        SELECT N'CERTIFICATE', k.PropertyKey, k.InsuranceExpiryDate, 1, v.VendorName, 0, NULL, NULL
        FROM dw.FactVendorContract k JOIN dw.DimVendor v ON v.VendorKey = k.VendorKey WHERE k.StartDate <= @today AND k.EndDate >= @today AND k.InsuranceExpiryDate BETWEEN @lateFrom AND @until AND k.PropertyKey IN({Allowed})
        UNION ALL
        SELECT N'OBLIGATION', a.PropertyKey, o.DueDate, 1, o.ObligationName, 0, CAST(CASE WHEN o.EvidenceStatusCode = N'NOT_STARTED' AND o.DueDate <= DATEADD(DAY, @obligationDays, @today) THEN 0 ELSE 1 END AS BIT), NULL
        FROM dw.FactPartnershipObligation o JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = o.PartnershipAgreementKey
        WHERE (o.ObligationStatusCode <> N'COMPLETE' OR o.EvidenceStatusCode <> N'COMPLETE') AND o.DueDate BETWEEN @lateFrom AND @until AND a.PropertyKey IN({Allowed})
        UNION ALL
        SELECT N'LEGAL', NULL, o.DueDate, 1, o.ObligationName, 0, CAST(CASE WHEN o.EvidenceStatusCode = N'NOT_STARTED' AND o.DueDate <= DATEADD(DAY, @obligationDays, @today) THEN 0 ELSE 1 END AS BIT), NULL
        FROM dw.FactLegalObligation o WHERE (o.ObligationStatusCode <> N'COMPLETE' OR o.EvidenceStatusCode <> N'COMPLETE') AND o.DueDate BETWEEN @lateFrom AND @until
        UNION ALL
        SELECT N'MILESTONE', p.PropertyKey, m.ForecastDate, 1, CONCAT(p.ProjectName, N': ', m.MilestoneName), CAST(CASE WHEN m.ForecastDate > DATEADD(DAY, @slipDays, m.BaselineDate) THEN 1 ELSE 0 END AS BIT), NULL,
          CASE WHEN m.ForecastDate > m.BaselineDate THEN CONCAT(N'Project forecast date, ', DATEDIFF(DAY, m.BaselineDate, m.ForecastDate), N' days after its baseline.') END
        FROM dw.FactProjectMilestone m JOIN dw.DimProject p ON p.ProjectKey = m.ProjectKey
        WHERE (m.ActualDate IS NULL OR m.ActualDate > @today) AND m.ForecastDate BETWEEN @lateFrom AND @until AND (p.PropertyKey IS NULL OR p.PropertyKey IN({Allowed}))
        UNION ALL
        SELECT N'CLOSE', t.PropertyKey, t.DueDate, COUNT(*), NULL, 0, NULL, NULL
        FROM dw.FactCloseTask t WHERE t.MonthStartDate <= @today AND (t.CompletedDate IS NULL OR t.CompletedDate > @today) AND t.DueDate BETWEEN @lateFrom AND @until AND t.PropertyKey IN({Allowed})
        GROUP BY t.PropertyKey, t.DueDate
        UNION ALL
        SELECT N'PACK', NULL, m.NextMeetingDate, 1, m.Title, 0, NULL, NULL
        FROM app.MeetingPack m WHERE m.OwnerUserKey = @userKey AND m.IsActive = 1 AND m.NextMeetingDate BETWEEN @lateFrom AND @until
        UNION ALL
        SELECT N'DEBT', l.PropertyKey, l.MaturityDate, 1, l.LoanCode, 0, NULL, NULL
        FROM dw.FactLoan l WHERE l.MaturityDate BETWEEN @today AND @until AND l.PropertyKey IN({Allowed})
        UNION ALL
        SELECT N'INSURANCE', i.PropertyKey, i.ExpiryDate, 1, i.PolicyCode, 0, NULL, NULL
        FROM dw.FactInsurancePolicy i WHERE i.ExpiryDate BETWEEN @today AND @until AND i.PropertyKey IN({Allowed})
        UNION ALL
        SELECT N'HEADS_UP', h.PropertyKey, h.ExpectedDate, 1, h.NoteText, 0, NULL, NULL
        FROM app.HeadsUp h WHERE h.ClosedAtUtc IS NULL AND h.ExpectedDate BETWEEN @lateFrom AND @until AND h.PropertyKey IN({Allowed})
        """;

    public async Task<IReadOnlyList<HorizonFact>> FactsAsync(long userKey, DateTime now, DateOnly today, DateOnly until, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new
        {
            userKey, now, today, until, todayKey = Key(today), untilKey = Key(until), lateFrom = today.AddDays(-EarlyWarningRules.LateDays),
            obligationDays = EarlyWarningRules.ObligationDays, slipDays = EarlyWarningRules.MilestoneSlipDays,
        };
        var facts = (await c.QueryAsync<FactRow>(new CommandDefinition(FactSql, args, cancellationToken: ct)))
            .Select(r => new HorizonFact(r.Kind, r.PropertyKey, r.Date, r.Count, r.Label, r.WillMiss, r.HasActivity, r.Basis)).ToList();

        // Turns are judged one at a time by the turn board's own rule, then counted by property, date and judgement.
        var turns = await c.QueryAsync<TurnRow>(new CommandDefinition($"""
            SELECT b.PropertyKey, b.StageCode, b.MoveInDate, b.StageEnteredDate FROM app.TurnBoardItem b
            WHERE b.StageCode <> N'READY' AND b.MoveInDate BETWEEN @lateFrom AND @until AND b.PropertyKey IN({Allowed})
            """, args, cancellationToken: ct));
        facts.AddRange(turns
            .Select(t => (Turn: t, Risk: TurnRisk.Risk(t.StageCode, t.MoveInDate, today), Active: t.StageEnteredDate >= today.AddDays(-EarlyWarningRules.NoActivityDays)))
            .GroupBy(x => (x.Turn.PropertyKey, x.Turn.MoveInDate, WillMiss: x.Risk != TurnRisk.OnTrack))
            .Select(g => new HorizonFact("TURN", g.Key.PropertyKey, g.Key.MoveInDate, g.Count(), null, g.Key.WillMiss, g.Any(x => x.Active),
                g.Key.WillMiss ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Stages left need more days than remain, at {TurnParameters.DaysPerStage} days a stage (a starting value).") : null)));
        return facts;
    }

    public async Task<IReadOnlySet<(long PropertyKey, string Duty)>> OwnedAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var duties = string.Join(",", ResponsibilityRules.Duties.Select(d => d.Code));
        return (await c.QueryAsync<(long PropertyKey, string Duty)>(new CommandDefinition($"""
            SELECT a.PropertyKey, d.value AS Duty FROM app.fnAllowedProperty(@userKey, @now) a CROSS JOIN STRING_SPLIT(@duties, N',') d
            WHERE EXISTS(SELECT 1 FROM app.fnDutyCandidates(a.PropertyKey, d.value, @now))
            """, new { userKey, now, duties }, cancellationToken: ct))).ToHashSet();
    }

    // One row per rule, subject and property: what is true at the business date.
    private const string FindingSql = """
        SELECT N'TURN_SIGNED_BED' AS RuleCode, p.PropertyCode AS SubjectCode, p.PropertyKey, CAST(NULL AS NVARCHAR(160)) AS Label, COUNT(DISTINCT b.UnitKey) AS [Count]
        FROM app.TurnBoardItem b JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
        WHERE b.StageCode <> N'READY' AND b.MoveInDate BETWEEN DATEADD(DAY, -@turnDays, @today) AND DATEADD(DAY, @turnDays, @today)
          AND EXISTS(SELECT 1 FROM dw.BridgeLeaseSpaceAllocation s JOIN dw.FactLeaseAgreement l ON l.LeaseKey = s.LeaseKey LEFT JOIN dw.DimBed d ON d.BedKey = s.BedKey
              WHERE COALESCE(s.UnitKey, d.UnitKey) = b.UnitKey AND l.LeaseStatusCode = N'EXECUTED' AND l.ExecutedDateKey <= @todayKey AND l.LeaseStartDateKey <= CONVERT(INT, CONVERT(CHAR(8), DATEADD(DAY, @turnDays, b.MoveInDate), 112)) AND l.LeaseEndDateKey >= CONVERT(INT, CONVERT(CHAR(8), b.MoveInDate, 112)))
        GROUP BY p.PropertyCode, p.PropertyKey
        UNION ALL
        SELECT N'MILESTONE_SLIP', j.ProjectCode, j.PropertyKey, j.ProjectName, COUNT(*)
        FROM dw.FactProjectMilestone m JOIN dw.DimProject j ON j.ProjectKey = m.ProjectKey
        WHERE (m.ActualDate IS NULL OR m.ActualDate > @today) AND m.ForecastDate > DATEADD(DAY, @slipDays, m.BaselineDate) AND j.PropertyKey IS NOT NULL
        GROUP BY j.ProjectCode, j.PropertyKey, j.ProjectName
        UNION ALL
        SELECT N'RATE_APPROVED', p.PropertyCode, p.PropertyKey, NULL, COUNT(*)
        FROM app.RateChange r JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey
        WHERE r.StatusCode = N'APPROVED' AND r.DecidedAtUtc > DATEADD(DAY, -@rateDays, @now)
        GROUP BY p.PropertyCode, p.PropertyKey
        UNION ALL
        SELECT N'PACE_MOVED', p.PropertyCode, p.PropertyKey, t.AcademicTermName, 1
        FROM dw.FactLeasingPaceSnapshot s JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = s.AcademicTermKey
        CROSS APPLY(SELECT TOP(1) o.NetLeasedBeds, o.TargetBeds FROM dw.FactLeasingPaceSnapshot o WHERE o.PropertyKey = s.PropertyKey AND o.AcademicTermKey = s.AcademicTermKey
            AND o.SnapshotDateKey <= CONVERT(INT, CONVERT(CHAR(8), DATEADD(DAY, -@paceDays, @today), 112)) ORDER BY o.SnapshotDateKey DESC) w
        WHERE s.SnapshotDateKey = (SELECT MAX(x.SnapshotDateKey) FROM dw.FactLeasingPaceSnapshot x WHERE x.PropertyKey = s.PropertyKey AND x.AcademicTermKey = s.AcademicTermKey AND x.SnapshotDateKey <= @todayKey)
          AND s.SnapshotDateKey > CONVERT(INT, CONVERT(CHAR(8), DATEADD(DAY, -@paceDays, @today), 112)) AND s.TargetBeds > 0 AND w.TargetBeds > 0
          AND 100.0 * w.NetLeasedBeds / w.TargetBeds - 100.0 * s.NetLeasedBeds / s.TargetBeds > @pacePoints
        UNION ALL
        SELECT N'CONTRACT_LAPSE', CONCAT(p.PropertyCode, N':', v.VendorKey), p.PropertyKey, v.VendorName, 1
        FROM dw.FactVendorContract k JOIN dw.DimVendor v ON v.VendorKey = k.VendorKey JOIN dw.DimProperty p ON p.PropertyKey = k.PropertyKey
        WHERE k.StartDate <= @today AND k.EndDate >= @today AND (k.EndDate <= DATEADD(DAY, @contractDays, @today) OR k.InsuranceExpiryDate <= DATEADD(DAY, @contractDays, @today))
        GROUP BY p.PropertyCode, p.PropertyKey, v.VendorKey, v.VendorName
        UNION ALL
        SELECT N'VISIT_BLOCKED', p.PropertyCode, p.PropertyKey, NULL, COUNT(*)
        FROM app.CrewJobVisit x JOIN app.CrewJob j ON j.CrewJobKey = x.CrewJobKey JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey
        WHERE x.StatusCode = N'BLOCKED' AND x.ExceptionAtUtc <= @now
        GROUP BY p.PropertyCode, p.PropertyKey
        UNION ALL
        SELECT N'COST_OVER', CONCAT(p.PropertyCode, N':', u.UtilityCode), p.PropertyKey, LOWER(u.UtilityCode), 1
        FROM (SELECT PropertyKey, UtilityCode, MonthStartDate, SUM(Cost) AS Cost FROM dw.FactUtilityReading GROUP BY PropertyKey, UtilityCode, MonthStartDate) u
        JOIN (SELECT PropertyKey, UtilityCode, MonthStartDate, SUM(Cost) AS Cost FROM dw.FactUtilityReading GROUP BY PropertyKey, UtilityCode, MonthStartDate) y
          ON y.PropertyKey = u.PropertyKey AND y.UtilityCode = u.UtilityCode AND y.MonthStartDate = DATEADD(YEAR, -1, u.MonthStartDate)
        JOIN dw.DimProperty p ON p.PropertyKey = u.PropertyKey
        WHERE u.MonthStartDate = (SELECT MAX(z.MonthStartDate) FROM dw.FactUtilityReading z WHERE z.PropertyKey = u.PropertyKey AND z.UtilityCode = u.UtilityCode AND z.MonthStartDate < DATEADD(MONTH, DATEDIFF(MONTH, 0, @today), 0))
          AND y.Cost > 0 AND u.Cost > y.Cost * (1 + @costRise / 100.0)
        UNION ALL
        SELECT N'VACANT_SLOW_LEADS', p.PropertyCode, p.PropertyKey, NULL, w.Late
        FROM dw.DimProperty p
        CROSS APPLY(SELECT COUNT(*) AS Late FROM app.LeasingLeadWork l WHERE l.PropertyKey = p.PropertyKey AND l.NextDueOn < @today) w
        WHERE w.Late > 0 AND EXISTS(SELECT 1 FROM dw.FactStaffPosition s WHERE s.PropertyKey = p.PropertyKey AND s.FilledFte < s.BudgetedFte)
        UNION ALL
        SELECT N'MARKET_CHANGE', p.PropertyCode, p.PropertyKey, c.CampusName, 1
        FROM dw.DimProperty p JOIN dw.BridgePropertyCampus b ON b.PropertyKey = p.PropertyKey JOIN dw.DimCampus c ON c.CampusKey = b.CampusKey
        WHERE EXISTS(SELECT 1 FROM dw.FactSupplyPipeline s WHERE s.CampusKey = c.CampusKey AND s.SourceDate <= @today AND s.SourceDate > DATEADD(DAY, -90, @today) AND s.DeliveryYear >= YEAR(@today))
           OR EXISTS(SELECT 1 FROM dw.FactCampusEnrolment e JOIN dw.FactCampusEnrolment o ON o.CampusKey = e.CampusKey AND o.FallYear = e.FallYear - 1
                     WHERE e.CampusKey = c.CampusKey AND e.SourceDate <= @today AND e.FallYear = (SELECT MAX(z.FallYear) FROM dw.FactCampusEnrolment z WHERE z.CampusKey = c.CampusKey AND z.SourceDate <= @today)
                       AND e.Enrolment < o.Enrolment * (1 - @enrolmentFall / 100.0))
        GROUP BY p.PropertyCode, p.PropertyKey, c.CampusName
        UNION ALL
        SELECT N'DATA_STALE', d.DatasetCode, NULL, d.DatasetCode, 1 FROM ops.DatasetRefresh d WHERE d.DataStatusCode <> N'CURRENT'
        UNION ALL
        SELECT N'OBLIGATION_EVIDENCE', a.AgreementCode, a.PropertyKey, NULL, COUNT(*)
        FROM dw.FactPartnershipObligation o JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = o.PartnershipAgreementKey
        WHERE o.EvidenceStatusCode <> N'COMPLETE' AND o.DueDate BETWEEN @today AND DATEADD(DAY, @obligationDays, @today)
        GROUP BY a.AgreementCode, a.PropertyKey
        """;

    private sealed class Receiver
    {
        public long UserKey { get; set; }
        public string? Duty { get; set; }
    }

    private sealed record Raised(KnockOnKind Kind, KnockOnFinding Finding, long UserKey, string What);

    private static async Task<IReadOnlyList<Receiver>> ReceiversAsync(DbConnection c, DbTransaction t, KnockOnKind kind, long? propertyKey, DateTime now, CancellationToken ct)
    {
        // A feed has no property: the leads of open cases and the owners of packs due within the week are about to use it.
        if (kind.Code == "DATA_STALE")
            return (await c.QueryAsync<Receiver>(new CommandDefinition("""
                SELECT LeadUserKey AS UserKey, CAST(NULL AS NVARCHAR(20)) AS Duty FROM app.CaseFile WHERE StageCode <> N'CLOSED'
                UNION SELECT OwnerUserKey, NULL FROM app.MeetingPack WHERE IsActive = 1 AND NextMeetingDate <= DATEADD(DAY, 7, CAST(@now AS DATE))
                """, new { now }, t, cancellationToken: ct))).ToList();

        var found = new List<Receiver>();
        foreach (var duty in kind.Duties)
        {
            var key = await c.ExecuteScalarAsync<long?>(new CommandDefinition(
                "SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(@propertyKey, @duty, @now) ORDER BY CandidateRank", new { propertyKey, duty, now }, t, cancellationToken: ct));
            if (key is { } k) found.Add(new Receiver { UserKey = k, Duty = duty });
        }
        if (kind.Regional)
        {
            var key = await c.ExecuteScalarAsync<long?>(new CommandDefinition("""
                SELECT TOP(1) r.PrimaryUserKey FROM dw.DimProperty p JOIN app.Responsibility r ON r.RegionKey = p.RegionKey AND r.DutyCode = N'GENERAL'
                  AND r.EffectiveStartUtc <= @now AND (r.EffectiveEndUtc IS NULL OR r.EffectiveEndUtc > @now)
                WHERE p.PropertyKey = @propertyKey AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(r.PrimaryUserKey, @now) al WHERE al.PropertyKey = p.PropertyKey)
                """, new { propertyKey, now }, t, cancellationToken: ct));
            if (key is { } k) found.Add(new Receiver { UserKey = k, Duty = ResponsibilityRules.General });
        }
        // Someone who holds two of the duties is told once.
        return found.DistinctBy(r => r.UserKey).ToList();
    }

    public async Task<int> RaiseAsync(DateTime now, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var findings = (await c.QueryAsync<KnockOnFinding>(new CommandDefinition(FindingSql, new
        {
            now, today, todayKey = Key(today), turnDays = EarlyWarningRules.TurnAlertDays, slipDays = EarlyWarningRules.MilestoneSlipDays, rateDays = EarlyWarningRules.RateDays,
            paceDays = EarlyWarningRules.PaceDays, pacePoints = EarlyWarningRules.PacePoints, contractDays = EarlyWarningRules.ContractDays, costRise = EarlyWarningRules.CostRisePercent,
            enrolmentFall = EarlyWarningRules.EnrolmentFallPercent, obligationDays = EarlyWarningRules.ObligationDays,
        }, cancellationToken: ct))).ToList();

        await using var t = await c.BeginTransactionAsync(ct);
        var rules = (await c.QueryAsync<(long Key, string Code)>(new CommandDefinition(
            "SELECT KnockOnRuleKey, RuleCode FROM ops.KnockOnRule WHERE IsEnabled = 1", transaction: t, cancellationToken: ct))).ToDictionary(r => r.Code, r => r.Key, StringComparer.Ordinal);
        var period = EarlyWarningRules.Period(today);
        var raised = new List<Raised>();
        foreach (var finding in findings)
        {
            if (!rules.TryGetValue(finding.RuleCode, out var ruleKey) || EarlyWarningRules.KnockOn(finding.RuleCode) is not { } kind) continue;
            var what = EarlyWarningRules.What(finding.RuleCode, finding.Label, finding.Count);
            foreach (var receiver in await ReceiversAsync(c, t, kind, finding.PropertyKey, now, ct))
            {
                var added = await c.ExecuteAsync(new CommandDefinition("""
                    INSERT app.KnockOnAlert(KnockOnRuleKey, SubjectCode, PropertyKey, PeriodCode, RecipientUserKey, DutyCode, WhatText, RaisedAtUtc)
                    SELECT @ruleKey, @SubjectCode, @PropertyKey, @period, @UserKey, @Duty, @what, @now
                    WHERE NOT EXISTS(SELECT 1 FROM app.KnockOnAlert WITH (UPDLOCK, HOLDLOCK) WHERE KnockOnRuleKey = @ruleKey AND SubjectCode = @SubjectCode AND PeriodCode = @period AND RecipientUserKey = @UserKey)
                    """, new { ruleKey, finding.SubjectCode, finding.PropertyKey, period, receiver.UserKey, receiver.Duty, what, now }, t, cancellationToken: ct));
                if (added > 0) raised.Add(new Raised(kind, finding, receiver.UserKey, what));
            }
        }

        var summarised = EarlyWarningRules.Summarised(raised.Select(r => r.UserKey));
        foreach (var group in raised.Where(r => !summarised.Contains(r.UserKey)).GroupBy(r => (r.Kind.Code, r.Finding.SubjectCode)))
        {
            var first = group.First();
            await hub.PublishAsync(c, t, new CommMessage("KNOCKON_RAISED", group.Select(r => r.UserKey).ToList(), first.Kind.Label, first.What, now)
            {
                PropertyKey = first.Finding.PropertyKey, Route = "/work/ahead", DedupText = $"KO:{first.Kind.Code}:{first.Finding.SubjectCode}:{period}",
            }, ct);
        }
        foreach (var person in raised.Where(r => summarised.Contains(r.UserKey)).GroupBy(r => r.UserKey))
        {
            var count = person.Count();
            await hub.PublishAsync(c, t, new CommMessage("KNOCKON_SUMMARY", [person.Key], "Several things may affect your work",
                string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{count} new alerts are waiting."), now) { Route = "/work/ahead", Count = count }, ct);
        }
        await t.CommitAsync(ct);
        return raised.Count;
    }

    private sealed class AlertRow
    {
        public Guid Id { get; set; }
        public string RuleCode { get; set; } = "";
        public string What { get; set; } = "";
        public Guid? PropertyId { get; set; }
        public string? PropertyName { get; set; }
        public string? DutyCode { get; set; }
        public DateTime RaisedAtUtc { get; set; }
        public string? Response { get; set; }
    }

    public async Task<IReadOnlyList<KnockOnAlertData>> AlertsAsync(long userKey, DateTime since, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<AlertRow>(new CommandDefinition("""
            SELECT a.PublicId AS Id, r.RuleCode, a.WhatText AS What, p.PublicId AS PropertyId, p.PropertyName, a.DutyCode, a.RaisedAtUtc, a.ResponseCode AS Response
            FROM app.KnockOnAlert a JOIN ops.KnockOnRule r ON r.KnockOnRuleKey = a.KnockOnRuleKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            WHERE a.RecipientUserKey = @userKey AND a.RaisedAtUtc >= @since
            ORDER BY a.RaisedAtUtc DESC, a.KnockOnAlertKey DESC
            """, new { userKey, since }, cancellationToken: ct));
        return rows.Select(a =>
        {
            var kind = EarlyWarningRules.KnockOn(a.RuleCode);
            return new KnockOnAlertData(a.Id, a.RuleCode, kind?.Label ?? a.RuleCode, a.What, a.PropertyId, a.PropertyName,
                a.DutyCode is null ? null : ResponsibilityRules.Label(a.DutyCode), kind?.MightDo ?? "", Utc(a.RaisedAtUtc), a.Response);
        }).ToList();
    }

    public async Task<bool> RespondAsync(long userKey, Guid alertId, string response, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.KnockOnAlert SET ResponseCode = @response, RespondedAtUtc = @now WHERE PublicId = @alertId AND RecipientUserKey = @userKey",
            new { response, now, alertId, userKey }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<KnockOnRuleData>> RulesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<(string Code, bool Enabled, int Raised, int Answered, int NotRelevant)>(new CommandDefinition("""
            SELECT r.RuleCode, r.IsEnabled, COUNT(a.KnockOnAlertKey), COUNT(a.ResponseCode), COUNT(CASE WHEN a.ResponseCode = N'NOT_RELEVANT' THEN 1 END)
            FROM ops.KnockOnRule r LEFT JOIN app.KnockOnAlert a ON a.KnockOnRuleKey = r.KnockOnRuleKey
            GROUP BY r.RuleCode, r.IsEnabled
            """, cancellationToken: ct))).ToDictionary(r => r.Code, StringComparer.Ordinal);
        return EarlyWarningRules.KnockOns.Where(k => rows.ContainsKey(k.Code)).Select(k =>
        {
            var r = rows[k.Code];
            return new KnockOnRuleData(k.Code, k.Label, r.Enabled, r.Raised, r.Answered, r.NotRelevant, EarlyWarningRules.NotRelevantPercent(r.Answered, r.NotRelevant));
        }).ToList();
    }

    public async Task<bool> SetRuleAsync(string code, bool enabled, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE ops.KnockOnRule SET IsEnabled = @enabled, UpdatedAtUtc = @now WHERE RuleCode = @code",
            new { code, enabled, now }, cancellationToken: ct)) > 0;
    }

    private sealed class HeadsUpRow
    {
        public Guid Id { get; set; }
        public Guid PropertyId { get; set; }
        public string PropertyName { get; set; } = "";
        public string DutyCode { get; set; } = "";
        public string Text { get; set; } = "";
        public DateOnly ExpectedDate { get; set; }
        public long RaisedByKey { get; set; }
        public string RaisedByName { get; set; } = "";
        public DateTime RaisedAtUtc { get; set; }
        public long? OwnerKey { get; set; }
        public string? OwnerName { get; set; }
        public string? Outcome { get; set; }
        public DateTime? ClosedAtUtc { get; set; }
    }

    public async Task<IReadOnlyList<HeadsUpData>> HeadsUpsAsync(long userKey, DateTime now, bool mayManage, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<HeadsUpRow>(new CommandDefinition($"""
            SELECT h.PublicId AS Id, p.PublicId AS PropertyId, p.PropertyName, h.DutyCode, h.NoteText AS [Text], h.ExpectedDate, h.RaisedByUserKey AS RaisedByKey, r.DisplayName AS RaisedByName,
              h.RaisedAtUtc, h.OwnerUserKey AS OwnerKey, o.DisplayName AS OwnerName, h.OutcomeCode AS Outcome, h.ClosedAtUtc
            FROM app.HeadsUp h JOIN dw.DimProperty p ON p.PropertyKey = h.PropertyKey JOIN app.AppUser r ON r.AppUserKey = h.RaisedByUserKey LEFT JOIN app.AppUser o ON o.AppUserKey = h.OwnerUserKey
            WHERE h.PropertyKey IN({Allowed}) AND (h.ClosedAtUtc IS NULL OR h.ClosedAtUtc >= @since)
            ORDER BY CASE WHEN h.ClosedAtUtc IS NULL THEN 0 ELSE 1 END, h.ExpectedDate, h.HeadsUpKey
            """, new { userKey, now, since = now.AddDays(-EarlyWarningRules.ClosedShownDays) }, cancellationToken: ct));
        return rows.Select(h => new HeadsUpData(h.Id, h.PropertyId, h.PropertyName, h.DutyCode, ResponsibilityRules.Label(h.DutyCode), h.Text, h.ExpectedDate, h.RaisedByName,
            Utc(h.RaisedAtUtc), h.OwnerName, h.Outcome, h.ClosedAtUtc is { } at ? Utc(at) : null,
            h.ClosedAtUtc is null && (mayManage || h.RaisedByKey == userKey || h.OwnerKey == userKey))).ToList();
    }

    public async Task<Guid> RaiseHeadsUpAsync(long userKey, DateTime now, EarlyPlace place, string dutyCode, string text, DateOnly expected, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var owner = await c.ExecuteScalarAsync<long?>(new CommandDefinition(
            "SELECT TOP(1) AppUserKey FROM app.fnDutyCandidates(@Key, @dutyCode, @now) ORDER BY CandidateRank", new { place.Key, dutyCode, now }, t, cancellationToken: ct));
        var id = await c.ExecuteScalarAsync<Guid>(new CommandDefinition("""
            INSERT app.HeadsUp(PropertyKey, DutyCode, NoteText, ExpectedDate, RaisedByUserKey, RaisedAtUtc, OwnerUserKey)
            OUTPUT inserted.PublicId VALUES(@Key, @dutyCode, @text, @expected, @userKey, @now, @owner)
            """, new { place.Key, dutyCode, text, expected, userKey, now, owner }, t, cancellationToken: ct));
        if (owner is { } to && to != userKey)
            // The words stay on the record: the notice says only what it is about and where.
            await hub.PublishAsync(c, t, new CommMessage("HEADSUP_RAISED", [to], "A heads-up for your duty", $"{ResponsibilityRules.Label(dutyCode)}: {place.Name}.", now)
            {
                SubjectId = id, PropertyKey = place.Key, Route = "/work/ahead", ActorUserKey = userKey, DedupText = $"HU:{id:N}",
            }, ct);
        await t.CommitAsync(ct);
        return id;
    }

    public async Task<bool?> CloseHeadsUpAsync(long userKey, DateTime now, Guid id, string outcome, bool mayManage, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<(long Key, long PropertyKey, long RaisedBy, long? Owner, bool Closed, string RaiserDomain)?>(new CommandDefinition($"""
            SELECT h.HeadsUpKey, h.PropertyKey, h.RaisedByUserKey, h.OwnerUserKey, CAST(CASE WHEN h.ClosedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT), r.AccessDomainCode
            FROM app.HeadsUp h WITH (UPDLOCK) JOIN app.AppUser r ON r.AppUserKey = h.RaisedByUserKey WHERE h.PublicId = @id AND h.PropertyKey IN({Allowed})
            """, new { id, userKey, now }, t, cancellationToken: ct));
        if (row is not { } h) return null;
        if (h.Closed || !(mayManage || h.RaisedBy == userKey || h.Owner == userKey)) return false;
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.HeadsUp SET OutcomeCode = @outcome, ClosedByUserKey = @userKey, ClosedAtUtc = @now WHERE HeadsUpKey = @Key",
            new { outcome, userKey, now, h.Key }, t, cancellationToken: ct));
        if (h.RaisedBy != userKey)
            await hub.PublishAsync(c, t, new CommMessage("HEADSUP_CLOSED", [h.RaisedBy], "Your heads-up was closed", "Open it to see how it came out.", now)
            {
                SubjectId = id, PropertyKey = h.PropertyKey, ActorUserKey = userKey,
                // Each staff app opens its own page.
                Route = h.RaiserDomain switch { AccessRules.LivingStaff => "/living/team/heads-ups", AccessRules.LeasingStaff => "/leasing/team/heads-ups", _ => "/work/ahead" },
            }, ct);
        await t.CommitAsync(ct);
        return true;
    }
}
