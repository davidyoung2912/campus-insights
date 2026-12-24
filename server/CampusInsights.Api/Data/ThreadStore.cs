using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A record a thread hangs off, as one person may see it. Keys never leave the data layer and the service.</summary>
public sealed class ThreadSubject
{
    public string Type { get; set; } = "";
    public Guid Id { get; set; }
    public long? RecordKey { get; set; }
    public long? PropertyKey { get; set; }
    public long? ProjectKey { get; set; }
    public string? ReviewCode { get; set; }
    public Guid? PropertyId { get; set; }
    public string Title { get; set; } = "";
    public string Permission { get; set; } = "";
    /// <summary>The chart point, or empty.</summary>
    public string Mark { get; set; } = "";
    public long? OwnerKey { get; set; }
    public long? SecondOwnerKey { get; set; }
    /// <summary>An archived place page: read only.</summary>
    public bool Closed { get; set; }
}

public sealed class ThreadMessageRef
{
    public long Key { get; set; }
    public long? ParentKey { get; set; }
    public long AuthorKey { get; set; }
    public long? AskedOfKey { get; set; }
    public string Type { get; set; } = "";
    public bool Withdrawn { get; set; }
    public bool Answered { get; set; }
    public string SubjectType { get; set; } = "";
    public Guid SubjectId { get; set; }
    public string Side { get; set; } = "";
    public string Mark { get; set; } = "";
}

public sealed record ThreadDraft(string Type, string Text, Guid? ReplyToId, Guid? AskedOfUserId, DateOnly? DueDate, IReadOnlyList<Guid> MentionUserIds)
{
    /// <summary>People with the conversation open, who are hinted to read it again.</summary>
    public IReadOnlyList<long> Watching { get; init; } = [];
}

/// <summary>Pinning "where this stands": done, nothing to pin to, or someone changed it first.</summary>
public enum StandsResult { Done, NoThread, Changed }

/// <summary>A message found by a search, before anyone's access to its record has been checked.</summary>
public sealed class ThreadHit
{
    public string SubjectType { get; set; } = "";
    public Guid SubjectId { get; set; }
    public string BodyText { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}

public interface IThreadStore
{
    /// <summary>The record, or null when it does not exist or this person may not see it.</summary>
    Task<ThreadSubject?> SubjectAsync(long userKey, DateTime now, string type, Guid id, CancellationToken ct);
    Task<ThreadView> ReadAsync(ThreadSubject subject, long userKey, DateTime now, DateOnly today, bool canPost, CancellationToken ct);
    /// <summary>The new message's id, or a problem to show.</summary>
    Task<(Guid? Id, string? Problem)> PostAsync(ThreadSubject subject, long userKey, DateTime now, ThreadDraft draft, CancellationToken ct);
    /// <summary>The chart points of one property that have something said on them.</summary>
    Task<IReadOnlyList<ThreadMark>> MarksAsync(Guid propertyId, CancellationToken ct);
    Task<ThreadMessageRef?> MessageAsync(Guid messageId, CancellationToken ct);
    Task EditAsync(long messageKey, string text, DateTime now, CancellationToken ct);
    Task WithdrawAsync(long messageKey, DateTime now, CancellationToken ct);
    Task ReactAsync(long messageKey, long userKey, string code, bool on, DateTime now, CancellationToken ct);
    /// <summary>Replaces the pinned line only when it is still the one the person saw (LIV-04).</summary>
    Task<StandsResult> StandsAsync(ThreadSubject subject, long userKey, string? text, DateTime? seenAtUtc, DateTime now, CancellationToken ct);
    Task MarkReadAsync(ThreadSubject subject, long userKey, Guid messageId, DateTime now, CancellationToken ct);
    /// <summary>Newest staff messages holding any of the words. These are candidates only: the caller asks <see cref="SubjectAsync"/> about each record before showing anything.</summary>
    Task<IReadOnlyList<ThreadHit>> SearchAsync(IReadOnlyList<string> patterns, int take, CancellationToken ct);
}

public sealed class DapperThreadStore(IDbConnectionFactory db, ICommHub hub) : IThreadStore
{
    /// <summary>Whether person `u` may see the record described by the parameters. Internal threads are for staff only.</summary>
    private const string Sees = """
        u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = @Domain
        AND EXISTS(SELECT 1 FROM app.UserRole ur JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey JOIN app.Permission pm ON pm.PermissionKey = rp.PermissionKey AND pm.PermissionCode = @Permission
              WHERE ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @now AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @now))
        AND (@Type <> N'FINDING' OR EXISTS(SELECT 1 FROM mycroft.FindingAudience fa WHERE fa.FindingKey = @RecordKey AND fa.AppUserKey = u.AppUserKey))
        AND (@Type <> N'ANALYSIS' OR EXISTS(SELECT 1 FROM app.Analysis an WHERE an.AnalysisKey = @RecordKey AND (an.OwnerUserKey = u.AppUserKey OR an.VisibilityCode IN (N'SHARED', N'STARTER')
              OR (an.VisibilityCode = N'TEAM' AND EXISTS(SELECT 1 FROM app.UserRole tur JOIN app.Role tr ON tr.RoleKey = tur.RoleKey WHERE tur.AppUserKey = u.AppUserKey AND tr.RoleCode = an.TeamRoleCode
                AND tur.EffectiveStartUtc <= @now AND (tur.EffectiveEndUtc IS NULL OR tur.EffectiveEndUtc > @now))))))
        AND (@Type <> N'NOTE' OR EXISTS(SELECT 1 FROM app.Annotation a WHERE a.AnnotationKey = @RecordKey AND a.RemovedAtUtc IS NULL
              AND (a.PropertyKey IS NOT NULL OR a.ReportDefinitionKey IS NULL
                OR EXISTS(SELECT 1 FROM app.ReportDefinition r WHERE r.ReportDefinitionKey = a.ReportDefinitionKey AND (r.AppUserKey = u.AppUserKey
                  OR EXISTS(SELECT 1 FROM app.ReportRecipient rr WHERE rr.ReportDefinitionKey = r.ReportDefinitionKey AND rr.RecipientUserKey = u.AppUserKey AND rr.StatusCode = N'APPROVED'))))))
        AND (@Type <> N'CONNECT_PACKAGE' OR EXISTS(SELECT 1 FROM app.fnAllowedAgreement(u.AppUserKey, @now) aa WHERE aa.PartnershipAgreementKey = @RecordKey))
        AND (@Type <> N'ROOM_THREAD' OR EXISTS(SELECT 1 FROM app.RoomThread rt JOIN app.Room rm ON rm.RoomKey = rt.RoomKey WHERE rt.RoomThreadKey = @RecordKey
              AND (rm.RegionKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) ra JOIN dw.DimProperty rg ON rg.PropertyKey = ra.PropertyKey WHERE rg.RegionKey = rm.RegionKey))))
        AND (@Type <> N'INCIDENT' OR EXISTS(SELECT 1 FROM app.IncidentProperty ip CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @now) ia WHERE ip.IncidentKey = @RecordKey AND ia.PropertyKey = ip.PropertyKey))
        AND (@PropertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @PropertyKey))
        AND (@PropertyKey IS NOT NULL OR @ProjectKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProject(u.AppUserKey, @now) ap WHERE ap.ProjectKey = @ProjectKey))
        """;

    public async Task<IReadOnlyList<ThreadHit>> SearchAsync(IReadOnlyList<string> patterns, int take, CancellationToken ct)
    {
        if (patterns.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        var args = new DynamicParameters(new { take, types = SearchedSubjects });
        var any = string.Join(" OR ", patterns.Select((pattern, i) =>
        {
            args.Add("w" + i, pattern);
            return $"m.BodyText LIKE @w{i} ESCAPE N'\\'";
        }));
        return (await c.QueryAsync<ThreadHit>(new CommandDefinition($"""
            SELECT TOP (@take) t.SubjectTypeCode AS SubjectType, t.SubjectPublicId AS SubjectId, m.BodyText, m.CreatedAtUtc
            FROM comm.Message m JOIN comm.Thread t ON t.ThreadKey = m.ThreadKey
            WHERE t.SideCode = N'INTERNAL' AND m.WithdrawnAtUtc IS NULL AND t.SubjectTypeCode IN @types AND ({any})
            ORDER BY m.CreatedAtUtc DESC, m.MessageKey DESC
            """, args, cancellationToken: ct))).ToList();
    }

    /// <summary>Records whose staff conversations belong to Campus Insights staff; the other staff apps' records are left out.</summary>
    private static readonly string[] SearchedSubjects = ThreadSubjects.All.Where(t => t != ThreadSubjects.Chart && ThreadSubjects.DomainOf(t) == AccessRules.Employee).ToArray();

    private static object Scope(ThreadSubject s, DateTime now) => new { s.Type, s.RecordKey, s.PropertyKey, s.ProjectKey, s.Permission, Domain = ThreadSubjects.DomainOf(s.Type), now };

    private static string Lookup(string type) => type switch
    {
        ThreadSubjects.Exception => "SELECT e.ExceptionKey AS RecordKey, e.PropertyKey, e.ProjectKey, e.Title FROM app.Exception e WHERE e.PublicId = @id AND (e.PropertyKey IS NOT NULL OR e.ProjectKey IS NOT NULL)",
        ThreadSubjects.Finding => "SELECT f.FindingKey AS RecordKey, f.PropertyKey, f.TitleText AS Title FROM mycroft.Finding f WHERE f.PublicId = @id",
        ThreadSubjects.Action => "SELECT a.ActionItemKey AS RecordKey, a.PropertyKey, a.Title, a.AssignedToUserKey AS OwnerKey, a.CreatedByUserKey AS SecondOwnerKey FROM app.ActionItem a WHERE a.PublicId = @id AND a.PropertyKey IS NOT NULL",
        // A note's own words are not repeated in a title or a notice.
        ThreadSubjects.Note => "SELECT n.AnnotationKey AS RecordKey, n.PropertyKey, N'A note' AS Title, n.AuthorUserKey AS OwnerKey FROM app.Annotation n WHERE n.PublicId = @id AND n.RemovedAtUtc IS NULL",
        ThreadSubjects.Review => "SELECT x.ReviewRecordKey AS RecordKey, x.PropertyKey, x.ProjectKey, x.ReviewCode, x.Title, x.RequestedByUserKey AS OwnerKey FROM app.ReviewRecord x WHERE x.PublicId = @id",
        ThreadSubjects.Property or ThreadSubjects.Chart => "SELECT p.PropertyKey AS RecordKey, p.PropertyKey, p.PropertyName AS Title FROM dw.DimProperty p WHERE p.PublicId = @id",
        ThreadSubjects.Project => "SELECT pr.ProjectKey AS RecordKey, pr.ProjectKey, pr.ProjectName AS Title FROM dw.DimProject pr WHERE pr.PublicId = @id",
        ThreadSubjects.Case => "SELECT k.CaseFileKey AS RecordKey, k.PropertyKey, k.Title, k.LeadUserKey AS OwnerKey, k.TurnUserKey AS SecondOwnerKey FROM app.CaseFile k WHERE k.PublicId = @id",
        ThreadSubjects.Incident => """
            SELECT i.IncidentKey AS RecordKey, i.Title, i.DeclaredByUserKey AS OwnerKey, CAST(CASE WHEN i.StateCode = N'CLOSED' THEN 1 ELSE 0 END AS BIT) AS Closed
            FROM app.Incident i WHERE i.PublicId = @id
            """,
        ThreadSubjects.RoomThread => """
            SELECT rt.RoomThreadKey AS RecordKey, rm.PropertyKey, rm.ProjectKey, rt.Title, rt.StartedByUserKey AS OwnerKey,
              CAST(CASE WHEN rm.ArchivedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Closed
            FROM app.RoomThread rt JOIN app.Room rm ON rm.RoomKey = rt.RoomKey WHERE rt.PublicId = @id
            """,
        ThreadSubjects.ResidentRequest => """
            SELECT q.ResidentRequestKey AS RecordKey, a.PropertyKey, N'A repair request' AS Title FROM app.ResidentRequest q
            JOIN app.ResidentProfile rp ON rp.ResidentProfileKey = q.ResidentProfileKey JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
            WHERE q.PublicId = @id
            """,
        ThreadSubjects.CrewJob => "SELECT j.CrewJobKey AS RecordKey, w.PropertyKey, N'A vendor job' AS Title FROM app.CrewJob j JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey WHERE j.PublicId = @id",
        ThreadSubjects.ConnectPackage => "SELECT a.PartnershipAgreementKey AS RecordKey, k.Title FROM app.ConnectPackage k JOIN app.ConnectAgreement a ON a.ConnectAgreementKey = k.ConnectAgreementKey WHERE k.PublicId = @id",
        ThreadSubjects.LeasingLead => "SELECT l.LeasingLeadKey AS RecordKey, l.PropertyKey, N'A lead' AS Title FROM app.LeasingLead l WHERE l.PublicId = @id",
        ThreadSubjects.LeasingTour => "SELECT b.LeasingTourBookingKey AS RecordKey, b.PropertyKey, N'A tour' AS Title FROM app.LeasingTourBooking b WHERE b.PublicId = @id",
        ThreadSubjects.Building => "SELECT b.BuildingKey AS RecordKey, b.PropertyKey, b.BuildingName AS Title FROM dw.DimBuilding b WHERE b.PublicId = @id",
        ThreadSubjects.Unit => "SELECT u.UnitKey AS RecordKey, u.PropertyKey, N'Unit ' + u.UnitCode AS Title FROM dw.DimUnit u WHERE u.PublicId = @id",
        ThreadSubjects.Lease => "SELECT l.LeaseKey AS RecordKey, l.PropertyKey, N'Lease ' + l.LeaseBusinessCode AS Title FROM dw.FactLeaseAgreement l WHERE l.PublicId = @id",
        ThreadSubjects.Vendor => "SELECT v.VendorKey AS RecordKey, v.VendorName AS Title FROM dw.DimVendor v WHERE v.PublicId = @id",
        ThreadSubjects.Equipment => "SELECT e.EquipmentKey AS RecordKey, e.PropertyKey, e.EquipmentCode AS Title FROM dw.DimEquipment e WHERE e.PublicId = @id",
        ThreadSubjects.Campus => "SELECT c.CampusKey AS RecordKey, c.CampusName AS Title FROM dw.DimCampus c WHERE c.PublicId = @id",
        ThreadSubjects.Analysis => "SELECT a.AnalysisKey AS RecordKey, a.AnalysisName AS Title, a.OwnerUserKey AS OwnerKey FROM app.Analysis a WHERE a.PublicId = @id AND a.VisibilityCode <> N'PERSONAL'",
        ThreadSubjects.Deal => "SELECT d.DealKey AS RecordKey, d.AnchorPropertyKey AS PropertyKey, d.DealName AS Title FROM dw.FactDeal d WHERE d.PublicId = @id",
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    private static string PermissionFor(ThreadSubject s) => s.Type switch
    {
        ThreadSubjects.Finding => Auth.PermissionCodes.MycroftRead,
        ThreadSubjects.Project => Auth.PermissionCodes.FinanceRead,
        ThreadSubjects.RoomThread when s.ProjectKey is not null => Auth.PermissionCodes.FinanceRead,
        ThreadSubjects.Review => ReviewCatalog.All.First(r => r.Code == s.ReviewCode).ReadPermission,
        ThreadSubjects.ResidentRequest => Auth.PermissionCodes.LivingDeskUse,
        ThreadSubjects.CrewJob => Auth.PermissionCodes.OperationsRead,
        ThreadSubjects.ConnectPackage => Auth.PermissionCodes.PartnerRead,
        ThreadSubjects.LeasingLead => Auth.PermissionCodes.LeasingTeamLeads,
        ThreadSubjects.LeasingTour => Auth.PermissionCodes.LeasingTeamUse,
        ThreadSubjects.Lease => Auth.PermissionCodes.LeasingRead,
        ThreadSubjects.Vendor or ThreadSubjects.Equipment => Auth.PermissionCodes.OperationsRead,
        ThreadSubjects.Deal => Auth.PermissionCodes.DealsRead,
        ThreadSubjects.Analysis => Auth.PermissionCodes.DataScopeUse,
        _ => Auth.PermissionCodes.PortfolioRead,
    };

    internal static string RouteTo(ThreadSubject s) => s.Type switch
    {
        ThreadSubjects.Exception => $"/work/exceptions/{s.Id:D}",
        ThreadSubjects.Finding => $"/mycroft/findings/{s.Id:D}",
        ThreadSubjects.Action => $"/work/actions/{s.Id:D}",
        ThreadSubjects.Note => $"/me/team?propertyId={s.PropertyId:D}&note={s.Id:D}",
        ThreadSubjects.Review => $"/reviews/{s.ReviewCode}",
        ThreadSubjects.Property or ThreadSubjects.Chart => $"/performance/properties/{s.Id:D}",
        ThreadSubjects.Case => $"/work/cases/{s.Id:D}",
        ThreadSubjects.RoomThread => $"/work/places/threads/{s.Id:D}",
        ThreadSubjects.Incident => $"/work/incidents/{s.Id:D}",
        ThreadSubjects.ResidentRequest => "/living/team/desk",
        ThreadSubjects.Analysis => $"/datascope/a/{s.Id:D}",
        ThreadSubjects.CrewJob => "/crew-review",
        ThreadSubjects.ConnectPackage => "/partnerships",
        ThreadSubjects.LeasingLead or ThreadSubjects.LeasingTour => "/leasing/team/desk",
        ThreadSubjects.Building or ThreadSubjects.Unit or ThreadSubjects.Lease or ThreadSubjects.Vendor or ThreadSubjects.Equipment or ThreadSubjects.Campus or ThreadSubjects.Deal
            => RecordKinds.Route(s.Type.ToLowerInvariant(), s.Id),
        _ => "/development",
    };

    public async Task<ThreadSubject?> SubjectAsync(long userKey, DateTime now, string type, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var s = await c.QuerySingleOrDefaultAsync<ThreadSubject>(new CommandDefinition(Lookup(type), new { id }, cancellationToken: ct));
        if (s is null) return null;
        s.Type = type;
        s.Id = id;
        s.Permission = PermissionFor(s);
        if (s.PropertyKey is { } key)
            s.PropertyId = await c.ExecuteScalarAsync<Guid>(new CommandDefinition("SELECT PublicId FROM dw.DimProperty WHERE PropertyKey = @key", new { key }, cancellationToken: ct));
        var p = new DynamicParameters(Scope(s, now));
        p.Add("userKey", userKey);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) FROM app.AppUser u WHERE u.AppUserKey = @userKey AND {Sees}", p, cancellationToken: ct)) > 0 ? s : null;
    }

    private sealed class ThreadRow
    {
        public long ThreadKey { get; set; }
        public string? Stands { get; set; }
        public string? StandsByName { get; set; }
        public DateTime? StandsAtUtc { get; set; }
        public long? LastReadKey { get; set; }
    }

    private sealed class MessageRow
    {
        public long Key { get; set; }
        public Guid Id { get; set; }
        public Guid? ReplyToId { get; set; }
        public long AuthorKey { get; set; }
        public string Type { get; set; } = "";
        public string AuthorName { get; set; } = "";
        public string Text { get; set; } = "";
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? EditedAtUtc { get; set; }
        public DateTime? WithdrawnAtUtc { get; set; }
        public DateTime? AnsweredAtUtc { get; set; }
        public string? AskedOfName { get; set; }
        public DateTime? DueDate { get; set; }
    }

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);

    public async Task<ThreadView> ReadAsync(ThreadSubject subject, long userKey, DateTime now, DateOnly today, bool canPost, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var scope = new DynamicParameters(Scope(subject, now));
        scope.Add("userKey", userKey);
        var people = (await c.QueryAsync<ThreadPerson>(new CommandDefinition(
            $"SELECT u.PublicId AS UserId, u.DisplayName FROM app.AppUser u WHERE u.AppUserKey <> @userKey AND {Sees} ORDER BY u.DisplayName, u.AppUserKey", scope, cancellationToken: ct))).ToList();
        var thread = await c.QuerySingleOrDefaultAsync<ThreadRow>(new CommandDefinition("""
            SELECT t.ThreadKey, t.StandsText AS Stands, s.DisplayName AS StandsByName, t.StandsAtUtc, r.LastReadMessageKey AS LastReadKey
            FROM comm.Thread t LEFT JOIN app.AppUser s ON s.AppUserKey = t.StandsByUserKey
            LEFT JOIN comm.ThreadRead r ON r.ThreadKey = t.ThreadKey AND r.AppUserKey = @userKey
            WHERE t.SubjectTypeCode = @Type AND t.SubjectPublicId = @Id AND t.MarkText = @Mark AND t.SideCode = N'INTERNAL'
            """, new { userKey, subject.Type, subject.Id, subject.Mark }, cancellationToken: ct));
        var sharedWith = ThreadSubjects.OtherSideOf(subject.Type);
        var shared = await ThreadShared.ReadAsync(c, subject.Type, subject.Id, today, ct);
        if (thread is null) return new ThreadView(subject.Type, subject.Id, ThreadSides.Internal, subject.Title, null, null, null, null, canPost, [], people) { Mark = subject.Mark, SharedWith = sharedWith, Shared = shared };

        var rows = (await c.QueryAsync<MessageRow>(new CommandDefinition("""
            SELECT * FROM (SELECT TOP (@take) m.MessageKey AS [Key], m.PublicId AS Id, p.PublicId AS ReplyToId, m.AuthorUserKey AS AuthorKey, m.TypeCode AS Type, a.DisplayName AS AuthorName,
                m.BodyText AS Text, m.CreatedAtUtc, m.EditedAtUtc, m.WithdrawnAtUtc, m.AnsweredAtUtc, o.DisplayName AS AskedOfName, CAST(m.DueDate AS DATETIME2) AS DueDate
              FROM comm.Message m JOIN app.AppUser a ON a.AppUserKey = m.AuthorUserKey LEFT JOIN comm.Message p ON p.MessageKey = m.ParentMessageKey
              LEFT JOIN app.AppUser o ON o.AppUserKey = m.AskedOfUserKey
              WHERE m.ThreadKey = @ThreadKey ORDER BY m.MessageKey DESC) latest ORDER BY [Key]
            """, new { thread.ThreadKey, take = ThreadRules.PageSize }, cancellationToken: ct))).ToList();
        var reactions = (await c.QueryAsync<(long MessageKey, string Code, int Count, int Mine)>(new CommandDefinition("""
            SELECT x.MessageKey, x.ReactionCode AS Code, COUNT(*) AS [Count], MAX(CASE WHEN x.AppUserKey = @userKey THEN 1 ELSE 0 END) AS Mine
            FROM comm.Reaction x JOIN comm.Message m ON m.MessageKey = x.MessageKey WHERE m.ThreadKey = @ThreadKey GROUP BY x.MessageKey, x.ReactionCode
            """, new { thread.ThreadKey, userKey }, cancellationToken: ct))).ToLookup(x => x.MessageKey);

        var unread = ThreadRules.FirstUnread(rows.Select(r => (r.Key, r.AuthorKey)), thread.LastReadKey, userKey);
        var messages = rows.Select(r =>
        {
            var withdrawn = r.WithdrawnAtUtc is not null;
            return new ThreadMessage(r.Id, r.ReplyToId, r.Type, r.AuthorName, withdrawn ? null : r.Text, Utc(r.CreatedAtUtc), r.EditedAtUtc is not null, withdrawn, r.AuthorKey == userKey,
                r.AskedOfName, r.DueDate is { } due ? DateOnly.FromDateTime(due) : null, ThreadRules.IsOpenQuestion(r.Type, r.AnsweredAtUtc, r.WithdrawnAtUtc),
                reactions[r.Key].Select(x => new ThreadReaction(x.Code, x.Count, x.Mine == 1)).ToList());
        }).ToList();
        return new ThreadView(subject.Type, subject.Id, ThreadSides.Internal, subject.Title, thread.Stands, thread.StandsByName, thread.StandsAtUtc is { } at ? Utc(at) : null,
            unread is { } key ? rows.First(r => r.Key == key).Id : null, canPost, messages, people) { Mark = subject.Mark, SharedWith = sharedWith, Shared = shared };
    }

    private sealed class ParentRow
    {
        public long Key { get; set; }
        public long? ParentKey { get; set; }
        public long AuthorKey { get; set; }
        public long? AskedOfKey { get; set; }
        public string Type { get; set; } = "";
        public DateTime? AnsweredAtUtc { get; set; }
        public DateTime? WithdrawnAtUtc { get; set; }
    }

    public async Task<(Guid? Id, string? Problem)> PostAsync(ThreadSubject subject, long userKey, DateTime now, ThreadDraft draft, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);

        // Only people who can see the record are asked or told (CNV-03).
        var wanted = draft.MentionUserIds.Concat(draft.AskedOfUserId is { } asked ? new[] { asked } : Array.Empty<Guid>()).Distinct().ToArray();
        var scope = new DynamicParameters(Scope(subject, now));
        scope.Add("wanted", wanted.Length == 0 ? new[] { Guid.Empty } : wanted);
        var found = (await c.QueryAsync<(long Key, Guid Id)>(new CommandDefinition(
            $"SELECT u.AppUserKey AS [Key], u.PublicId AS Id FROM app.AppUser u WHERE u.PublicId IN @wanted AND {Sees}", scope, tx, cancellationToken: ct))).ToDictionary(x => x.Id, x => x.Key);
        long? askedOfKey = null;
        if (draft.AskedOfUserId is { } of)
        {
            if (!found.TryGetValue(of, out var k) || k == userKey) return (null, "Ask someone else who can see this.");
            askedOfKey = k;
        }

        ParentRow? parent = null;
        if (draft.ReplyToId is { } replyTo)
        {
            parent = await c.QuerySingleOrDefaultAsync<ParentRow>(new CommandDefinition("""
                SELECT m.MessageKey AS [Key], m.ParentMessageKey AS ParentKey, m.AuthorUserKey AS AuthorKey, m.AskedOfUserKey AS AskedOfKey, m.TypeCode AS Type, m.AnsweredAtUtc, m.WithdrawnAtUtc
                FROM comm.Message m JOIN comm.Thread t ON t.ThreadKey = m.ThreadKey
                WHERE m.PublicId = @replyTo AND t.SubjectTypeCode = @Type AND t.SubjectPublicId = @Id AND t.MarkText = @Mark AND t.SideCode = N'INTERNAL'
                """, new { replyTo, subject.Type, subject.Id, subject.Mark }, tx, cancellationToken: ct));
            if (parent is null) return (null, "That message is not in this conversation.");
        }

        var added = await ThreadSql.AppendAsync(c, tx, subject.Type, subject.Id, subject.PropertyKey, new ThreadSql.NewMessage(userKey, draft.Type, draft.Text, now)
        {
            Mark = subject.Mark,
            ParentKey = parent is null ? null : ThreadRules.ParentFor(parent.Key, parent.ParentKey), AskedOfKey = askedOfKey, DueDate = draft.DueDate,
        }, ct);

        var mentioned = draft.MentionUserIds.Where(found.ContainsKey).Select(id => found[id]).Distinct().ToList();
        foreach (var key in mentioned)
            await c.ExecuteAsync(new CommandDefinition("INSERT comm.Mention(MessageKey, AppUserKey) VALUES(@message, @key)", new { message = added.Key, key }, tx, cancellationToken: ct));

        long? answeredAsker = null;
        if (parent is not null && ThreadRules.IsOpenQuestion(parent.Type, parent.AnsweredAtUtc, parent.WithdrawnAtUtc) && parent.AskedOfKey is { } who && ThreadRules.Answers(who, userKey))
        {
            answeredAsker = parent.AuthorKey;
            await c.ExecuteAsync(new CommandDefinition("UPDATE comm.Message SET AnsweredAtUtc = @now WHERE MessageKey = @Key", new { now, parent.Key }, tx, cancellationToken: ct));
        }

        // Those who have written here and the record's owners, while they can still see it.
        var involvedScope = new DynamicParameters(Scope(subject, now));
        involvedScope.Add("thread", added.ThreadKey);
        involvedScope.Add("owner", subject.OwnerKey);
        involvedScope.Add("second", subject.SecondOwnerKey);
        var involved = (await c.QueryAsync<long>(new CommandDefinition("""
            SELECT u.AppUserKey FROM app.AppUser u
            WHERE (u.AppUserKey IN(SELECT AuthorUserKey FROM comm.Message WHERE ThreadKey = @thread) OR u.AppUserKey = @owner OR u.AppUserKey = @second)
              AND
            """ + " " + Sees, involvedScope, tx, cancellationToken: ct))).ToList();

        foreach (var notice in ThreadNotices.Plan(new ThreadPost(subject.Type, userKey) { Mentioned = mentioned, AskedOf = askedOfKey, AnsweredAsker = answeredAsker, Involved = involved }))
            await hub.PublishAsync(c, tx, new CommMessage(notice.Code, notice.Recipients, notice.Title,
                subject.Type == ThreadSubjects.Note ? "Open the team page to read it." : subject.Title, now)
            {
                SubjectId = subject.Id, PropertyKey = subject.PropertyKey, Route = RouteTo(subject), ActorUserKey = userKey,
            }, ct);

        if (subject.Type == ThreadSubjects.Finding)
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT mycroft.ChangeFeed(AppUserKey, KindCode, EntityPublicId, CreatedAtUtc)
                SELECT a.AppUserKey, N'FINDING_COMMENTED', @Id, @now FROM mycroft.FindingAudience a WHERE a.FindingKey = @RecordKey AND a.AppUserKey <> @userKey
                """, new { subject.Id, subject.RecordKey, userKey, now }, tx, cancellationToken: ct));

        // A hint only: those reading the conversation fetch it again through the authorised route.
        foreach (var key in involved.Concat(draft.Watching).Distinct().Where(k => k != userKey))
            await c.ExecuteAsync(new CommandDefinition("INSERT comm.ChangeFeed(AppUserKey, KindCode, SubjectPublicId, CreatedAtUtc) VALUES(@key, N'THREAD', @Id, @now)",
                new { key, subject.Id, now }, tx, cancellationToken: ct));

        await tx.CommitAsync(ct);
        return (added.Id, null);
    }

    public async Task<IReadOnlyList<ThreadMark>> MarksAsync(Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ThreadMark>(new CommandDefinition("""
            SELECT t.MarkText AS Mark, COUNT(*) AS [Count] FROM comm.Thread t JOIN comm.Message m ON m.ThreadKey = t.ThreadKey AND m.WithdrawnAtUtc IS NULL
            WHERE t.SubjectTypeCode = N'CHART' AND t.SubjectPublicId = @propertyId AND t.SideCode = N'INTERNAL' GROUP BY t.MarkText ORDER BY t.MarkText
            """, new { propertyId }, cancellationToken: ct))).ToList();
    }

    public async Task<ThreadMessageRef?> MessageAsync(Guid messageId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ThreadMessageRef>(new CommandDefinition("""
            SELECT m.MessageKey AS [Key], m.ParentMessageKey AS ParentKey, m.AuthorUserKey AS AuthorKey, m.AskedOfUserKey AS AskedOfKey, m.TypeCode AS Type,
              CAST(CASE WHEN m.WithdrawnAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Withdrawn, CAST(CASE WHEN m.AnsweredAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Answered,
              t.SubjectTypeCode AS SubjectType, t.SubjectPublicId AS SubjectId, t.MarkText AS Mark, t.SideCode AS Side
            FROM comm.Message m JOIN comm.Thread t ON t.ThreadKey = m.ThreadKey WHERE m.PublicId = @messageId
            """, new { messageId }, cancellationToken: ct));
    }

    public Task EditAsync(long messageKey, string text, DateTime now, CancellationToken ct) => RunAsync("""
        INSERT comm.MessageRevision(MessageKey, BodyText, ReplacedAtUtc) SELECT MessageKey, BodyText, @now FROM comm.Message WHERE MessageKey = @messageKey AND WithdrawnAtUtc IS NULL;
        UPDATE comm.Message SET BodyText = @text, EditedAtUtc = @now WHERE MessageKey = @messageKey AND WithdrawnAtUtc IS NULL;
        """, new { messageKey, text, now }, ct);

    public Task WithdrawAsync(long messageKey, DateTime now, CancellationToken ct) =>
        RunAsync("UPDATE comm.Message SET WithdrawnAtUtc = @now WHERE MessageKey = @messageKey AND WithdrawnAtUtc IS NULL", new { messageKey, now }, ct);

    public Task ReactAsync(long messageKey, long userKey, string code, bool on, DateTime now, CancellationToken ct) => RunAsync(on
        ? "INSERT comm.Reaction(MessageKey, AppUserKey, ReactionCode, CreatedAtUtc) SELECT @messageKey, @userKey, @code, @now WHERE NOT EXISTS(SELECT 1 FROM comm.Reaction WITH (UPDLOCK, HOLDLOCK) WHERE MessageKey = @messageKey AND AppUserKey = @userKey AND ReactionCode = @code)"
        : "DELETE comm.Reaction WHERE MessageKey = @messageKey AND AppUserKey = @userKey AND ReactionCode = @code", new { messageKey, userKey, code, now }, ct);

    public async Task<StandsResult> StandsAsync(ThreadSubject subject, long userKey, string? text, DateTime? seenAtUtc, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var p = new DynamicParameters(new { text, userKey, subject.Type, subject.Id, subject.Mark });
        // DATETIME2 on both sides: the older datetime type would round and never match.
        p.Add("now", now, System.Data.DbType.DateTime2);
        p.Add("seen", seenAtUtc, System.Data.DbType.DateTime2);
        return (StandsResult)await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            UPDATE comm.Thread SET StandsText = @text, StandsByUserKey = CASE WHEN @text IS NULL THEN NULL ELSE @userKey END, StandsAtUtc = CASE WHEN @text IS NULL THEN NULL ELSE CAST(@now AS DATETIME2(3)) END
            WHERE SubjectTypeCode = @Type AND SubjectPublicId = @Id AND MarkText = @Mark AND SideCode = N'INTERNAL'
              AND (StandsAtUtc = CAST(@seen AS DATETIME2(3)) OR (StandsAtUtc IS NULL AND @seen IS NULL));
            IF @@ROWCOUNT > 0 SELECT 0;
            ELSE IF EXISTS(SELECT 1 FROM comm.Thread WHERE SubjectTypeCode = @Type AND SubjectPublicId = @Id AND MarkText = @Mark AND SideCode = N'INTERNAL') SELECT 2;
            ELSE SELECT 1;
            """, p, cancellationToken: ct));
    }

    public Task MarkReadAsync(ThreadSubject subject, long userKey, Guid messageId, DateTime now, CancellationToken ct) => RunAsync("""
        DECLARE @thread BIGINT, @message BIGINT;
        SELECT @thread = t.ThreadKey, @message = m.MessageKey FROM comm.Message m JOIN comm.Thread t ON t.ThreadKey = m.ThreadKey
          WHERE m.PublicId = @messageId AND t.SubjectTypeCode = @Type AND t.SubjectPublicId = @Id AND t.MarkText = @Mark AND t.SideCode = N'INTERNAL';
        IF @thread IS NULL RETURN;
        UPDATE comm.ThreadRead SET LastReadMessageKey = @message, ReadAtUtc = @now WHERE ThreadKey = @thread AND AppUserKey = @userKey AND LastReadMessageKey < @message;
        IF NOT EXISTS(SELECT 1 FROM comm.ThreadRead WITH (UPDLOCK, HOLDLOCK) WHERE ThreadKey = @thread AND AppUserKey = @userKey)
          INSERT comm.ThreadRead(ThreadKey, AppUserKey, LastReadMessageKey, ReadAtUtc) VALUES(@thread, @userKey, @message, @now);
        """, new { messageId, subject.Type, subject.Id, subject.Mark, userKey, now }, ct);

    private async Task RunAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using DbTransaction tx = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(sql, args, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }
}
