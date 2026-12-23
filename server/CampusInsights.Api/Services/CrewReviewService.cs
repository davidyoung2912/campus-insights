using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ICrewReviewReader
{
    Task<CrewReviewQueueData> QueueAsync(UserRecord user, CancellationToken ct);
}

public interface ICrewReviewService : ICrewReviewReader
{
    Task<CrewReviewQueueData> DecideAsync(UserRecord user, Guid jobId, CrewReviewDecisionRequest request, CancellationToken ct);
}

/// <summary>
/// CRW4. The property's side of a Campus Crew job: a queue in Facilities of the visits vendors have handed over, and a decision on each (accept, rework or reject, with a fixed reason). Reading needs
/// OPERATIONS.READ and deciding also TURNS.WORK, both enforced at the route; the properties a person sees are applied in SQL through the property scope, so a job at a property the person cannot
/// see is not found. A decision is checked here against what the person was shown, repeated in SQL against the visit's state and the rework limit, audited with codes only and answered with the
/// refreshed queue. The work order fact is never changed. No worker, resident or contact is shown.
/// </summary>
public sealed class CrewReviewService(ICrewReviewStore store, IAccessService access, IAuditLog audit, IClock clock) : ICrewReviewService
{
    private const string Note = "Vendors hand a job over with its checklist, hours and sample pictures. Accepting closes the review, sending it back puts the visit back on site for the vendor, and rejecting closes it with a reason. None of these changes the work order itself.";

    public async Task<CrewReviewQueueData> QueueAsync(UserRecord user, CancellationToken ct) => await BuildAsync(user, ct);

    public async Task<CrewReviewQueueData> DecideAsync(UserRecord user, Guid jobId, CrewReviewDecisionRequest request, CancellationToken ct)
    {
        var errors = CrewReviewRules.Check(request.Decision, request.ReasonCode);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var row = await store.OneAsync(user.Id, clock.UtcNow, jobId, ct) ?? throw ApiException.NotFound();
        var state = CrewReviewRules.State(row.VisitStatusCode, row.LastDecision, row.CompletedAtUtc, row.LastReviewedAtUtc);
        var block = CrewReviewRules.DecideBlock(state, request.Decision!, row.ReworkRounds);
        if (block is not null) throw ApiException.Conflict(block);
        if (!await store.DecideAsync(user.Id, clock.UtcNow, jobId, request.Decision!, request.ReasonCode, CrewReviewRules.MaxReworkRounds, ct))
            throw ApiException.Conflict("This job has already changed. Reload and check its state.");
        await audit.WriteAsync(user.ExternalSubject, "CREW_JOB_REVIEWED", "CrewJob", jobId, AuditOutcome.Success, new { decision = request.Decision, reason = request.ReasonCode }, ct);
        return await BuildAsync(user, ct);
    }

    private async Task<CrewReviewQueueData> BuildAsync(UserRecord user, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var canWork = (await access.PermissionsAsync(ct)).Contains(PermissionCodes.TurnsWork);
        var rows = await store.QueueAsync(user.Id, now, ct);
        var items = rows.Jobs.Select(r => Item(r, rows.Pictures.GetValueOrDefault(r.JobId) ?? [], now, canWork)).ToList();
        return new CrewReviewQueueData(
            items.Where(i => i.State == CrewReviewRules.Awaiting).OrderByDescending(i => i.DaysWaiting).ThenBy(i => i.WorkOrderCode).ToList(),
            items.Where(i => i.State == CrewReviewRules.WithVendor).OrderBy(i => i.WorkOrderCode).ToList(),
            items.Where(i => i.State == CrewReviewRules.Closed).OrderByDescending(i => i.LastReviewedAtUtc).Take(CrewReviewRules.RecentLimit).ToList(),
            canWork,
            CrewReviewRules.ReworkReasons.Select(c => new CrewReviewReasonData(c, CrewReviewRules.ReasonTitle(c))).ToList(),
            CrewReviewRules.RejectReasons.Select(c => new CrewReviewReasonData(c, CrewReviewRules.ReasonTitle(c))).ToList(),
            CrewReviewRules.MaxReworkRounds, CrewReviewRules.LateAfterDays, Note);
    }

    private static CrewReviewItemData Item(CrewReviewRow r, IReadOnlyList<string> pictures, DateTime now, bool canWork)
    {
        var state = CrewReviewRules.State(r.VisitStatusCode, r.LastDecision, r.CompletedAtUtc, r.LastReviewedAtUtc);
        var days = state == CrewReviewRules.Awaiting && r.CompletedAtUtc is { } done ? CrewReviewRules.DaysWaiting(done, now) : 0;
        string? block = !canWork ? "You can read the review queue but not decide it." : state == CrewReviewRules.Awaiting ? null : "This job is not waiting for review.";
        return new CrewReviewItemData(
            r.JobId, r.WorkOrderCode, r.PropertyId, r.PropertyName, r.UnitCode, Title(r.CategoryCode), r.Summary, r.CompanyName,
            state, CrewReviewRules.StateLabel(state, r.LastDecision), Utc(r.CompletedAtUtc), days, CrewReviewRules.IsLate(days),
            r.ChecklistDone, CrewFieldRules.ChecklistItems.Count, r.LabourHours, r.MaterialLines, pictures,
            r.ReworkRounds, r.LastDecision, r.LastReasonCode, r.LastReasonCode is null ? null : CrewReviewRules.ReasonTitle(r.LastReasonCode), Utc(r.LastReviewedAtUtc),
            block is null, block);
    }

    private static DateTime? Utc(DateTime? t) => t is null ? null : DateTime.SpecifyKind(t.Value, DateTimeKind.Utc);

    private static string Title(string code)
    {
        var t = VendorRules.CategoryTitle(code);
        if (!string.Equals(t, code, StringComparison.Ordinal)) return t;
        var words = code.Replace('_', ' ').ToLowerInvariant();
        return words.Length == 0 ? code : char.ToUpperInvariant(words[0]) + words[1..];
    }
}
