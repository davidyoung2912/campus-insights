using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IMeetingReader
{
    Task<MeetingDetail> GetAsync(UserRecord user, Guid packId, CancellationToken ct);
}

public interface IMeetingService : IMeetingReader
{
    Task<MeetingDetail> SetAttendeesAsync(UserRecord user, Guid packId, MeetingAttendeesRequest request, CancellationToken ct);
    Task<MeetingDetail> AddTopicAsync(UserRecord user, Guid packId, MeetingTopicRequest request, CancellationToken ct);
    Task<MeetingDetail> SetTopicAsync(UserRecord user, Guid packId, Guid topicId, MeetingTopicStateRequest request, CancellationToken ct);
    Task<MeetingDetail> OrderTopicsAsync(UserRecord user, Guid packId, MeetingTopicOrderRequest request, CancellationToken ct);
    /// <summary>Runs after a meeting has been recorded as held.</summary>
    Task AfterHeldAsync(UserRecord user, Guid packId, MeetingHeldRequest request, CancellationToken ct);
    Task<int> SweepAsync(CancellationToken ct);
}

/// <summary>Attendees, facilitator and topics of a meeting (collaboration C8). The pack's owner names the people; the owner or facilitator runs it; anyone on it adds a topic.</summary>
public sealed class MeetingService(IMeetingStore store, IClock clock, IAuditLog audit) : IMeetingService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    public Task<int> SweepAsync(CancellationToken ct) => store.SweepAsync(clock.UtcNow, clock.Today, ct);

    private async Task<MeetingRow> FindAsync(UserRecord user, Guid packId, CancellationToken ct) => await store.FindAsync(user.Id, packId, ct) ?? throw ApiException.NotFound();

    private async Task<MeetingRow> RunAsync(UserRecord user, Guid packId, CancellationToken ct)
    {
        var pack = await FindAsync(user, packId, ct);
        return pack.CanRun ? pack : throw ApiException.Forbidden("Only the facilitator can do that.");
    }

    private async Task<IReadOnlyList<MeetingRules.Suggestion>> SuggestionsAsync(UserRecord user, MeetingRow pack, CancellationToken ct) => !pack.CanRun ? []
        : MeetingRules.Suggest(await store.FoundAsync(user.Id, clock.UtcNow, clock.Today, pack, ct), await store.KnownSubjectsAsync(pack.PackKey, ct));

    public async Task<MeetingDetail> GetAsync(UserRecord user, Guid packId, CancellationToken ct)
    {
        var pack = await FindAsync(user, packId, ct);
        return new MeetingDetail(pack.PackId, pack.Title, DateOnly.FromDateTime(pack.NextMeetingDate), pack.IsOwner, pack.CanRun,
            await store.AttendeesAsync(pack.PackKey, ct), await store.TopicsAsync(pack.PackKey, ct),
            (await SuggestionsAsync(user, pack, ct)).Select(s => new MeetingSuggestionData(s.SourceCode, s.SubjectId, s.Title, s.Route)).ToList(),
            await store.OpenActionsAsync(user.Id, clock.UtcNow, clock.Today, pack.PackKey, ct),
            pack.IsOwner ? await store.PeopleAsync(user.Id, ct) : []);
    }

    public async Task<MeetingDetail> SetAttendeesAsync(UserRecord user, Guid packId, MeetingAttendeesRequest request, CancellationToken ct)
    {
        var pack = await FindAsync(user, packId, ct);
        if (!pack.IsOwner) throw ApiException.Forbidden("Only the pack's owner names who attends.");
        var ids = request.AttendeeIds?.Distinct().ToList() ?? [];
        if (ids.Count > MeetingRules.MaxAttendees) throw Bad("attendeeIds", $"At most {MeetingRules.MaxAttendees} people.");
        if (request.FacilitatorId is { } f && !ids.Contains(f)) throw Bad("facilitatorId", "The facilitator is one of the attendees.");
        if (!await store.SetAttendeesAsync(pack, user.Id, clock.UtcNow, ids, request.FacilitatorId, ct)) throw Bad("attendeeIds", "Someone named is not current staff.");
        await audit.WriteAsync(user.ExternalSubject, "MEETING_ATTENDEES_SET", "MEETING_PACK", packId, AuditOutcome.Success, new { count = ids.Count }, ct);
        return await GetAsync(user, packId, ct);
    }

    public async Task<MeetingDetail> AddTopicAsync(UserRecord user, Guid packId, MeetingTopicRequest request, CancellationToken ct)
    {
        var pack = await FindAsync(user, packId, ct);
        var state = request.State;
        bool added;
        if (request.SubjectId is { } subject)
        {
            // A suggestion is accepted or dropped by whoever runs the meeting, with the server's own title.
            if (!pack.CanRun) throw ApiException.Forbidden("Only the facilitator can do that.");
            if (state is not (MeetingRules.Accepted or MeetingRules.Dropped)) throw Bad("state", "Accept or drop the suggestion.");
            var s = (await SuggestionsAsync(user, pack, ct)).FirstOrDefault(x => x.SubjectId == subject && x.SourceCode == request.Source)
                ?? throw ApiException.Conflict("That suggestion is no longer offered. Reload and try again.");
            added = await store.AddTopicAsync(pack.PackKey, user.Id, clock.UtcNow, s.Title, s.SourceCode, s.SubjectId, s.Route, state,
                state == MeetingRules.Dropped ? int.MaxValue : MeetingRules.MaxTopics, ct);
        }
        else
        {
            if (request.Title?.Trim() is not { Length: > 0 and <= MeetingRules.MaxTitle } title) throw Bad("title", $"Give a topic of at most {MeetingRules.MaxTitle} characters.");
            added = await store.AddTopicAsync(pack.PackKey, user.Id, clock.UtcNow, title, MeetingRules.Manual, null, null,
                pack.CanRun ? MeetingRules.Accepted : MeetingRules.Proposed, MeetingRules.MaxTopics, ct);
        }
        if (!added) throw ApiException.Conflict($"A meeting holds at most {MeetingRules.MaxTopics} topics.");
        await audit.WriteAsync(user.ExternalSubject, "MEETING_TOPIC_ADDED", "MEETING_PACK", packId, AuditOutcome.Success, null, ct);
        return await GetAsync(user, packId, ct);
    }

    public async Task<MeetingDetail> SetTopicAsync(UserRecord user, Guid packId, Guid topicId, MeetingTopicStateRequest request, CancellationToken ct)
    {
        var pack = await RunAsync(user, packId, ct);
        if (!MeetingRules.ValidState(request.State)) throw Bad("state", "Choose accepted, dropped, done or proposed.");
        if (!await store.SetTopicAsync(pack.PackKey, topicId, request.State!, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "MEETING_TOPIC_CHANGED", "MEETING_PACK", packId, AuditOutcome.Success, new { request.State }, ct);
        return await GetAsync(user, packId, ct);
    }

    public async Task<MeetingDetail> OrderTopicsAsync(UserRecord user, Guid packId, MeetingTopicOrderRequest request, CancellationToken ct)
    {
        var pack = await RunAsync(user, packId, ct);
        if (request.TopicIds is not { Count: > 0 and <= MeetingRules.MaxTopics } ids) throw Bad("topicIds", "Give the topics in order.");
        await store.OrderTopicsAsync(pack.PackKey, ids, ct);
        return await GetAsync(user, packId, ct);
    }

    public async Task AfterHeldAsync(UserRecord user, Guid packId, MeetingHeldRequest request, CancellationToken ct)
    {
        var pack = await FindAsync(user, packId, ct);
        await store.AfterHeldAsync(pack, user.Id, clock.UtcNow, request.HeldOn!.Value, request.AbsentIds ?? [], ct);
    }
}
