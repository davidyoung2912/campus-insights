using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface IResidentCommsReader
{
    /// <summary>The page. Without <paramref name="canSend"/> (the Home widget, a reader) no template is listed and nothing can be withdrawn or decided.</summary>
    Task<ResidentCommsData> PageAsync(UserRecord user, Guid? propertyId, bool canSend, CancellationToken ct);
}

public interface IResidentCommsService : IResidentCommsReader
{
    Task<CommsSendResult> PreviewAsync(UserRecord user, CommsSendRequest request, CancellationToken ct);
    Task<CommsSendResult> SendAsync(UserRecord user, CommsSendRequest request, CancellationToken ct);
    Task<CommsSendResult> DecideAsync(UserRecord user, Guid broadcastId, string? decision, CancellationToken ct);
    Task WithdrawAsync(UserRecord user, Guid touchpointId, CancellationToken ct);
}

/// <summary>
/// The Insights side of the Campus Living loop (CL7): how residents are being talked to, and the staff sends. Residents are account and unit codes, never names. Staff pick a template
/// and never write what a resident reads; a send to more residents than the threshold waits for a second person, who is not the sender; the audience is worked out again at approval,
/// under the approver's own scope. Every send, decision and withdrawal is audited with codes and counts only.
/// </summary>
public sealed class ResidentCommsService(IResidentCommsStore store, IClock clock, IAuditLog audit) : IResidentCommsService
{
    public const string Basis = "Acknowledgement rate is acknowledged divided by acknowledgements issued; a rate with none issued has no value. Answer time is the days from delivery to the resident's first answer, over the items answered. Both are ratios of sums.";

    private DateTime Now => clock.UtcNow;
    private DateOnly Today => clock.Today;
    private static ApiException Bad(IReadOnlyDictionary<string, string> p) => ApiException.Invalid(errors: p.ToDictionary(x => x.Key, x => new[] { x.Value }));

    public async Task<ResidentCommsData> PageAsync(UserRecord user, Guid? propertyId, bool canSend, CancellationToken ct)
    {
        var aggregates = await store.AggregatesAsync(user.Id, Now, Today, propertyId, ct);
        if (propertyId is not null && aggregates.Count == 0 && await store.ResidentsAsync(user.Id, Now, Today, propertyId.Value, ct) is null) throw ApiException.NotFound();
        var statuses = await store.StatusCountsAsync(user.Id, Now, propertyId, ct);
        var oldest = await store.OldestOpenAsync(user.Id, Now, Today, propertyId, ResidentCommsParameters.OldestOpenLimit, ct);
        var sends = await store.BroadcastsAsync(user.Id, Now, propertyId, ResidentCommsParameters.RecentSendLimit, ct);
        return new ResidentCommsData(
            Line(ResidentCommsCalculator.Total(aggregates)),
            ResidentCommsCalculator.ByProperty(aggregates).Select(Line).ToList(),
            ResidentCommsCalculator.ByPropertyAndPhase(aggregates, LivingStages.Journey).Select(Line).ToList(),
            TouchpointStatuses.All.Select(s => new CommsStatusData(s, statuses.Where(x => x.StatusCode == s).Sum(x => x.Count))).Where(s => s.Count > 0).ToList(),
            oldest.Select(o => Open(o, canSend)).ToList(),
            sends.Select(b => Send(b, user.Id, canSend)).ToList(),
            canSend ? ResidentCommsRules.Sendable.Select(t => new CommsTemplateData(t.Code, t.Kind, t.Category, t.Title, t.Phases, t.DueDays, ResidentCommsRules.TakesDate(t), ResidentCommsRules.Body(t, null))).ToList() : [],
            ResidentCommsParameters.BroadcastApprovalThreshold, canSend, Basis);
    }

    private static CommsLineData Line(CommsLine l) => new(l.PropertyName, l.StageCode, l.Issued, l.Open, l.Overdue, l.Disputed, l.AckIssued, l.AckAcknowledged, l.AckRatePercent, l.Answered, l.AnswerDays);

    private CommsOpenItemData Open(CommsOpenRow o, bool canSend)
    {
        int? overdue = o.DueOn is { } d && d < Today && TouchpointStatuses.IsWithResident(o.StatusCode) ? Today.DayNumber - d.DayNumber : null;
        return new CommsOpenItemData(o.TouchpointId, o.PropertyId, o.PropertyName, o.AccountCode, o.UnitCode, o.TemplateCode, o.KindCode, o.CategoryCode, o.StatusCode, o.TitleText,
            o.IssuedOn, o.DueOn, Math.Max(0, Today.DayNumber - o.IssuedOn.DayNumber), overdue, canSend);
    }

    private static CommsBroadcastData Send(BroadcastRow b, long userKey, bool canSend) => new(b.BroadcastId, b.PropertyId, b.PropertyName, b.TemplateCode,
        TouchpointCatalog.Find(b.TemplateCode)?.Title ?? b.TemplateCode, b.AudienceKind, b.AudienceCode, b.AudienceSize, b.StatusCode, b.RequestedByName, b.RequestedAtUtc, b.OnDate, b.SentCount,
        canSend && b.StatusCode == BroadcastStatuses.Pending && ResidentCommsRules.MayDecide(b.RequestedByKey, userKey));

    /// <summary>The residents a request would reach, with each one's lease phase worked out from their dates (the phase is never stored).</summary>
    private async Task<(TouchpointTemplate Template, AudiencePlan Plan)> Resolve(UserRecord user, Guid propertyId, string templateCode, string audienceKind, string? audienceCode, CancellationToken ct)
    {
        var template = ResidentCommsRules.FindSendable(templateCode) ?? throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["templateCode"] = ["Pick one of the templates you may send."] });
        var residents = await store.ResidentsAsync(user.Id, Now, Today, propertyId, ct) ?? throw ApiException.NotFound();
        var members = residents.Select(r =>
        {
            var offsets = LivingStageRules.FromDates(Today, r.LeaseStart, r.LeaseEnd, r.MoveIn, r.Milestones);
            return new AudienceMember(r.ProfileKey, r.AccountCode, r.UnitCode, r.BuildingCode, LivingStageRules.Resolve(offsets));
        }).ToList();
        return (template, ResidentCommsRules.Plan(members, audienceKind, audienceCode, template));
    }

    private void Check(CommsSendRequest request)
    {
        var problems = ResidentCommsRules.Problems(request.TemplateCode, request.AudienceKind, request.AudienceCode, request.OnDate, Today);
        if (problems.Count > 0) throw Bad(problems);
    }

    public async Task<CommsSendResult> PreviewAsync(UserRecord user, CommsSendRequest request, CancellationToken ct)
    {
        Check(request);
        var (_, plan) = await Resolve(user, request.PropertyId, request.TemplateCode!, request.AudienceKind!, request.AudienceCode, ct);
        return new CommsSendResult(plan.NeedsApproval ? "WOULD_WAIT" : "WOULD_SEND", plan.Receivers.Count, plan.NotInPhase, plan.NeedsApproval, ResidentCommsParameters.BroadcastApprovalThreshold, null, 0);
    }

    public async Task<CommsSendResult> SendAsync(UserRecord user, CommsSendRequest request, CancellationToken ct)
    {
        Check(request);
        var (template, plan) = await Resolve(user, request.PropertyId, request.TemplateCode!, request.AudienceKind!, request.AudienceCode, ct);
        if (plan.Receivers.Count == 0) throw ApiException.Conflict("Nobody in that audience is in a lease phase this template applies to.");
        var code = request.AudienceCode?.Trim().ToUpperInvariant();
        var onDate = ResidentCommsRules.TakesDate(template) ? request.OnDate : null;

        if (plan.NeedsApproval)
        {
            var pending = await store.CreateBroadcastAsync(user.Id, Now, request.PropertyId, template.Code, request.AudienceKind!, code, onDate, plan.Receivers.Count, BroadcastStatuses.Pending, null, ct)
                ?? throw ApiException.NotFound();
            await audit.WriteAsync(user.ExternalSubject, "RESIDENT_COMMS_REQUESTED", "RESIDENT_BROADCAST", pending, AuditOutcome.Success,
                new { template = template.Code, audience = request.AudienceKind, size = plan.Receivers.Count }, ct);
            return new CommsSendResult(BroadcastStatuses.Pending, plan.Receivers.Count, plan.NotInPhase, true, ResidentCommsParameters.BroadcastApprovalThreshold, pending, 0);
        }

        var sent = await Deliver(user, template, onDate, plan, ct);
        var id = await store.CreateBroadcastAsync(user.Id, Now, request.PropertyId, template.Code, request.AudienceKind!, code, onDate, plan.Receivers.Count, BroadcastStatuses.Sent, sent, ct);
        await audit.WriteAsync(user.ExternalSubject, "RESIDENT_COMMS_SENT", "RESIDENT_BROADCAST", id, AuditOutcome.Success, new { template = template.Code, audience = request.AudienceKind, size = plan.Receivers.Count, sent }, ct);
        return new CommsSendResult(BroadcastStatuses.Sent, plan.Receivers.Count, plan.NotInPhase, false, ResidentCommsParameters.BroadcastApprovalThreshold, id, sent);
    }

    private async Task<int> Deliver(UserRecord user, TouchpointTemplate template, DateOnly? onDate, AudiencePlan plan, CancellationToken ct)
    {
        var ack = template.AckCode is null ? null : AckCatalog.Latest(template.AckCode);
        var request = new DeliveryRequest(template.Code, template.Kind, template.Category, template.Title, ResidentCommsRules.Body(template, onDate), ack?.Code, ack?.Version, ResidentCommsRules.DueDays(template));
        return await store.DeliverAsync(user.Id, Now, Today, request, plan.Receivers.Select(r => (r.ProfileKey, r.Stage)).ToList(), ct);
    }

    public async Task<CommsSendResult> DecideAsync(UserRecord user, Guid broadcastId, string? decision, CancellationToken ct)
    {
        var d = decision?.Trim().ToUpperInvariant();
        if (d is not ("APPROVE" or "REJECT")) throw Bad(new Dictionary<string, string> { ["decision"] = "Use APPROVE or REJECT." });
        var b = await store.BroadcastAsync(user.Id, Now, broadcastId, ct) ?? throw ApiException.NotFound();
        if (b.StatusCode != BroadcastStatuses.Pending) throw ApiException.Conflict("That send has already been decided.");
        if (!ResidentCommsRules.MayDecide(b.RequestedByKey, user.Id)) throw ApiException.Forbidden("A send is decided by someone other than the person who asked for it.");

        if (d == "REJECT")
        {
            if (!await store.DecideBroadcastAsync(user.Id, Now, broadcastId, BroadcastStatuses.Rejected, ct)) throw ApiException.Conflict("That send has already been decided.");
            await audit.WriteAsync(user.ExternalSubject, "RESIDENT_COMMS_REJECTED", "RESIDENT_BROADCAST", broadcastId, AuditOutcome.Success, new { template = b.TemplateCode }, ct);
            return new CommsSendResult(BroadcastStatuses.Rejected, b.AudienceSize, 0, false, ResidentCommsParameters.BroadcastApprovalThreshold, broadcastId, 0);
        }

        // Claim first, so two approvers cannot both deliver; then work the audience out again, because people may have moved phase or moved out since it was asked for.
        if (!await store.DecideBroadcastAsync(user.Id, Now, broadcastId, BroadcastStatuses.Approved, ct)) throw ApiException.Conflict("That send has already been decided.");
        var (template, plan) = await Resolve(user, b.PropertyId, b.TemplateCode, b.AudienceKind, b.AudienceCode, ct);
        var sent = await Deliver(user, template, b.OnDate, plan, ct);
        await store.SetSentCountAsync(broadcastId, sent, ct);
        await audit.WriteAsync(user.ExternalSubject, "RESIDENT_COMMS_APPROVED", "RESIDENT_BROADCAST", broadcastId, AuditOutcome.Success, new { template = template.Code, size = plan.Receivers.Count, sent }, ct);
        return new CommsSendResult(BroadcastStatuses.Approved, plan.Receivers.Count, plan.NotInPhase, false, ResidentCommsParameters.BroadcastApprovalThreshold, broadcastId, sent);
    }

    public async Task WithdrawAsync(UserRecord user, Guid touchpointId, CancellationToken ct)
    {
        var result = await store.WithdrawAsync(user.Id, Now, touchpointId, ct);
        if (result == WithdrawResult.NotFound) throw ApiException.NotFound();
        if (result == WithdrawResult.NotOpen) throw ApiException.Conflict("That item is already finished and cannot be withdrawn.");
        await audit.WriteAsync(user.ExternalSubject, "RESIDENT_COMMS_WITHDRAWN", "LIVING_TOUCHPOINT", touchpointId, AuditOutcome.Success, null, ct);
    }
}
