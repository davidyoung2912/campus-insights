using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Endpoints;

namespace CampusInsights.Api.Services;

/// <summary>The person's own inbox and cover, for callers that must not be able to change anything.</summary>
public interface IInboxReader
{
    Task<InboxData> InboxAsync(UserRecord user, CancellationToken ct);
    Task<CoverData> CoverAsync(UserRecord user, CancellationToken ct);
}

public interface IInboxService : IInboxReader
{
    /// <summary>The same lanes for a Living or Leasing team member, over that app's records only (MYW-09).</summary>
    Task<InboxData> TeamInboxAsync(UserRecord user, string app, CancellationToken ct);
    Task<InboxSummaryData> SummaryAsync(UserRecord user, string? kind, CancellationToken ct);
    Task<InboxData> SnoozeAsync(UserRecord user, SnoozeRequest request, CancellationToken ct);
    Task<InboxData> UnsnoozeAsync(UserRecord user, string subjectType, Guid subjectId, CancellationToken ct);
    Task<RemindData> RemindAsync(UserRecord user, RemindRequest request, CancellationToken ct);
    Task<ReadManyData> ReadManyAsync(UserRecord user, ReadManyRequest request, CancellationToken ct);
    Task<CommSettingsData> SettingsAsync(UserRecord user, CancellationToken ct);
    Task<CommSettingsData> SaveSettingsAsync(UserRecord user, CommSettingsRequest request, CancellationToken ct);
    Task<CommSettingsData> MuteAsync(UserRecord user, string? subjectType, Guid subjectId, bool muted, CancellationToken ct);
    Task<CoverData> AddCoverAsync(UserRecord user, CoverRequest request, CancellationToken ct);
    Task<CoverData> CancelCoverAsync(UserRecord user, Guid absenceId, CancellationToken ct);
    Task<CoverSummaryData> CoveredAsync(UserRecord user, Guid absenceId, CancellationToken ct);
    Task<IReadOnlyList<DeliveryActivityData>> ActivityAsync(UserRecord user, string entityType, Guid entityId, CancellationToken ct);
    Task<CommMeasuresData> MeasuresAsync(UserRecord user, int? days, CancellationToken ct);
}

/// <summary>One inbox (collaboration C1c). The lanes are built from live records by <see cref="InboxRules"/>; acting on a row uses the record's own endpoint.</summary>
public sealed class InboxService(IInboxStore store, ICollaborationService collaboration, IAccessService access, IAuditLog audit, IClock clock) : IInboxService
{
    public const int MaxReadMany = 100;
    public const int MaxPreferences = 100;
    public const int SummaryRows = 5;
    private static readonly string[] SummaryKinds = ["DAILY", "MONDAY"];

    public async Task<InboxData> InboxAsync(UserRecord user, CancellationToken ct)
    {
        var (lists, _) = await BuildAsync(user, ct);
        return new InboxData(lists.NeedsMe, lists.Waiting, lists.ComingUp, lists.Info, lists.Snoozed);
    }

    public async Task<InboxData> TeamInboxAsync(UserRecord user, string app, CancellationToken ct)
    {
        var desk = (await access.PermissionsAsync(ct)).Contains(PermissionCodes.LivingDeskUse);
        var sources = await store.TeamSourcesAsync(user.Id, clock.UtcNow, clock.Today, app, desk, ct);
        var lists = InboxRules.Build(sources, [], [], new HashSet<string>(), false, clock.Today, clock.UtcNow);
        return new InboxData(lists.NeedsMe, lists.Waiting, lists.ComingUp, lists.Info, lists.Snoozed);
    }

    private async Task<(InboxLists Lists, InboxFacts Facts)> BuildAsync(UserRecord user, CancellationToken ct)
    {
        var facts = await store.FactsAsync(user.Id, clock.UtcNow, clock.Today, ct);
        var approvals = (await collaboration.ApprovalsAsync(user, ct)).Items.Select(a => new InboxSource
        {
            SourceCode = InboxSources.ApprovalForMe, SubjectType = "APPROVAL", Title = a.Title, Place = a.Detail, WithName = a.RequestedByName,
            SinceUtc = a.RequestedAtUtc, WaitingCount = 1, Route = a.Route,
        });
        var mayWrite = (await access.PermissionsAsync(ct)).Contains(PermissionCodes.ActionsWrite);
        var lists = InboxRules.Build(facts.Sources.Concat(approvals), facts.Notices, facts.Snoozes, facts.RemindedToday, mayWrite, clock.Today, clock.UtcNow);
        return (lists, facts);
    }

    public async Task<InboxSummaryData> SummaryAsync(UserRecord user, string? kind, CancellationToken ct)
    {
        var code = (kind ?? SummaryKinds[0]).ToUpperInvariant();
        if (!SummaryKinds.Contains(code)) throw Field("kind", "Choose DAILY or MONDAY.");
        var (lists, _) = await BuildAsync(user, ct);
        var overdue = lists.NeedsMe.Count(r => r.DueAtUtc < clock.UtcNow || r.DueDate < clock.Today);
        // Monday looks ahead as well; the other days show only what needs the reader.
        var first = (code == "MONDAY" ? lists.NeedsMe.Concat(lists.ComingUp) : lists.NeedsMe).Take(SummaryRows).Select(r => r.Title).ToList();
        return new InboxSummaryData(code, clock.Today, lists.NeedsMe.Count, overdue, lists.Waiting.Count, lists.ComingUp.Count, lists.Info.Count, first);
    }

    public async Task<InboxData> SnoozeAsync(UserRecord user, SnoozeRequest request, CancellationToken ct)
    {
        var until = request.UntilUtc.ToUniversalTime();
        if (!InboxRules.CanSnoozeUntil(until, clock.UtcNow)) throw Field("untilUtc", $"Snooze to a later time, at most {InboxRules.MaxSnoozeDays} days away.");
        var (lists, _) = await BuildAsync(user, ct);
        var mine = lists.NeedsMe.Concat(lists.ComingUp).Where(r => r.SubjectType == request.SubjectType && r.SubjectId == request.SubjectId).ToList();
        if (mine.Any(r => r.Severity == "CRITICAL")) throw ApiException.Conflict("A critical item cannot be snoozed.");
        var row = mine.FirstOrDefault(r => r.Actions.Contains(InboxRowActions.Snooze)) ?? throw ApiException.NotFound();
        await store.SnoozeAsync(user.Id, clock.UtcNow, row.SubjectType, request.SubjectId, until, ct);
        return await InboxAsync(user, ct);
    }

    public async Task<InboxData> UnsnoozeAsync(UserRecord user, string subjectType, Guid subjectId, CancellationToken ct)
    {
        await store.UnsnoozeAsync(user.Id, Subject(subjectType, CommSettingsRules.SnoozeSubjects), subjectId, ct);
        return await InboxAsync(user, ct);
    }

    public async Task<RemindData> RemindAsync(UserRecord user, RemindRequest request, CancellationToken ct)
    {
        var (lists, facts) = await BuildAsync(user, ct);
        var row = lists.Waiting.FirstOrDefault(r => r.SourceCode == request.SourceCode && r.RowId == request.RowId);
        var source = row is null ? null : facts.Sources.First(s => s.SourceCode == row.SourceCode && (s.RowId ?? s.SubjectId) == row.RowId);
        if (source?.OtherUserKey is null) throw ApiException.NotFound();
        if (!row!.Actions.Contains(InboxRowActions.Remind) || !await store.RemindAsync(user.Id, clock.UtcNow, clock.Today, source, ct))
            throw ApiException.Conflict("A reminder has already gone today.");
        await audit.WriteAsync(user.ExternalSubject, "REMINDER_SENT", source.SubjectType, source.SubjectId, AuditOutcome.Success, null, ct);
        return new RemindData(source.WithName!);
    }

    public async Task<ReadManyData> ReadManyAsync(UserRecord user, ReadManyRequest request, CancellationToken ct)
    {
        var ids = request.NotificationIds?.Distinct().ToList() ?? [];
        if (ids.Count is 0 or > MaxReadMany) throw Field("notificationIds", $"Choose 1 to {MaxReadMany} notices.");
        return new ReadManyData(await store.ReadManyAsync(user.Id, clock.UtcNow, ids, ct));
    }

    public async Task<CommSettingsData> SettingsAsync(UserRecord user, CancellationToken ct)
    {
        var (preferences, start, end, mutes) = await store.SettingsAsync(user.Id, clock.UtcNow, ct);
        var kinds = CommCatalog.Events.Select(e => new CommKindData(e.Code, e.Label)).Prepend(new CommKindData(CommSettingsRules.AllKinds, "Everything")).ToList();
        return new CommSettingsData(kinds, CommSettingsRules.Channels, preferences, start, end, mutes);
    }

    public async Task<CommSettingsData> SaveSettingsAsync(UserRecord user, CommSettingsRequest request, CancellationToken ct)
    {
        var preferences = request.Preferences ?? [];
        if (preferences.Count > MaxPreferences) throw Field("preferences", "Too many choices.");
        var problem = preferences.Select(p => CommSettingsRules.PreferenceProblem(p.KindCode, p.ChannelCode, p.ModeCode)).FirstOrDefault(x => x is not null);
        if (problem is not null) throw Field("preferences", problem);
        if (preferences.Select(p => (p.KindCode, p.ChannelCode)).Distinct().Count() != preferences.Count) throw Field("preferences", "One choice for each kind and channel.");
        if (CommSettingsRules.QuietProblem(request.QuietStartMinute, request.QuietEndMinute) is { } quiet) throw Field("quietStartMinute", quiet);
        await store.SaveSettingsAsync(user.Id, preferences, request.QuietStartMinute, request.QuietEndMinute, ct);
        await audit.WriteAsync(user.ExternalSubject, "COMM_PREFERENCES_SAVED", "USER", user.PublicId, AuditOutcome.Success, new { choices = preferences.Count }, ct);
        return await SettingsAsync(user, ct);
    }

    public async Task<CommSettingsData> MuteAsync(UserRecord user, string? subjectType, Guid subjectId, bool muted, CancellationToken ct)
    {
        await store.SetMuteAsync(user.Id, clock.UtcNow, Subject(subjectType, CommSettingsRules.MuteSubjects), subjectId, muted, ct);
        return await SettingsAsync(user, ct);
    }

    public Task<CoverData> CoverAsync(UserRecord user, CancellationToken ct) => store.CoverAsync(user.Id, clock.UtcNow, clock.Today, ct);

    public async Task<CoverData> AddCoverAsync(UserRecord user, CoverRequest request, CancellationToken ct)
    {
        if (CommSettingsRules.CoverProblem(request.StartDate, request.EndDate, clock.Today) is { } problem) throw Field("endDate", problem);
        var result = await store.AddCoverAsync(user.Id, clock.UtcNow, request.CoverUserId, request.StartDate, request.EndDate, ct);
        if (result == CoverResult.InvalidPerson) throw Field("coverUserId", "Choose someone who already has access to your properties.");
        if (result == CoverResult.Overlap) throw ApiException.Conflict("You already have cover for some of those days.");
        await audit.WriteAsync(user.ExternalSubject, "COVER_SET", "USER", request.CoverUserId, AuditOutcome.Success, new { request.StartDate, request.EndDate }, ct);
        return await CoverAsync(user, ct);
    }

    public async Task<CoverData> CancelCoverAsync(UserRecord user, Guid absenceId, CancellationToken ct)
    {
        if (!await store.CancelCoverAsync(user.Id, clock.UtcNow, absenceId, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "COVER_CANCELLED", "ABSENCE", absenceId, AuditOutcome.Success, null, ct);
        return await CoverAsync(user, ct);
    }

    public async Task<CoverSummaryData> CoveredAsync(UserRecord user, Guid absenceId, CancellationToken ct)
        => new(await store.CoveredAsync(user.Id, clock.UtcNow, absenceId, ct) ?? throw ApiException.NotFound());

    public async Task<IReadOnlyList<DeliveryActivityData>> ActivityAsync(UserRecord user, string entityType, Guid entityId, CancellationToken ct)
    {
        var type = entityType.ToUpperInvariant();
        if (!CommCatalog.Events.Any(e => e.SubjectType == type)) throw ApiException.NotFound();
        var isManager = (await access.PermissionsAsync(ct)).Contains(PermissionCodes.ResponsibilityManage);
        return await store.ActivityAsync(user.Id, clock.UtcNow, type, entityId, isManager, ct);
    }

    public async Task<CommMeasuresData> MeasuresAsync(UserRecord user, int? days, CancellationToken ct)
    {
        var period = days ?? CommMeasures.DefaultDays;
        if (period is < 1 or > CommMeasures.MaxDays) throw Field("days", $"Choose 1 to {CommMeasures.MaxDays} days.");
        var now = clock.UtcNow;
        var (facts, assignments) = await store.MeasuresAsync(user.Id, now, now.AddDays(-period), ct);
        return new CommMeasuresData(period, CommMeasures.Calculate(facts, assignments, period, now));
    }

    private static string Subject(string? type, IReadOnlyList<string> allowed)
    {
        var code = type?.ToUpperInvariant() ?? "";
        return allowed.Contains(code) ? code : throw Field("subjectType", "Choose a type from the list.");
    }

    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });
}
