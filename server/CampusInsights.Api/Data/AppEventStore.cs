using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>Something the sweep found, with who to tell. Keys stay inside the data layer and the publisher.</summary>
public sealed class AppFinding
{
    public string Code { get; set; } = "";
    public Guid SubjectId { get; set; }
    public long? PropertyKey { get; set; }
    public string? Place { get; set; }
    public int Count { get; set; }
    public long? ActorUserKey { get; set; }
    public long Recipient { get; set; }
    public DateTime? HappenedUtc { get; set; }
}

public interface IAppEventStore
{
    /// <summary>What the other apps' records show now (collaboration SL3). Only rows with somebody on the responsibility map to tell are returned.</summary>
    Task<IReadOnlyList<AppFinding>> ScanAsync(DateTime nowUtc, DateOnly today, CancellationToken ct);
    /// <summary>Publishes each finding that has not been published before, in one transaction each. Returns how many were new.</summary>
    Task<int> PublishAsync(IReadOnlyList<AppFinding> findings, DateTime nowUtc, DateOnly today, CancellationToken ct);
}

public sealed class DapperAppEventStore(IDbConnectionFactory connections, ICommHub hub) : IAppEventStore
{
    // Each branch gives Code, SubjectId, PropertyKey, Count, ActorUserKey, HappenedUtc and the duty. A counted branch is one row per property.
    private const string FoundSql = """
        SELECT N'RESIDENT_RECOVERY' AS Code, q.PublicId AS SubjectId, a.PropertyKey, 1 AS [Count], CAST(NULL AS BIGINT) AS ActorUserKey, CAST(NULL AS DATETIME2(3)) AS HappenedUtc, N'MAINTENANCE' AS Duty
        FROM app.ResidentRecoveryCase rc JOIN app.ResidentRequest q ON q.ResidentRequestKey = rc.ResidentRequestKey
        JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = q.ResidentProfileKey JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
        WHERE rc.StatusCode = N'OPEN' AND rc.OpenedDate BETWEEN DATEADD(DAY, -1, @today) AND @today
        UNION ALL
        SELECT N'RESIDENT_OVERDUE', p.PublicId, a.PropertyKey, COUNT(*), NULL, NULL, N'MAINTENANCE'
        FROM app.ResidentRequest q
        JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = q.ResidentProfileKey JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
        JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        WHERE q.StatusCode <> N'DONE' AND COALESCE(q.CreatedDate, DATEADD(DAY, q.OffsetDays, @today)) < DATEADD(DAY, -@requestDays, @today)
        GROUP BY p.PublicId, a.PropertyKey
        UNION ALL
        SELECT N'DESK_HANDOFF', h.PublicId, h.PropertyKey, 1, h.FromUserKey, NULL, N'FRONT_DESK'
        FROM app.DeskHandoff h WHERE h.AcknowledgedAtUtc IS NULL AND h.CreatedAtUtc > @since AND h.CreatedAtUtc <= @now
        UNION ALL
        SELECT CASE WHEN b.MoveInDate < @today THEN N'TURN_MISSED' ELSE N'TURN_AT_RISK' END, p.PublicId, b.PropertyKey, COUNT(*), NULL, NULL, N'TURNS'
        FROM app.TurnBoardItem b JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
        WHERE b.StageCode <> N'READY' AND b.MoveInDate <= DATEADD(DAY, @turnDays, @today) AND b.MoveInDate >= DATEADD(DAY, -@turnDays, @today)
        GROUP BY CASE WHEN b.MoveInDate < @today THEN N'TURN_MISSED' ELSE N'TURN_AT_RISK' END, p.PublicId, b.PropertyKey
        UNION ALL
        SELECT CASE v.StatusCode WHEN N'BLOCKED' THEN N'VENDOR_BLOCKED' ELSE N'VENDOR_COMPLETION' END, j.PublicId, w.PropertyKey, 1, NULL,
          COALESCE(v.ExceptionAtUtc, v.CompletedAtUtc), N'MAINTENANCE'
        FROM app.CrewJobVisit v JOIN app.CrewJob j ON j.CrewJobKey = v.CrewJobKey JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
        WHERE (v.StatusCode = N'BLOCKED' AND v.ExceptionAtUtc > @since AND v.ExceptionAtUtc <= @now)
           OR (v.StatusCode = N'COMPLETED' AND v.CompletedAtUtc > @since AND v.CompletedAtUtc <= @now
               AND NOT EXISTS(SELECT 1 FROM app.CrewJobReview r WHERE r.CrewJobKey = v.CrewJobKey AND r.ReviewedAtUtc >= v.CompletedAtUtc))
        UNION ALL
        SELECT N'VENDOR_DOCS', o.PublicId, NULL, COUNT(*), NULL, NULL, N'VENDOR'
        FROM app.VendorDocument d JOIN app.Organization o ON o.OrganizationKey = d.OrganizationKey
        WHERE d.ExpiryDate BETWEEN @today AND DATEADD(DAY, @documentDays, @today)
        GROUP BY o.PublicId
        UNION ALL
        SELECT N'PARTNER_COMMENT', k.PublicId, NULL, 1, m.AuthorUserKey, m.CreatedAtUtc, N'PARTNER'
        FROM app.ConnectComment m JOIN app.ConnectPackage k ON k.ConnectPackageKey = m.ConnectPackageKey
        WHERE m.SideCode = N'PARTNER' AND m.CreatedAtUtc > @since AND m.CreatedAtUtc <= @now
        UNION ALL
        SELECT N'PARTNER_MILESTONE', g.PublicId, NULL, COUNT(*), NULL, NULL, N'PARTNER'
        FROM app.ConnectRecord r JOIN app.ConnectAgreement g ON g.ConnectAgreementKey = r.ConnectAgreementKey
        WHERE r.StatusCode = N'OPEN' AND r.DueDate <= DATEADD(DAY, @milestoneDays, @today)
        GROUP BY g.PublicId
        UNION ALL
        SELECT N'LEAD_FOLLOWUP', p.PublicId, l.PropertyKey, COUNT(*), NULL, NULL, N'LEASING'
        FROM app.LeasingLeadWork l JOIN dw.DimProperty p ON p.PropertyKey = l.PropertyKey
        WHERE l.NextDueOn < @today
        GROUP BY p.PublicId, l.PropertyKey
        UNION ALL
        SELECT N'RENEWAL_DEADLINE', p.PublicId, f.PropertyKey, COUNT(*), NULL, NULL, N'RENEWALS'
        FROM dw.FactRenewalOffer f JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
        WHERE f.OfferDate <= @today AND f.ResponseCode IS NULL AND f.DeadlineDate BETWEEN @today AND DATEADD(DAY, @renewalDays, @today)
        GROUP BY p.PublicId, f.PropertyKey
        UNION ALL
        SELECT N'GUARANTOR_OVERDUE', p.PublicId, a.PropertyKey, COUNT(*), NULL, NULL, N'COLLECTIONS'
        FROM app.FamilyTask t JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = t.ResidentProfileKey
        JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        WHERE t.TaskCode = N'GUARANTY_SIGN' AND t.StatusCode = N'OPEN' AND t.DueDate < @today
        GROUP BY p.PublicId, a.PropertyKey
        """;

    public async Task<IReadOnlyList<AppFinding>> ScanAsync(DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        // Who to tell is the duty's first candidate at the property; with no property, the organization-wide keeper of the duty.
        return (await c.QueryAsync<AppFinding>(new CommandDefinition($"""
            SELECT f.Code, f.SubjectId, f.PropertyKey, p.PropertyName AS Place, f.[Count], f.ActorUserKey, f.HappenedUtc, who.AppUserKey AS Recipient
            FROM({FoundSql}) f
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
            CROSS APPLY(
              SELECT TOP(1) x.AppUserKey FROM(
                SELECT d.AppUserKey, d.CandidateRank AS Ranked FROM app.fnDutyCandidates(f.PropertyKey, f.Duty, @now) d
                UNION ALL
                SELECT r.PrimaryUserKey, 0 FROM app.Responsibility r
                WHERE f.PropertyKey IS NULL AND r.DutyCode = f.Duty AND r.ScopeTypeCode = N'ORGANIZATION' AND r.EffectiveStartUtc <= @now AND (r.EffectiveEndUtc IS NULL OR r.EffectiveEndUtc > @now)
              ) x ORDER BY x.Ranked, x.AppUserKey) who
            """, new
            {
                now = nowUtc, today, since = nowUtc.AddHours(-AppEvents.LookBackHours), requestDays = AppEvents.RequestOverdueDays, turnDays = AppEvents.TurnRiskDays,
                documentDays = AppEvents.VendorDocumentDays, milestoneDays = AppEvents.PartnerMilestoneDays, renewalDays = AppEvents.RenewalDays,
            }, cancellationToken: ct))).ToList();
    }

    public async Task<int> PublishAsync(IReadOnlyList<AppFinding> findings, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        var wanted = findings.Select(f => (Finding: f, Kind: AppEvents.Find(f.Code)!))
            .Select(x => (x.Finding, x.Kind, Dedup: AppEvents.DedupText(x.Kind, x.Finding.SubjectId, today, x.Finding.HappenedUtc)))
            .ToList();
        if (wanted.Count == 0) return 0;
        await using var c = await connections.OpenAsync(ct);
        var told = new HashSet<string>(StringComparer.Ordinal);
        foreach (var chunk in wanted.Select(x => x.Dedup).Chunk(500))
            told.UnionWith(await c.QueryAsync<string>(new CommandDefinition("SELECT DedupText FROM comm.Event WHERE DedupText IN @chunk", new { chunk }, cancellationToken: ct)));

        var made = 0;
        foreach (var (finding, kind, dedup) in wanted)
        {
            if (!told.Add(dedup)) continue;
            var type = CommCatalog.Find(kind.Code)!;
            await hub.PublishAsync(c, null, new CommMessage(kind.Code, [finding.Recipient], type.Label, AppEvents.Summary(kind, finding.Place, finding.Count), nowUtc)
            {
                SubjectId = finding.SubjectId, PropertyKey = finding.PropertyKey, Route = "/work", ActorUserKey = finding.ActorUserKey, DedupText = dedup,
                Count = kind.Counted ? finding.Count : null,
            }, ct);
            made++;
        }
        return made;
    }
}
