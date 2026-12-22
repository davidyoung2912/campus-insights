using Dapper;

namespace CampusInsights.Api.Data;

public sealed class PublicationTargetRow
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string AudienceName { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public bool CompanyActive { get; set; }
    public DateTime? OfferedUntil { get; set; }
    public string? AgreementStatus { get; set; }
    public DateTime? EntitlementEndDate { get; set; }
    public DateTime? AgreementEndDate { get; set; }
    public DateTime? NextReviewDate { get; set; }
    public DateTime? WaitingSinceUtc { get; set; }
}

public sealed class PublicationRow
{
    public Guid? Id { get; set; }
    public Guid TargetId { get; set; }
    public string Kind { get; set; } = "";
    public string VehicleName { get; set; } = "";
    public string FromName { get; set; } = "";
    public bool FromStaff { get; set; }
    public string? Title { get; set; }
    public string Text { get; set; } = "";
    public string? ContentJson { get; set; }
    public DateTime? AsOfDate { get; set; }
    public DateTime? ReplyByDate { get; set; }
    public DateTime AtUtc { get; set; }
    public DateTime? WithdrawnAtUtc { get; set; }
    public DateTime? AcknowledgedAtUtc { get; set; }
    public string? AcknowledgedByName { get; set; }
}

public sealed class PublicationNoteRow
{
    public Guid PublicationId { get; set; }
    public string SideCode { get; set; } = "";
    public string FromName { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime AtUtc { get; set; }
}

public sealed record NewPublication(string Kind, Guid TargetId, string? Title, string Text, DateOnly? ReplyBy, string? ContentJson, DateOnly? AsOfDate);

public interface IPublicationStore
{
    /// <summary>Every vendor job, approved package and vehicle in this staff member's scope. The service applies the permission for each kind.</summary>
    Task<IReadOnlyList<PublicationTargetRow>> TargetsAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>What has been said outward on one record, oldest first. The caller has checked the record is in scope.</summary>
    Task<IReadOnlyList<PublicationRow>> ItemsAsync(string kind, Guid targetId, int take, CancellationToken ct);
    /// <summary>The owner publications of the vehicles this person holds, newest first.</summary>
    Task<IReadOnlyList<PublicationRow>> OwnerItemsAsync(long userKey, DateTime now, int take, CancellationToken ct);
    Task<IReadOnlyList<PublicationNoteRow>> NotesAsync(IReadOnlyCollection<Guid> publicationIds, CancellationToken ct);
    Task<(string Kind, Guid TargetId, bool Withdrawn)?> FindAsync(Guid publicationId, CancellationToken ct);
    Task<Guid> InsertAsync(long userKey, DateTime now, NewPublication p, CancellationToken ct);
    Task<bool> WithdrawAsync(long userKey, DateTime now, Guid publicationId, CancellationToken ct);
    Task AddNoteAsync(long userKey, DateTime now, Guid publicationId, string sideCode, string text, CancellationToken ct);
    Task<bool> AcknowledgeAsync(long userKey, DateTime now, Guid publicationId, CancellationToken ct);
}

public sealed class DapperPublicationStore(IDbConnectionFactory db) : IPublicationStore
{
    private const string Columns = """
        pb.PublicId AS Id, pb.KindCode AS Kind, N'Campus staff' AS FromName, CAST(1 AS BIT) AS FromStaff, pb.Title, pb.BodyText AS Text, pb.ContentJson, pb.AsOfDate, pb.ReplyByDate,
        pb.PublishedAtUtc AS AtUtc, pb.WithdrawnAtUtc, pb.AcknowledgedAtUtc, ack.DisplayName AS AcknowledgedByName
        """;

    public async Task<IReadOnlyList<PublicationTargetRow>> TargetsAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PublicationTargetRow>(new CommandDefinition("""
            SELECT j.PublicId AS Id, N'CREW_JOB' AS Kind, CONCAT(w.WorkOrderCode, N', ', p.PropertyName) AS Title, o.OrganizationName AS AudienceName, j.StatusCode,
              CAST(CASE WHEN o.StatusCode = N'ACTIVE' THEN 1 ELSE 0 END AS BIT) AS CompanyActive, CAST(j.OfferedUntil AS DATETIME2) AS OfferedUntil,
              CAST(NULL AS NVARCHAR(12)) AS AgreementStatus, CAST(NULL AS DATETIME2) AS EntitlementEndDate, CAST(NULL AS DATETIME2) AS AgreementEndDate, CAST(NULL AS DATETIME2) AS NextReviewDate,
              (SELECT MIN(m.CreatedAtUtc) FROM app.CrewJobMessage m WHERE m.CrewJobKey = j.CrewJobKey AND m.SideCode = N'VENDOR'
                  AND NOT EXISTS(SELECT 1 FROM app.CrewJobMessage r WHERE r.CrewJobKey = j.CrewJobKey AND r.SideCode = N'PROPERTY' AND r.CreatedAtUtc > m.CreatedAtUtc)
                  AND NOT EXISTS(SELECT 1 FROM app.Publication x WHERE x.CrewJobKey = j.CrewJobKey AND x.WithdrawnAtUtc IS NULL AND x.PublishedAtUtc > m.CreatedAtUtc)) AS WaitingSinceUtc
            FROM app.CrewJob j
            JOIN app.Organization o ON o.OrganizationKey = j.OrganizationKey
            JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
            JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey
            WHERE EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = w.PropertyKey)
            UNION ALL
            SELECT k.PublicId, N'CONNECT_PACKAGE', CONCAT(k.Title, N', ', ag.AgreementCode), o.OrganizationName, k.StatusCode,
              CAST(1 AS BIT), NULL, ca.StatusCode, CAST(ca.EntitlementEndDate AS DATETIME2), CAST(ag.EffectiveEndDate AS DATETIME2), CAST(ca.NextReviewDate AS DATETIME2),
              (SELECT MIN(m.CreatedAtUtc) FROM app.ConnectComment m WHERE m.ConnectPackageKey = k.ConnectPackageKey AND m.SideCode = N'PARTNER'
                  AND NOT EXISTS(SELECT 1 FROM app.ConnectComment r WHERE r.ReplyToCommentKey = m.ConnectCommentKey)
                  AND NOT EXISTS(SELECT 1 FROM app.Publication x WHERE x.ConnectPackageKey = k.ConnectPackageKey AND x.WithdrawnAtUtc IS NULL AND x.PublishedAtUtc > m.CreatedAtUtc))
            FROM app.ConnectPackage k
            JOIN app.ConnectAgreement ca ON ca.ConnectAgreementKey = k.ConnectAgreementKey
            JOIN app.Organization o ON o.OrganizationKey = ca.OrganizationKey
            JOIN dw.FactPartnershipAgreement ag ON ag.PartnershipAgreementKey = ca.PartnershipAgreementKey
            WHERE k.StatusCode = N'APPROVED' AND EXISTS(SELECT 1 FROM app.fnAllowedAgreement(@userKey, @now) aa WHERE aa.PartnershipAgreementKey = ca.PartnershipAgreementKey)
            UNION ALL
            SELECT v.PublicId, N'OWNER', v.VehicleName, v.VehicleName, N'OPEN', CAST(1 AS BIT), NULL, NULL, NULL, NULL, NULL,
              (SELECT MIN(n.CreatedAtUtc) FROM app.PublicationNote n JOIN app.Publication x ON x.PublicationKey = n.PublicationKey
                 WHERE x.OwnershipVehicleKey = v.OwnershipVehicleKey AND x.WithdrawnAtUtc IS NULL AND n.SideCode = N'OWNER'
                   AND NOT EXISTS(SELECT 1 FROM app.PublicationNote r WHERE r.PublicationKey = n.PublicationKey AND r.SideCode = N'CAMPUS' AND r.CreatedAtUtc > n.CreatedAtUtc))
            FROM dw.DimOwnershipVehicle v JOIN app.fnAllowedVehicle(@userKey, @now) av ON av.OwnershipVehicleKey = v.OwnershipVehicleKey
            ORDER BY Kind, Title
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<PublicationRow>> ItemsAsync(string kind, Guid targetId, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The other side's own messages are read from their tables; nothing is copied.
        var theirs = kind switch
        {
            "CREW_JOB" => """
                UNION ALL SELECT NULL, N'CREW_JOB', m.SenderGivenName, CAST(CASE WHEN m.SideCode = N'PROPERTY' THEN 1 ELSE 0 END AS BIT), m.QuestionCode, COALESCE(m.Note, N''), NULL, NULL, NULL, m.CreatedAtUtc, NULL, NULL, NULL
                FROM app.CrewJobMessage m JOIN app.CrewJob j ON j.CrewJobKey = m.CrewJobKey WHERE j.PublicId = @targetId
                """,
            "CONNECT_PACKAGE" => """
                UNION ALL SELECT NULL, N'CONNECT_PACKAGE', CASE WHEN m.SideCode = N'CAMPUS' THEN N'Campus staff' ELSE N'Partner' END, CAST(CASE WHEN m.SideCode = N'CAMPUS' THEN 1 ELSE 0 END AS BIT),
                  NULL, m.NoteText, NULL, NULL, NULL, m.CreatedAtUtc, NULL, NULL, NULL
                FROM app.ConnectComment m JOIN app.ConnectPackage k ON k.ConnectPackageKey = m.ConnectPackageKey WHERE k.PublicId = @targetId
                """,
            _ => "",
        };
        var rows = (await c.QueryAsync<PublicationRow>(new CommandDefinition($"""
            SELECT TOP (@take) * FROM (
              SELECT {Columns}
              FROM app.Publication pb
              LEFT JOIN app.AppUser ack ON ack.AppUserKey = pb.AcknowledgedByUserKey
              LEFT JOIN app.CrewJob cj ON cj.CrewJobKey = pb.CrewJobKey
              LEFT JOIN app.ConnectPackage cp ON cp.ConnectPackageKey = pb.ConnectPackageKey
              LEFT JOIN dw.DimOwnershipVehicle ov ON ov.OwnershipVehicleKey = pb.OwnershipVehicleKey
              WHERE pb.KindCode = @kind AND COALESCE(cj.PublicId, cp.PublicId, ov.PublicId) = @targetId
              {theirs}
            ) x ORDER BY x.AtUtc DESC
            """, new { kind, targetId, take }, cancellationToken: ct))).ToList();
        rows.Reverse();
        return rows;
    }

    public async Task<IReadOnlyList<PublicationRow>> OwnerItemsAsync(long userKey, DateTime now, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PublicationRow>(new CommandDefinition($"""
            SELECT TOP (@take) {Columns}, ov.PublicId AS TargetId, ov.VehicleName
            FROM app.Publication pb
            JOIN app.fnAllowedVehicle(@userKey, @now) av ON av.OwnershipVehicleKey = pb.OwnershipVehicleKey
            JOIN dw.DimOwnershipVehicle ov ON ov.OwnershipVehicleKey = pb.OwnershipVehicleKey
            LEFT JOIN app.AppUser ack ON ack.AppUserKey = pb.AcknowledgedByUserKey
            WHERE pb.KindCode = N'OWNER'
            ORDER BY pb.PublishedAtUtc DESC
            """, new { userKey, now, take }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<PublicationNoteRow>> NotesAsync(IReadOnlyCollection<Guid> publicationIds, CancellationToken ct)
    {
        if (publicationIds.Count == 0) return [];
        var ids = publicationIds.ToArray();
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PublicationNoteRow>(new CommandDefinition("""
            SELECT pb.PublicId AS PublicationId, n.SideCode, CASE WHEN n.SideCode = N'CAMPUS' THEN N'Campus staff' ELSE u.DisplayName END AS FromName, n.NoteText AS Text, n.CreatedAtUtc AS AtUtc
            FROM app.PublicationNote n JOIN app.Publication pb ON pb.PublicationKey = n.PublicationKey JOIN app.AppUser u ON u.AppUserKey = n.AuthorUserKey
            WHERE pb.PublicId IN @ids ORDER BY n.CreatedAtUtc, n.PublicationNoteKey
            """, new { ids }, cancellationToken: ct))).ToList();
    }

    public async Task<(string Kind, Guid TargetId, bool Withdrawn)?> FindAsync(Guid publicationId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<(string Kind, Guid TargetId, bool Withdrawn)?>(new CommandDefinition("""
            SELECT pb.KindCode, COALESCE(cj.PublicId, cp.PublicId, ov.PublicId), CAST(CASE WHEN pb.WithdrawnAtUtc IS NULL THEN 0 ELSE 1 END AS BIT)
            FROM app.Publication pb
            LEFT JOIN app.CrewJob cj ON cj.CrewJobKey = pb.CrewJobKey
            LEFT JOIN app.ConnectPackage cp ON cp.ConnectPackageKey = pb.ConnectPackageKey
            LEFT JOIN dw.DimOwnershipVehicle ov ON ov.OwnershipVehicleKey = pb.OwnershipVehicleKey
            WHERE pb.PublicId = @publicationId
            """, new { publicationId }, cancellationToken: ct));
    }

    public async Task<Guid> InsertAsync(long userKey, DateTime now, NewPublication p, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        await using var c = await db.OpenAsync(ct);
        var added = await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.Publication(PublicId, KindCode, CrewJobKey, ConnectPackageKey, OwnershipVehicleKey, Title, BodyText, ContentJson, AsOfDate, ReplyByDate, PublishedByUserKey, PublishedAtUtc)
            SELECT @id, @Kind, j.CrewJobKey, k.ConnectPackageKey, v.OwnershipVehicleKey, @Title, @Text, @ContentJson, @asOf, @replyBy, @userKey, @now
            FROM (SELECT 1 AS One) x
            LEFT JOIN app.CrewJob j ON @Kind = N'CREW_JOB' AND j.PublicId = @TargetId
            LEFT JOIN app.ConnectPackage k ON @Kind = N'CONNECT_PACKAGE' AND k.PublicId = @TargetId
            LEFT JOIN dw.DimOwnershipVehicle v ON @Kind = N'OWNER' AND v.PublicId = @TargetId
            WHERE COALESCE(j.CrewJobKey, k.ConnectPackageKey, v.OwnershipVehicleKey) IS NOT NULL
            """, new { id, p.Kind, p.TargetId, p.Title, p.Text, p.ContentJson, asOf = p.AsOfDate?.ToDateTime(TimeOnly.MinValue), replyBy = p.ReplyBy?.ToDateTime(TimeOnly.MinValue), userKey, now }, cancellationToken: ct));
        return added == 1 ? id : throw Domain.ApiException.NotFound();
    }

    public async Task<bool> WithdrawAsync(long userKey, DateTime now, Guid publicationId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.Publication SET WithdrawnAtUtc = @now, WithdrawnByUserKey = @userKey WHERE PublicId = @publicationId AND WithdrawnAtUtc IS NULL",
            new { userKey, now, publicationId }, cancellationToken: ct)) > 0;
    }

    public async Task AddNoteAsync(long userKey, DateTime now, Guid publicationId, string sideCode, string text, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.PublicationNote(PublicationKey, SideCode, AuthorUserKey, NoteText, CreatedAtUtc)
            SELECT PublicationKey, @sideCode, @userKey, @text, @now FROM app.Publication WHERE PublicId = @publicationId AND KindCode = N'OWNER' AND WithdrawnAtUtc IS NULL
            """, new { userKey, now, publicationId, sideCode, text }, cancellationToken: ct));
    }

    public async Task<bool> AcknowledgeAsync(long userKey, DateTime now, Guid publicationId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.Publication SET AcknowledgedAtUtc = @now, AcknowledgedByUserKey = @userKey WHERE PublicId = @publicationId AND KindCode = N'OWNER' AND WithdrawnAtUtc IS NULL AND AcknowledgedAtUtc IS NULL",
            new { userKey, now, publicationId }, cancellationToken: ct)) > 0;
    }
}
