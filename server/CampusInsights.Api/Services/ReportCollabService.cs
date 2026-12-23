using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IMeetingPackReader
{
    Task<MeetingPackListData> PacksAsync(UserRecord user, CancellationToken ct);
}

public interface IReportRecipientReader
{
    Task<RecipientListData> RecipientsAsync(UserRecord user, bool isAdmin, Guid reportId, CancellationToken ct);
    Task<DeliveryListData> DeliveriesAsync(UserRecord user, Guid reportId, CancellationToken ct);
}

public interface IReportCollabService : IMeetingPackReader, IReportRecipientReader
{
    Task<RecipientListData> PendingAsync(UserRecord user, CancellationToken ct);
    Task<PersonListData> CandidatesAsync(UserRecord user, CancellationToken ct);
    Task<RecipientListData> AddRecipientAsync(UserRecord user, Guid reportId, RecipientAddRequest request, CancellationToken ct);
    Task<RecipientListData> ApproveRecipientAsync(UserRecord user, Guid recipientId, CancellationToken ct);
    Task RemoveRecipientAsync(UserRecord user, bool isAdmin, Guid recipientId, CancellationToken ct);

    Task<MeetingPackListData> CreatePackAsync(UserRecord user, MeetingPackRequest request, CancellationToken ct);
    Task<MeetingPackListData> UpdatePackAsync(UserRecord user, Guid packId, MeetingPackRequest request, CancellationToken ct);
    Task<MeetingPackListData> RecordHeldAsync(UserRecord user, Guid packId, MeetingHeldRequest request, CancellationToken ct);
    Task<MeetingPackListData> SetCoveredAsync(UserRecord user, Guid packId, AgendaCoveredRequest request, CancellationToken ct);
}

/// <summary>
/// Report recipients, delivery records and meeting packs (REP-004, REP-007). A recipient is named by the report's owner and approved by an access administrator who is neither of them; each
/// scheduled run then runs for the recipient under their own access. Every change is audited.
/// </summary>
public sealed class ReportCollabService(IReportCollabStore store, IAuditLog audit, IClock clock) : IReportCollabService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private DateOnly Today => clock.Today;

    private static RecipientData Map(RecipientRow r, UserRecord viewer, bool isAdmin) => new(r.RecipientId, r.ReportId, r.ReportName, r.RecipientUserId, r.RecipientName, r.StatusCode, r.RequestedByName, r.RequestedAtUtc,
        r.ApprovedByName, r.ApprovedAtUtc, isAdmin && r.StatusCode == "REQUESTED" && ReportCollaboration.MayApproveRecipient(viewer.Id, r.RequesterKey, r.RecipientKey));

    public async Task<RecipientListData> RecipientsAsync(UserRecord user, bool isAdmin, Guid reportId, CancellationToken ct) =>
        new((await store.RecipientsAsync(user.Id, isAdmin, reportId, ct) ?? throw ApiException.NotFound()).Select(r => Map(r, user, isAdmin)).ToList());

    public async Task<PersonListData> CandidatesAsync(UserRecord user, CancellationToken ct) =>
        new((await store.CandidatesAsync(user.Id, ct)).Select(p => new PersonData(p.UserId, p.DisplayName)).ToList());

    public async Task<RecipientListData> PendingAsync(UserRecord user, CancellationToken ct) =>
        new((await store.PendingRecipientsAsync(ct)).Select(r => Map(r, user, true)).ToList());

    public async Task<RecipientListData> AddRecipientAsync(UserRecord user, Guid reportId, RecipientAddRequest request, CancellationToken ct)
    {
        if (request.RecipientUserId is null) throw Bad("recipientUserId", "Choose who should receive the report.");
        var (result, id) = await store.AddRecipientAsync(user.Id, clock.UtcNow, reportId, request.RecipientUserId.Value, ct);
        switch (result)
        {
            case CollabResult.NotFound: throw ApiException.NotFound();
            case CollabResult.InvalidRecipient: throw Bad("recipientUserId", "Choose an active colleague in the employee domain other than yourself.");
            case CollabResult.Conflict: throw ApiException.Conflict("That person is already a recipient or is waiting for approval.");
            case CollabResult.Limit: throw ApiException.Conflict($"A report can have at most {ReportCollaboration.MaxRecipients} recipients.");
        }
        await audit.WriteAsync(user.ExternalSubject, "REPORT_RECIPIENT_REQUESTED", "REPORT_RECIPIENT", id, AuditOutcome.Success, null, ct);
        return await RecipientsAsync(user, false, reportId, ct);
    }

    public async Task<RecipientListData> ApproveRecipientAsync(UserRecord user, Guid recipientId, CancellationToken ct)
    {
        var result = await store.ApproveRecipientAsync(user.Id, clock.UtcNow, recipientId, ct);
        switch (result)
        {
            case CollabResult.NotFound: throw ApiException.NotFound();
            case CollabResult.Conflict: throw ApiException.Conflict("That recipient has already been decided.");
            case CollabResult.SelfDecision: throw ApiException.Forbidden("You cannot approve a recipient you asked for or who would receive the report.");
        }
        await audit.WriteAsync(user.ExternalSubject, "REPORT_RECIPIENT_APPROVED", "REPORT_RECIPIENT", recipientId, AuditOutcome.Success, null, ct);
        return await PendingAsync(user, ct);
    }

    public async Task RemoveRecipientAsync(UserRecord user, bool isAdmin, Guid recipientId, CancellationToken ct)
    {
        if (await store.RemoveRecipientAsync(user.Id, isAdmin, recipientId, ct) != CollabResult.Ok) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "REPORT_RECIPIENT_REMOVED", "REPORT_RECIPIENT", recipientId, AuditOutcome.Success, null, ct);
    }

    public async Task<DeliveryListData> DeliveriesAsync(UserRecord user, Guid reportId, CancellationToken ct) =>
        new((await store.DeliveriesAsync(user.Id, reportId, 100, ct) ?? throw ApiException.NotFound())
            .Select(d => new DeliveryData(d.RecipientName, d.ChannelCode, d.QueuedAtUtc, ReportCollaboration.DeliveryStatus(d.JobStatus), d.FailureCode)).ToList());

    // ---- meeting packs ----

    public async Task<MeetingPackListData> PacksAsync(UserRecord user, CancellationToken ct)
    {
        var (packs, items, held) = await store.PacksAsync(user.Id, ct);
        return new(packs.Select(p => new MeetingPackData(p.PackId, p.Title, p.CadenceCode, DateOnly.FromDateTime(p.NextMeetingDate), p.IsActive,
            items.Where(i => i.PackId == p.PackId).Select(i => new AgendaItemData(i.Position, i.Title, i.ViewRoute, i.ReportId, i.CoveredOn is { } day && DateOnly.FromDateTime(day) == Today)).ToList(),
            held.Where(h => h.PackId == p.PackId).Take(10).Select(h => new MeetingHeldData(DateOnly.FromDateTime(h.HeldOn), h.HeldByName, h.NotesText)).ToList(), p.IsOwner, p.CanRun)).ToList());
    }

    private PackSave Validate(MeetingPackRequest r)
    {
        var inputs = r.Items?.Select(i => new ReportCollaboration.AgendaInput(i.Title, i.ViewRoute, i.ReportId is not null)).ToList();
        var problems = ReportCollaboration.PackProblems(r.Title, r.CadenceCode?.Trim().ToUpperInvariant(), r.NextMeetingDate, inputs, Today);
        if (problems.Count > 0) throw ApiException.Invalid(errors: problems.ToDictionary(p => p.Key, p => new[] { p.Value }));
        return new PackSave(r.Title!.Trim(), r.CadenceCode!.Trim().ToUpperInvariant(), r.NextMeetingDate!.Value, r.IsActive, r.Items!.Select(i => (i.Title!.Trim(), i.ViewRoute, i.ReportId)).ToList());
    }

    public async Task<MeetingPackListData> CreatePackAsync(UserRecord user, MeetingPackRequest request, CancellationToken ct)
    {
        var (result, id) = await store.CreatePackAsync(user.Id, clock.UtcNow, Validate(request), ct);
        if (result == CollabResult.InvalidReport) throw Bad("items", "An agenda item names a report that is not yours.");
        await audit.WriteAsync(user.ExternalSubject, "MEETING_PACK_CREATED", "MEETING_PACK", id, AuditOutcome.Success, null, ct);
        return await PacksAsync(user, ct);
    }

    public async Task<MeetingPackListData> UpdatePackAsync(UserRecord user, Guid packId, MeetingPackRequest request, CancellationToken ct)
    {
        var result = await store.UpdatePackAsync(user.Id, packId, Validate(request), ct);
        if (result == CollabResult.NotFound) throw ApiException.NotFound();
        if (result == CollabResult.InvalidReport) throw Bad("items", "An agenda item names a report that is not yours.");
        await audit.WriteAsync(user.ExternalSubject, "MEETING_PACK_UPDATED", "MEETING_PACK", packId, AuditOutcome.Success, null, ct);
        return await PacksAsync(user, ct);
    }

    public async Task<MeetingPackListData> SetCoveredAsync(UserRecord user, Guid packId, AgendaCoveredRequest request, CancellationToken ct)
    {
        if (request.Positions is not { Count: <= 50 } positions) throw Bad("positions", "Give the agenda positions covered.");
        if (await store.SetCoveredAsync(user.Id, packId, positions, Today, ct) == CollabResult.NotFound) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "MEETING_AGENDA_COVERED", "MEETING_PACK", packId, AuditOutcome.Success, new { positions }, ct);
        return await PacksAsync(user, ct);
    }

    public async Task<MeetingPackListData> RecordHeldAsync(UserRecord user, Guid packId, MeetingHeldRequest request, CancellationToken ct)
    {
        if (request.HeldOn is not { } held) throw Bad("heldOn", "The date the meeting was held is required.");
        if (held > Today) throw Bad("heldOn", "A meeting cannot be recorded before it is held.");
        var notes = request.Notes?.Trim();
        if (notes is { Length: > ReportCollaboration.MaxNotesLength }) throw Bad("notes", $"Keep the notes to {ReportCollaboration.MaxNotesLength} characters.");
        var result = await store.RecordHeldAsync(user.Id, clock.UtcNow, packId, held, string.IsNullOrEmpty(notes) ? null : notes, ct);
        if (result == CollabResult.NotFound) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "MEETING_HELD", "MEETING_PACK", packId, AuditOutcome.Success, new { held }, ct);
        return await PacksAsync(user, ct);
    }
}
