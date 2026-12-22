using System.Data.Common;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>One business event to publish. Keys stay inside the data layer. Give the property by key or by public id, whichever the writer has.</summary>
public sealed record CommMessage(string Code, IReadOnlyCollection<long> Recipients, string Title, string Summary, DateTime Now)
{
    public Guid? SubjectId { get; init; }
    public long? PropertyKey { get; init; }
    public Guid? PropertyId { get; init; }
    public string? Route { get; init; }
    public string? Severity { get; init; }
    public long? ActorUserKey { get; init; }
    /// <summary>A second publication with the same text makes nothing.</summary>
    public string? DedupText { get; init; }
    /// <summary>The writer chose not to post this one to Slack.</summary>
    public bool NoSlack { get; init; }
    /// <summary>For an event that is a number of things; it is all a card says about them.</summary>
    public int? Count { get; init; }
}

/// <summary>
/// The one place a business event becomes messages (HUB-02 to 06). Pass the writer's transaction so a change that rolls back leaves no message. It writes comm.Event,
/// comm.Delivery, the bell row (app.AppNotification) and the change cursor. Nothing else inserts bell rows (src/gates/commCatalog.test.ts).
/// </summary>
public interface ICommHub
{
    /// <summary>Returns the bell row made for each person who got one.</summary>
    Task<IReadOnlyDictionary<long, long>> PublishAsync(DbConnection c, DbTransaction? tx, CommMessage message, CancellationToken ct);
}

public sealed class CommHub(IClock clock, SlackOptions slack) : ICommHub
{
    private const string CoverPrefix = "Cover: ";

    private sealed class PersonRow
    {
        public long UserKey { get; set; }
        public bool CanSee { get; set; }
        public bool Muted { get; set; }
        public long? CoverUserKey { get; set; }
        public bool CoverCanSee { get; set; }
        public short? QuietStartMinute { get; set; }
        public short? QuietEndMinute { get; set; }
        public string? SlackUserRef { get; set; }
    }

    private sealed class PreferenceRow
    {
        public long AppUserKey { get; set; }
        public string KindCode { get; set; } = "";
        public string ChannelCode { get; set; } = "";
        public string ModeCode { get; set; } = "";
    }

    public async Task<IReadOnlyDictionary<long, long>> PublishAsync(DbConnection c, DbTransaction? tx, CommMessage message, CancellationToken ct)
    {
        var type = CommCatalog.Find(message.Code) ?? throw new InvalidOperationException($"Event {message.Code} is not in the catalogue.");
        if (message.Recipients.Count == 0) return new Dictionary<long, long>();
        if (tx is not null) return await WriteAsync(c, tx, type, message, ct);

        // A writer without a transaction still gets the event, the deliveries and the bell rows all or nothing.
        await using var own = await c.BeginTransactionAsync(ct);
        var made = await WriteAsync(c, own, type, message, ct);
        await own.CommitAsync(ct);
        return made;
    }

    private async Task<IReadOnlyDictionary<long, long>> WriteAsync(DbConnection c, DbTransaction t, CommEventType type, CommMessage message, CancellationToken ct)
    {
        var made = new Dictionary<long, long>();
        if (message.DedupText is not null && await c.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(*) FROM comm.Event WITH (UPDLOCK, HOLDLOCK) WHERE DedupText = @DedupText", new { message.DedupText }, t, cancellationToken: ct)) > 0)
            return made;

        var property = await c.QuerySingleOrDefaultAsync<(long Key, Guid Id)?>(new CommandDefinition(
            "SELECT PropertyKey AS [Key], PublicId AS Id FROM dw.DimProperty WHERE PropertyKey = @PropertyKey OR PublicId = @PropertyId",
            new { message.PropertyKey, message.PropertyId }, t, cancellationToken: ct));
        var keys = message.Recipients.Distinct().ToArray();
        var args = new { keys, propertyKey = property?.Key, propertyId = property?.Id, subjectId = message.SubjectId, now = message.Now, today = clock.Today, code = type.Code };

        var people = (await c.QueryAsync<PersonRow>(new CommandDefinition("""
            SELECT u.AppUserKey AS UserKey,
              CAST(CASE WHEN u.UserStatusCode = N'ACTIVE' AND (@propertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)) THEN 1 ELSE 0 END AS BIT) AS CanSee,
              CAST(CASE WHEN EXISTS(SELECT 1 FROM app.Mute m WHERE m.AppUserKey = u.AppUserKey AND m.KindCode = N'MUTE' AND (m.UntilUtc IS NULL OR m.UntilUtc > @now)
                    AND (m.SubjectPublicId = @subjectId OR (m.SubjectTypeCode = N'PROPERTY' AND m.SubjectPublicId = @propertyId))) THEN 1 ELSE 0 END AS BIT) AS Muted,
              cv.CoverUserKey,
              CAST(CASE WHEN w.UserStatusCode = N'ACTIVE' AND (EXISTS(SELECT 1 FROM app.fnAllowedProperty(w.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)) THEN 1 ELSE 0 END AS BIT) AS CoverCanSee,
              s.QuietStartMinute, s.QuietEndMinute,
              (SELECT TOP(1) k.SlackUserRef FROM comm.SlackUserLink k WHERE k.AppUserKey = u.AppUserKey AND k.StatusCode = N'ACTIVE') AS SlackUserRef
            FROM app.AppUser u
            OUTER APPLY(SELECT TOP(1) a.CoverUserKey FROM app.Absence a WHERE a.AppUserKey = u.AppUserKey AND a.CancelledAtUtc IS NULL AND a.StartDate <= @today AND a.EndDate >= @today ORDER BY a.StartDate DESC) cv
            LEFT JOIN app.AppUser w ON w.AppUserKey = cv.CoverUserKey
            LEFT JOIN comm.StaffSetting s ON s.AppUserKey = u.AppUserKey
            WHERE u.AppUserKey IN @keys
            """, args, t, cancellationToken: ct))).ToList();
        var preferences = (await c.QueryAsync<PreferenceRow>(new CommandDefinition(
            "SELECT AppUserKey, KindCode, ChannelCode, ModeCode FROM comm.Preference WHERE AppUserKey IN @keys AND KindCode IN(@code, N'*')",
            args, t, cancellationToken: ct))).ToLookup(p => p.AppUserKey);
        var switches = new CommSwitches((await c.QueryAsync<string>(new CommandDefinition(
            "SELECT ScopeCode + N':' + TargetCode FROM comm.Switch", transaction: t, cancellationToken: ct))).ToHashSet(StringComparer.Ordinal));

        var recipients = people.Select(p => new CommRecipient
        {
            UserKey = p.UserKey, SlackLinked = slack.Simulated && p.SlackUserRef is not null, CanSee = p.CanSee, Muted = p.Muted, CoverUserKey = p.CoverUserKey, CoverCanSee = p.CoverCanSee,
            // A choice for this event beats a choice for everything.
            Modes = preferences[p.UserKey].GroupBy(x => x.ChannelCode).ToDictionary(g => g.Key, g => (g.FirstOrDefault(x => x.KindCode == type.Code) ?? g.First()).ModeCode),
            Quiet = p.QuietStartMinute is { } start && p.QuietEndMinute is { } end ? new QuietHours(start, end) : null,
        });
        var deliveries = CommRouting.Route(type, recipients, message.ActorUserKey, switches, message.Now.Hour * 60 + message.Now.Minute);
        if (deliveries.Count == 0) return made;

        var eventKey = await c.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT comm.Event(EventCode, EventVersion, SourceAppCode, SubjectTypeCode, SubjectPublicId, PropertyKey, DutyCode, SeverityCode, AttentionCode, ActorUserKey, Title, Summary, TargetRoute, DedupText, OccurredAtUtc)
            OUTPUT inserted.EventKey
            VALUES(@Code, @Version, @SourceApp, @SubjectType, @SubjectId, @propertyKey, @DutyCode, @Severity, @AttentionCode, @ActorUserKey, LEFT(@Title, 160), LEFT(@Summary, 500), @Route, @DedupText, @Now)
            """, new
            {
                type.Code, type.Version, type.SourceApp, type.SubjectType, type.DutyCode, type.AttentionCode,
                message.SubjectId, propertyKey = property?.Key, message.Severity, message.ActorUserKey, message.Title, message.Summary, message.Route, message.DedupText, message.Now,
            }, t, cancellationToken: ct));

        // Slack is a channel, not a person: one card per change however many were told (collaboration SL1).
        if (!message.NoSlack && !switches.Off.Contains($"EVENT:{type.Code}") && !switches.Off.Contains($"APP:{type.SourceApp}") && !switches.Off.Contains($"CHANNEL:{NotificationChannels.Slack}"))
            await SlackPlanner.PlanAsync(c, t, slack, type, message, eventKey, property?.Key, ct);

        foreach (var d in deliveries)
        {
            if (d.Channel == NotificationChannels.Slack && d.Outcome is DeliveryOutcomes.Sent or DeliveryOutcomes.HeldQuietHours
                && people.FirstOrDefault(p => p.UserKey == d.UserKey) is { SlackUserRef: { } userRef } person)
            {
                var quiet = d.Outcome == DeliveryOutcomes.HeldQuietHours && person.QuietStartMinute is { } from && person.QuietEndMinute is { } to ? new QuietHours(from, to) : null;
                await SlackPlanner.DirectAsync(c, t, slack, type, message, eventKey, userRef, SlackRules.AfterQuiet(message.Now, quiet), ct);
            }
            long? notificationKey = null;
            if (d.Channel == NotificationChannels.InApp && d.Outcome == DeliveryOutcomes.Sent)
            {
                var title = d.ReasonCode == CommReasons.Cover ? CoverPrefix + message.Title : message.Title;
                notificationKey = await c.ExecuteScalarAsync<long>(new CommandDefinition("""
                    INSERT app.AppNotification(AppUserKey, NotificationTypeCode, Title, Summary, TargetRoute, RelatedEntityPublicId, CreatedAtUtc)
                    OUTPUT inserted.AppNotificationKey
                    VALUES(@UserKey, @Code, LEFT(@title, 160), LEFT(@Summary, 500), @Route, @SubjectId, @Now);
                    """, new { d.UserKey, type.Code, title, message.Summary, message.Route, message.SubjectId, message.Now }, t, cancellationToken: ct));
                made[d.UserKey] = notificationKey.Value;
                await c.ExecuteAsync(new CommandDefinition(
                    "INSERT comm.ChangeFeed(AppUserKey, KindCode, SubjectPublicId, CreatedAtUtc) VALUES(@UserKey, N'NOTICE', @SubjectId, @Now)",
                    new { d.UserKey, message.SubjectId, message.Now }, t, cancellationToken: ct));
            }
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT comm.Delivery(EventKey, AppUserKey, ChannelCode, OutcomeCode, IsSimulated, ReasonCode, CoveringForUserKey, AppNotificationKey, CreatedAtUtc)
                VALUES(@eventKey, @UserKey, @Channel, @Outcome, @Simulated, @ReasonCode, @CoveringForUserKey, @notificationKey, @Now)
                """, new { eventKey, d.UserKey, d.Channel, d.Outcome, d.Simulated, d.ReasonCode, d.CoveringForUserKey, notificationKey, message.Now }, t, cancellationToken: ct));
        }
        return made;
    }
}
