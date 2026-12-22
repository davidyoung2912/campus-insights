using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record NewDeskInteraction(long UserKey, long PropertyKey, string Email, Guid Id, Guid RequestId, string Channel, string Direction, string Category, string? Note, DateTime NowUtc);
public sealed record NewDeskHistory(long UserKey, long PropertyKey, string Email, string Kind, string Detail, DateTime NowUtc, DateOnly? DueOn = null, DateOnly? DoneOn = null);
public sealed record DeskCallbackRow(Guid Id, long PropertyKey, Guid PropertyId, string PropertyName, string Topic, string? Note, string Preference, string? Phone, string RequesterName, bool Linked, DateTime CreatedAtUtc);
public sealed record DeskEscalationNote(Guid SourceId, string? Reply, bool KnowledgeGap, string ActorName, DateTime AtUtc);

/// <summary>
/// The leasing consultant's records (LSG13). Every read and write is limited to the signed-in person's properties through <c>app.fnAllowedProperty</c> in SQL, so a property key taken from an earlier
/// read cannot reach another property.
/// </summary>
public interface ILeasingDeskStore
{
    Task<DeskData> LoadAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<DeskCallbackRow>> CallbacksAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<DeskEscalationNote>> EscalationNotesAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>False when the owner is no longer the one expected, so two people cannot overwrite each other.</summary>
    Task<bool> SetOwnerAsync(long userKey, long propertyKey, string email, long? expectedOwner, long? owner, NewDeskHistory history, CancellationToken ct);
    /// <summary>Sets or clears (null code) the one next step, claiming an unowned lead. False when the version is not the one expected.</summary>
    Task<bool> SetNextStepAsync(long userKey, long propertyKey, string email, string? code, DateOnly? dueOn, int expectedVersion, NewDeskHistory history, CancellationToken ct);
    Task SetMatchAsync(long userKey, long propertyKey, string emailA, string emailB, string decision, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records the contact once per request id. An outbound one also marks the person's new leads at the property contacted. False when that request was already saved.</summary>
    Task<bool> AddInteractionAsync(NewDeskInteraction interaction, CancellationToken ct);
    Task AddHistoryAsync(NewDeskHistory history, CancellationToken ct);
    /// <summary>Records that a question or callback was handled; a question is marked answered or closed. False when already handled.</summary>
    Task<bool> HandleAsync(long userKey, long propertyKey, Guid sourceId, bool question, string? reply, bool knowledgeGap, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperLeasingDeskStore(IDbConnectionFactory db) : ILeasingDeskStore
{
    private const string Scope = " JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey AND p.IsActive = 1 JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey ";
    private const string Allowed = " EXISTS (SELECT 1 FROM app.fnAllowedProperty(@userKey, @nowUtc) al WHERE al.PropertyKey = @propertyKey) ";

    private sealed class LeadRow { public long PropertyKey { get; set; } public Guid PropertyId { get; set; } public string PropertyName { get; set; } = ""; public string Email { get; set; } = ""; public string GivenName { get; set; } = ""; public Guid Id { get; set; } public string? Phone { get; set; } public string FollowUp { get; set; } = ""; public string? Term { get; set; } public string ConsentVersion { get; set; } = ""; public DateTime ConsentAtUtc { get; set; } public string Source { get; set; } = ""; public string Status { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } public DateTime? ContactedAtUtc { get; set; } public int RepeatCount { get; set; } }
    private sealed class TourRow { public long PropertyKey { get; set; } public Guid PropertyId { get; set; } public string PropertyName { get; set; } = ""; public string Email { get; set; } = ""; public string GivenName { get; set; } = ""; public Guid Id { get; set; } public string? Phone { get; set; } public string FollowUp { get; set; } = ""; public string ConsentVersion { get; set; } = ""; public DateTime ConsentAtUtc { get; set; } public string Status { get; set; } = ""; public DateTime SlotDate { get; set; } public TimeSpan Start { get; set; } public byte PartySize { get; set; } public string? AccessNeed { get; set; } public string? HostName { get; set; } public DateTime CreatedAtUtc { get; set; } }
    private sealed class QuestionRow { public long PropertyKey { get; set; } public Guid PropertyId { get; set; } public string PropertyName { get; set; } = ""; public string Email { get; set; } = ""; public string GivenName { get; set; } = ""; public Guid Id { get; set; } public string? Phone { get; set; } public string FollowUp { get; set; } = ""; public string ConsentVersion { get; set; } = ""; public DateTime ConsentAtUtc { get; set; } public string Topic { get; set; } = ""; public string? Note { get; set; } public string Status { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } public DateTime? AnsweredAtUtc { get; set; } }
    private sealed class ApplicationRow { public long PropertyKey { get; set; } public Guid PropertyId { get; set; } public string PropertyName { get; set; } = ""; public string Email { get; set; } = ""; public string GivenName { get; set; } = ""; public Guid Id { get; set; } public string Status { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } public DateTime? SubmittedAtUtc { get; set; } public string? Phone { get; set; } public string? FollowUp { get; set; } public string? ConsentVersion { get; set; } public DateTime? ConsentAtUtc { get; set; } public bool EmailVerified { get; set; } public bool MarketingOptIn { get; set; } }
    private sealed class WorkRow { public long PropertyKey { get; set; } public string Email { get; set; } = ""; public long? OwnerKey { get; set; } public Guid? OwnerId { get; set; } public string? OwnerName { get; set; } public string? NextCode { get; set; } public DateTime? NextDueOn { get; set; } public int Version { get; set; } }
    private sealed class HistoryRow { public long PropertyKey { get; set; } public string Email { get; set; } = ""; public string Kind { get; set; } = ""; public string Detail { get; set; } = ""; public long ActorKey { get; set; } public string ActorName { get; set; } = ""; public DateTime AtUtc { get; set; } public DateTime? DueOn { get; set; } public DateTime? DoneOn { get; set; } }

    public async Task<DeskData> LoadAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, nowUtc };
        async Task<List<T>> Read<T>(string sql) => (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
        static DateOnly? Day(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;

        var leads = await Read<LeadRow>("SELECT x.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, LOWER(x.Email) AS Email, x.GivenName, x.PublicId AS Id, x.PhoneText AS Phone, x.FollowUpCode AS FollowUp, x.MoveInTermCode AS Term, x.ConsentVersion, x.ConsentAtUtc, x.SourceCode AS Source, x.StatusCode AS Status, x.CreatedAtUtc, x.ContactedAtUtc, x.RepeatCount FROM app.LeasingLead x" + Scope);
        var tours = await Read<TourRow>("SELECT x.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, LOWER(x.Email) AS Email, x.GivenName, x.PublicId AS Id, x.PhoneText AS Phone, x.FollowUpCode AS FollowUp, x.ConsentVersion, x.ConsentAtUtc, x.StatusCode AS Status, x.SlotDate, x.SlotTime AS Start, x.PartySize, x.AccessNeedCode AS AccessNeed, x.HostName, x.CreatedAtUtc FROM app.LeasingTourBooking x" + Scope);
        var questions = await Read<QuestionRow>("SELECT x.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, LOWER(x.Email) AS Email, x.GivenName, x.PublicId AS Id, x.PhoneText AS Phone, x.FollowUpCode AS FollowUp, x.ConsentVersion, x.ConsentAtUtc, x.TopicCode AS Topic, x.NoteText AS Note, x.StatusCode AS Status, x.CreatedAtUtc, x.AnsweredAtUtc FROM app.LeasingQuestion x" + Scope);
        var applications = await Read<ApplicationRow>("""
            SELECT x.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, LOWER(u.EmailAddress) AS Email, u.DisplayName AS GivenName, x.PublicId AS Id, x.StatusCode AS Status, x.CreatedAtUtc, a.SubmittedAtUtc,
                   pr.PhoneText AS Phone, pr.FollowUpCode AS FollowUp, pr.ConsentVersion, pr.ConsentAtUtc, CAST(CASE WHEN pr.EmailVerifiedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS EmailVerified,
                   CAST(ISNULL(pr.MarketingOptIn, 0) AS BIT) AS MarketingOptIn
            FROM app.LeasingHandoff x JOIN app.AppUser u ON u.AppUserKey = x.AppUserKey
            LEFT JOIN app.LeasingApplication a ON a.LeasingHandoffKey = x.LeasingHandoffKey
            LEFT JOIN app.LeasingProspectProfile pr ON pr.AppUserKey = x.AppUserKey
            """ + Scope);
        var events = await Read<DeskEvent>("SELECT x.PropertyKey, LOWER(u.EmailAddress) AS Email, e.StatusCode AS Status, e.SourceText AS Source, e.ObservedAtUtc AS AtUtc FROM app.LeasingApplicationEvent e JOIN app.LeasingApplication x ON x.LeasingApplicationKey = e.LeasingApplicationKey JOIN app.AppUser u ON u.AppUserKey = x.AppUserKey" + Scope);
        var asked = await Read<DeskApplicationQuestion>("SELECT x.PropertyKey, LOWER(u.EmailAddress) AS Email, m.TitleText AS Title, m.BodyText AS Body, m.CreatedAtUtc AS AtUtc FROM app.LeasingApplicationMessage m JOIN app.LeasingApplication x ON x.LeasingApplicationKey = m.LeasingApplicationKey JOIN app.AppUser u ON u.AppUserKey = x.AppUserKey" + Scope + "WHERE m.KindCode = N'QUESTION'");
        var work = await Read<WorkRow>("SELECT x.PropertyKey, x.Email, x.OwnerUserKey AS OwnerKey, u.PublicId AS OwnerId, u.DisplayName AS OwnerName, x.NextCode, x.NextDueOn, x.Version FROM app.LeasingLeadWork x LEFT JOIN app.AppUser u ON u.AppUserKey = x.OwnerUserKey" + Scope);
        var history = await Read<HistoryRow>("SELECT x.PropertyKey, x.Email, x.KindCode AS Kind, x.DetailText AS Detail, x.ActorUserKey AS ActorKey, u.DisplayName AS ActorName, x.AtUtc, x.DueOn, x.DoneOn FROM app.LeasingLeadHistory x JOIN app.AppUser u ON u.AppUserKey = x.ActorUserKey" + Scope);
        var interactions = await Read<DeskInteraction>("SELECT x.PropertyKey, x.Email, x.PublicId AS Id, x.ActorUserKey AS ActorKey, u.DisplayName AS ActorName, x.ChannelCode AS Channel, x.DirectionCode AS Direction, x.CategoryCode AS Category, x.NoteText AS Note, x.DeliveryCode AS Delivery, x.AtUtc FROM app.LeasingInteraction x JOIN app.AppUser u ON u.AppUserKey = x.ActorUserKey" + Scope);
        var reviews = await Read<DeskMatchReview>("SELECT x.PropertyKey, x.EmailA, x.EmailB, x.DecisionCode AS Decision FROM app.LeasingMatchReview x" + Scope);
        var colleagues = await Read<DeskColleague>("""
            SELECT p.PropertyKey, u.AppUserKey AS UserKey, u.PublicId AS Id, u.DisplayName AS Name
            FROM app.AppUser u
            JOIN app.UserRole ur ON ur.AppUserKey = u.AppUserKey
            JOIN app.RolePermission rp ON rp.RoleKey = ur.RoleKey
            JOIN app.Permission pm ON pm.PermissionKey = rp.PermissionKey AND pm.PermissionCode = N'LEASINGTEAM.LEADS'
            CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @nowUtc) p
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey
            WHERE u.UserStatusCode = N'ACTIVE' AND u.AppUserKey <> @userKey
            """);

        return new DeskData(
            leads.Select(r => new DeskLead(r.PropertyKey, r.PropertyId, r.PropertyName, r.Email, r.GivenName, r.Id, r.Phone, r.FollowUp, r.Term, r.ConsentVersion, r.ConsentAtUtc, r.Source, r.Status, r.CreatedAtUtc, r.ContactedAtUtc, r.RepeatCount)).ToList(),
            tours.Select(r => new DeskTour(r.PropertyKey, r.PropertyId, r.PropertyName, r.Email, r.GivenName, r.Id, r.Phone, r.FollowUp, r.ConsentVersion, r.ConsentAtUtc, r.Status, DateOnly.FromDateTime(r.SlotDate), r.Start, r.PartySize, r.AccessNeed, r.HostName, r.CreatedAtUtc)).ToList(),
            questions.Select(r => new DeskQuestion(r.PropertyKey, r.PropertyId, r.PropertyName, r.Email, r.GivenName, r.Id, r.Phone, r.FollowUp, r.ConsentVersion, r.ConsentAtUtc, r.Topic, r.Note, r.Status, r.CreatedAtUtc, r.AnsweredAtUtc)).ToList(),
            applications.Select(r => new DeskApplication(r.PropertyKey, r.PropertyId, r.PropertyName, r.Email, r.GivenName, r.Id, r.Status, r.CreatedAtUtc, r.SubmittedAtUtc, r.Phone, r.FollowUp, r.ConsentVersion, r.ConsentAtUtc, r.EmailVerified, r.MarketingOptIn)).ToList(),
            events, asked,
            work.Select(r => new DeskWork(r.PropertyKey, r.Email, r.OwnerKey, r.OwnerId, r.OwnerName, r.NextCode, Day(r.NextDueOn), r.Version)).ToList(),
            history.Select(r => new DeskHistory(r.PropertyKey, r.Email, r.Kind, r.Detail, r.ActorKey, r.ActorName, r.AtUtc, Day(r.DueOn), Day(r.DoneOn))).ToList(),
            interactions, reviews, colleagues);
    }

    public async Task<IReadOnlyList<DeskCallbackRow>> CallbacksAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DeskCallbackRow>(new CommandDefinition(
            "SELECT x.PublicId AS Id, x.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, x.TopicCode AS Topic, x.NoteText AS Note, x.PreferenceCode AS Preference, x.PhoneText AS Phone, u.DisplayName AS RequesterName, CAST(CASE WHEN x.LeasingShareKey IS NULL THEN 0 ELSE 1 END AS BIT) AS Linked, x.CreatedAtUtc FROM app.LeasingCallback x JOIN app.AppUser u ON u.AppUserKey = x.RequesterUserKey" + Scope,
            new { userKey, nowUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<DeskEscalationNote>> EscalationNotesAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DeskEscalationNote>(new CommandDefinition(
            "SELECT x.SourcePublicId AS SourceId, x.ReplyText AS Reply, x.KnowledgeGap, u.DisplayName AS ActorName, x.AtUtc FROM app.LeasingEscalationNote x JOIN app.AppUser u ON u.AppUserKey = x.ActorUserKey" + Scope,
            new { userKey, nowUtc }, cancellationToken: ct))).ToList();
    }

    private const string InsertHistory = "INSERT INTO app.LeasingLeadHistory(PropertyKey, Email, KindCode, DetailText, ActorUserKey, AtUtc, DueOn, DoneOn) VALUES(@propertyKey, @email, @kind, @detail, @userKey, @nowUtc, @dueOn, @doneOn)";
    private static object HistoryArgs(NewDeskHistory h) => new { userKey = h.UserKey, propertyKey = h.PropertyKey, email = h.Email, kind = h.Kind, detail = h.Detail, nowUtc = h.NowUtc, dueOn = h.DueOn?.ToDateTime(TimeOnly.MinValue), doneOn = h.DoneOn?.ToDateTime(TimeOnly.MinValue) };
    private const string EnsureWork = "IF NOT EXISTS (SELECT 1 FROM app.LeasingLeadWork WITH (UPDLOCK, HOLDLOCK) WHERE PropertyKey = @propertyKey AND Email = @email) AND " + Allowed
        + " INSERT INTO app.LeasingLeadWork(PropertyKey, Email, UpdatedAtUtc) VALUES(@propertyKey, @email, @nowUtc)";

    /// <summary>One guarded change to a lead's work row and its history line, together or not at all.</summary>
    private async Task<bool> ChangeWorkAsync(string updateSql, object args, NewDeskHistory history, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(EnsureWork, args, tx, cancellationToken: ct));
        if (await c.ExecuteAsync(new CommandDefinition(updateSql, args, tx, cancellationToken: ct)) == 0) { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition(InsertHistory, HistoryArgs(history), tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public Task<bool> SetOwnerAsync(long userKey, long propertyKey, string email, long? expectedOwner, long? owner, NewDeskHistory history, CancellationToken ct) =>
        ChangeWorkAsync("UPDATE app.LeasingLeadWork SET OwnerUserKey = @owner, Version = Version + 1, UpdatedAtUtc = @nowUtc WHERE PropertyKey = @propertyKey AND Email = @email AND ISNULL(OwnerUserKey, 0) = ISNULL(@expectedOwner, 0) AND " + Allowed,
            new { userKey, propertyKey, email, expectedOwner, owner, nowUtc = history.NowUtc }, history, ct);

    public Task<bool> SetNextStepAsync(long userKey, long propertyKey, string email, string? code, DateOnly? dueOn, int expectedVersion, NewDeskHistory history, CancellationToken ct) =>
        ChangeWorkAsync("UPDATE app.LeasingLeadWork SET NextCode = @code, NextDueOn = @dueOn, OwnerUserKey = ISNULL(OwnerUserKey, @userKey), Version = Version + 1, UpdatedAtUtc = @nowUtc WHERE PropertyKey = @propertyKey AND Email = @email AND Version = @expectedVersion AND " + Allowed,
            new { userKey, propertyKey, email, code, dueOn = dueOn?.ToDateTime(TimeOnly.MinValue), expectedVersion, nowUtc = history.NowUtc }, history, ct);

    public async Task SetMatchAsync(long userKey, long propertyKey, string emailA, string emailB, string decision, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "IF " + Allowed + "BEGIN UPDATE app.LeasingMatchReview SET DecisionCode = @decision, ActorUserKey = @userKey, AtUtc = @nowUtc WHERE PropertyKey = @propertyKey AND EmailA = @emailA AND EmailB = @emailB; "
            + "IF @@ROWCOUNT = 0 INSERT INTO app.LeasingMatchReview(PropertyKey, EmailA, EmailB, DecisionCode, ActorUserKey, AtUtc) VALUES(@propertyKey, @emailA, @emailB, @decision, @userKey, @nowUtc); END",
            new { userKey, propertyKey, emailA, emailB, decision, nowUtc }, cancellationToken: ct));
    }

    public async Task<bool> AddInteractionAsync(NewDeskInteraction i, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var args = new { userKey = i.UserKey, propertyKey = i.PropertyKey, email = i.Email, id = i.Id, requestId = i.RequestId, channel = i.Channel, direction = i.Direction, category = i.Category, note = i.Note, delivery = i.Direction == LeasingDeskRules.Outbound ? "RECORDED_NOT_SENT" : "RECEIVED", nowUtc = i.NowUtc };
        var added = await c.ExecuteAsync(new CommandDefinition(
            "INSERT INTO app.LeasingInteraction(PublicId, PropertyKey, Email, ActorUserKey, RequestPublicId, ChannelCode, DirectionCode, CategoryCode, NoteText, DeliveryCode, AtUtc) "
            + "SELECT @id, @propertyKey, @email, @userKey, @requestId, @channel, @direction, @category, @note, @delivery, @nowUtc WHERE " + Allowed
            + "AND NOT EXISTS (SELECT 1 FROM app.LeasingInteraction WITH (UPDLOCK, HOLDLOCK) WHERE ActorUserKey = @userKey AND RequestPublicId = @requestId)", args, tx, cancellationToken: ct));
        if (added == 0) { await tx.RollbackAsync(ct); return false; }
        if (i.Direction == LeasingDeskRules.Outbound)
            await c.ExecuteAsync(new CommandDefinition(
                "UPDATE app.LeasingLead SET StatusCode = N'CONTACTED', ContactedAtUtc = @nowUtc WHERE PropertyKey = @propertyKey AND Email = @email AND StatusCode = N'NEW' AND " + Allowed, args, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task AddHistoryAsync(NewDeskHistory history, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(InsertHistory, HistoryArgs(history), cancellationToken: ct));
    }

    public async Task<bool> HandleAsync(long userKey, long propertyKey, Guid sourceId, bool question, string? reply, bool knowledgeGap, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var args = new { userKey, propertyKey, sourceId, reply, knowledgeGap, nowUtc };
        var added = await c.ExecuteAsync(new CommandDefinition(
            "INSERT INTO app.LeasingEscalationNote(SourcePublicId, PropertyKey, ReplyText, KnowledgeGap, ActorUserKey, AtUtc) SELECT @sourceId, @propertyKey, @reply, @knowledgeGap, @userKey, @nowUtc WHERE " + Allowed
            + "AND NOT EXISTS (SELECT 1 FROM app.LeasingEscalationNote WITH (UPDLOCK, HOLDLOCK) WHERE SourcePublicId = @sourceId)", args, tx, cancellationToken: ct));
        if (added == 0) { await tx.RollbackAsync(ct); return false; }
        if (question)
            await c.ExecuteAsync(new CommandDefinition(
                "UPDATE app.LeasingQuestion SET StatusCode = CASE WHEN @reply IS NULL THEN N'CLOSED' ELSE N'ANSWERED' END, AnsweredAtUtc = CASE WHEN @reply IS NULL THEN AnsweredAtUtc ELSE @nowUtc END WHERE PublicId = @sourceId AND PropertyKey = @propertyKey AND StatusCode = N'NEW'",
                args, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }
}
