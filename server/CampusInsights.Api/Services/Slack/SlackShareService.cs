using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services.Slack;

public interface ISlackShareService
{
    Task<SlackTargetsData> TargetsAsync(UserRecord user, IReadOnlySet<string> permissions, string subjectType, Guid subjectId, CancellationToken ct);
    Task<SlackPreviewData> PreviewAsync(UserRecord user, IReadOnlySet<string> permissions, SlackShareRequest request, CancellationToken ct);
    Task<SlackReferencesData> ShareAsync(UserRecord user, IReadOnlySet<string> permissions, SlackShareRequest request, CancellationToken ct);
    Task<SlackReferencesData> ReferencesAsync(UserRecord user, IReadOnlySet<string> permissions, string subjectType, Guid subjectId, CancellationToken ct);
}

/// <summary>
/// Sharing a record to an approved channel (collaboration SL3). The record's own read rule decides who may share or see where it went; the channel must fit the record's
/// place and be one the person can see. The note is never written to the audit log.
/// </summary>
public sealed class SlackShareService(IThreadStore records, ISlackShareStore store, ISlackAdminStore admin, SlackOptions options, IAuditLog audit, IClock clock) : ISlackShareService
{
    private sealed record Record(ThreadSubject Subject, SlackPlace? Place);

    public async Task<SlackTargetsData> TargetsAsync(UserRecord user, IReadOnlySet<string> permissions, string subjectType, Guid subjectId, CancellationToken ct)
    {
        var record = await RecordAsync(user, permissions, subjectType, subjectId, ct);
        var channels = await FittingAsync(user, permissions, record, ct);
        return new SlackTargetsData(SlackAdminService.Notice, channels.Select(t => new SlackTargetData(t.Id, t.Name, t.Binding.PurposeCode)).ToList());
    }

    public async Task<SlackPreviewData> PreviewAsync(UserRecord user, IReadOnlySet<string> permissions, SlackShareRequest request, CancellationToken ct)
    {
        var (target, card) = await ComposeAsync(user, permissions, request, ct);
        return new SlackPreviewData(target.Name, card.FallbackText, card.BlocksJson);
    }

    public async Task<SlackReferencesData> ShareAsync(UserRecord user, IReadOnlySet<string> permissions, SlackShareRequest request, CancellationToken ct)
    {
        var (target, card) = await ComposeAsync(user, permissions, request, ct);
        if (!await store.QueueAsync(target.Binding.Key, request.SubjectType, request.SubjectId, request.RequestId ?? Guid.NewGuid(), card, user.Id, clock.UtcNow, ct))
            throw ApiException.Conflict("The Slack app is not installed.");
        await audit.WriteAsync(user.ExternalSubject, "SLACK_SHARE", "SLACK", request.SubjectId, AuditOutcome.Success, new { request.SubjectType, channel = target.Name }, ct);
        return await ReferencesAsync(user, permissions, request.SubjectType, request.SubjectId, ct);
    }

    public async Task<SlackReferencesData> ReferencesAsync(UserRecord user, IReadOnlySet<string> permissions, string subjectType, Guid subjectId, CancellationToken ct)
    {
        await RecordAsync(user, permissions, subjectType, subjectId, ct);
        var visible = await VisibleAsync(user, permissions, ct);
        return new SlackReferencesData(SlackAdminService.Notice, await store.ReferencesAsync(subjectId, visible, ct));
    }

    private async Task<(SlackTarget Target, SlackCard Card)> ComposeAsync(UserRecord user, IReadOnlySet<string> permissions, SlackShareRequest request, CancellationToken ct)
    {
        if (SlackShareRules.NoteProblem(request.Note) is { } problem) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["note"] = [problem] });
        var record = await RecordAsync(user, permissions, request.SubjectType, request.SubjectId, ct);
        var target = (await FittingAsync(user, permissions, record, ct)).FirstOrDefault(t => t.Id == request.ChannelId) ?? throw ApiException.NotFound();
        var card = SlackShareRules.Compose(request.SubjectType, request.SubjectId, record.Place?.PropertyCode, record.Place?.PropertyName, user.DisplayName, request.Note,
            options.AppBaseUrl, clock.UtcNow);
        return (target, card);
    }

    private async Task<Record> RecordAsync(UserRecord user, IReadOnlySet<string> permissions, string subjectType, Guid subjectId, CancellationToken ct)
    {
        if (!options.Simulated) throw ApiException.NotFound();
        if (user.AccessDomainCode is not (AccessRules.Employee or AccessRules.PlatformAdmin)) throw ApiException.Forbidden();
        if (!SlackShareRules.CanShare(subjectType)) throw ApiException.NotFound();
        var subject = await records.SubjectAsync(user.Id, clock.UtcNow, subjectType, subjectId, ct);
        if (subject is null || !permissions.Contains(subject.Permission)) throw ApiException.NotFound();
        return new Record(subject, subject.PropertyKey is { } key ? await store.PlaceAsync(key, ct) : null);
    }

    private Task<IReadOnlySet<string>> VisibleAsync(UserRecord user, IReadOnlySet<string> permissions, CancellationToken ct)
        => admin.VisibleChannelsAsync(user.Id, permissions.Contains(PermissionCodes.AdminAccess), clock.UtcNow, ct);

    private async Task<IReadOnlyList<SlackTarget>> FittingAsync(UserRecord user, IReadOnlySet<string> permissions, Record record, CancellationToken ct)
    {
        var visible = await VisibleAsync(user, permissions, ct);
        return (await store.ChannelsAsync(ct))
            .Where(t => visible.Contains(t.Name) && SlackShareRules.Fits(t.Binding, record.Subject.PropertyKey, record.Place?.RegionKey, clock.UtcNow))
            .ToList();
    }
}
