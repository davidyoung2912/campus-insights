using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Who attends a meeting and what is on it (collaboration C8). The pack itself stays with the meeting pack endpoints.</summary>
public static class MeetingEndpoints
{
    public static RouteGroupBuilder MapMeetingEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Meetings";

        v1.MapGet("/meeting-packs/{packId:guid}/meeting", async (Guid packId, HttpContext http, ICurrentUser current, IMeetingService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), packId, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getMeeting").WithTags(tag);

        v1.MapPut("/meeting-packs/{packId:guid}/attendees", async (Guid packId, MeetingAttendeesRequest body, HttpContext http, ICurrentUser current, IMeetingService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SetAttendeesAsync(await current.LoadAsync(ct), packId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("setMeetingAttendees").WithTags(tag);

        v1.MapPost("/meeting-packs/{packId:guid}/topics", async (Guid packId, MeetingTopicRequest body, HttpContext http, ICurrentUser current, IMeetingService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AddTopicAsync(await current.LoadAsync(ct), packId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("addMeetingTopic").WithTags(tag);

        v1.MapPut("/meeting-packs/{packId:guid}/topics/{topicId:guid}", async (Guid packId, Guid topicId, MeetingTopicStateRequest body, HttpContext http, ICurrentUser current, IMeetingService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.SetTopicAsync(await current.LoadAsync(ct), packId, topicId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("setMeetingTopic").WithTags(tag);

        v1.MapPut("/meeting-packs/{packId:guid}/topic-order", async (Guid packId, MeetingTopicOrderRequest body, HttpContext http, ICurrentUser current, IMeetingService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.OrderTopicsAsync(await current.LoadAsync(ct), packId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("orderMeetingTopics").WithTags(tag);
        return v1;
    }
}
