using System.Security.Cryptography;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IMoveInService
{
    Task<ReadinessData> ReadinessAsync(UserRecord user, CancellationToken ct);
    Task<ReadinessData> ActAsync(UserRecord user, string itemCode, ReadinessActRequest request, CancellationToken ct);
    Task<ArrivalData> ArrivalAsync(UserRecord user, CancellationToken ct);
    Task<ArrivalData> BookAsync(UserRecord user, ArrivalBookRequest request, CancellationToken ct);
    Task<ArrivalData> CancelBookingAsync(UserRecord user, CancellationToken ct);
    Task<InspectionData> InspectionAsync(UserRecord user, CancellationToken ct);
    Task<InspectionData> SaveInspectionAsync(UserRecord user, string areaCode, InspectionSaveRequest request, CancellationToken ct);
    Task<InspectionData> SubmitInspectionAsync(UserRecord user, CancellationToken ct);
}

/// <summary>
/// Pre-arrival and move-in for the signed-in resident (plan CL8). The store resolves "me" from the token, so no resident id is accepted. The rules are pure (<see cref="ReadinessRules"/>,
/// <see cref="InspectionCatalog"/>, <see cref="ArrivalRules"/>); this service reads, applies one rule, writes, and audits with codes only (never a reference code or a note).
/// Documents and signatures are a hand-off to a simulated portal and nothing here moves money or signs anything.
/// </summary>
public sealed class MoveInService(IMoveInStore store, ILivingStore living, IClock clock, IAuditLog audit) : IMoveInService
{
    public const string PortalNote = "The documents portal here is a stand-in for the property management system. Nothing is signed or paid in this demonstration, and the receipt code means nothing outside it.";
    public const string PassNote = "Show this code at the front desk when you arrive. It is a demonstration code, not a key.";
    public const string InspectionNote = "Photos are samples picked from a short list in this demonstration. Nothing you pick is uploaded.";

    // ---- Readiness ----------------------------------------------------------------------------------------------

    public async Task<ReadinessData> ReadinessAsync(UserRecord user, CancellationToken ct) => BuildReadiness(await store.ChecklistAsync(user.Id, ct));

    public async Task<ReadinessData> ActAsync(UserRecord user, string itemCode, ReadinessActRequest request, CancellationToken ct)
    {
        var item = ReadinessRules.Find(itemCode) ?? throw ApiException.NotFound();
        var action = (request.Action ?? "").Trim().ToUpperInvariant();
        if (!ReadinessActions.All.Contains(action)) throw Bad("action", "Use START, COMPLETE, REFERENCE or RESET.");
        var rows = await store.ChecklistAsync(user.Id, ct);
        var row = rows.FirstOrDefault(r => r.ItemCode == item.Code);
        var status = row?.StatusCode ?? ReadinessStatuses.NotStarted;
        var step = ReadinessRules.Apply(item, status, action, request.ReferenceCode, ArrivalRules.Receipt(RandomNumberGenerator.GetBytes(8)));
        if (!step.Ok) throw action == ReadinessActions.Reference && status != ReadinessStatuses.Verified ? Bad("referenceCode", step.Reason!) : ApiException.Conflict(step.Reason!);
        var newStatus = step.Status == ReadinessStatuses.NotStarted ? null : step.Status;
        if (!await store.SetChecklistAsync(user.Id, item.Code, status, newStatus, step.Reference, ct)) throw ApiException.Conflict("This item changed. Reload and try again.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_READINESS_" + action, "LIVING", null, AuditOutcome.Success, new { item = item.Code, to = step.Status }, ct);

        var after = await store.ChecklistAsync(user.Id, ct);
        var ready = ReadinessRules.Progress(ByItem(after)).Ready;
        await store.SetMilestoneAsync(user.Id, "READINESS_COMPLETE", ready, clock.Today, ct);
        return BuildReadiness(after);
    }

    private static Dictionary<string, string> ByItem(IReadOnlyList<ChecklistRow> rows) => rows.ToDictionary(r => r.ItemCode, r => r.StatusCode);

    private static ReadinessData BuildReadiness(IReadOnlyList<ChecklistRow> rows)
    {
        var by = rows.ToDictionary(r => r.ItemCode);
        var p = ReadinessRules.Progress(ByItem(rows));
        var groups = ReadinessRules.Groups.Select(g => new ReadinessGroupData(g.Code, g.Label,
            ReadinessRules.Items.Where(i => i.Group == g.Code).Select(i =>
            {
                var status = by.TryGetValue(i.Code, out var r) ? r.StatusCode : ReadinessStatuses.NotStarted;
                return new ReadinessItemData(i.Code, i.Group, i.Kind, i.Label, i.Why, i.Required, status, r?.ReferenceCode, ReadinessRules.Allowed(i, status));
            }).ToList())).ToList();
        return new ReadinessData(new ReadinessProgressData(p.Done, p.Total, p.Percent, p.Ready), groups, PortalNote);
    }

    // ---- Arrival ------------------------------------------------------------------------------------------------

    public async Task<ArrivalData> ArrivalAsync(UserRecord user, CancellationToken ct) => await BuildArrival(user, ct);

    public async Task<ArrivalData> BookAsync(UserRecord user, ArrivalBookRequest request, CancellationToken ct)
    {
        var read = await store.ArrivalAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        var slot = read.Slots.FirstOrDefault(s => s.Id == request.SlotId) ?? throw ApiException.NotFound("That arrival slot is not available.");
        if (slot.Date < clock.Today) throw ApiException.Conflict("That arrival slot has passed.");
        var outcome = await store.BookAsync(user.Id, slot.Id, ArrivalRules.PassCode(RandomNumberGenerator.GetBytes(8)), ct);
        if (outcome == BookOutcome.NoSuchSlot) throw ApiException.NotFound("That arrival slot is not available.");
        if (outcome == BookOutcome.Full) throw ApiException.Conflict("That arrival slot is full. Pick another.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_ARRIVAL_BOOK", "LIVING", null, AuditOutcome.Success, new { date = slot.Date, startMinute = slot.StartMinute }, ct);
        return await BuildArrival(user, ct);
    }

    public async Task<ArrivalData> CancelBookingAsync(UserRecord user, CancellationToken ct)
    {
        if (await store.CancelBookingAsync(user.Id, ct)) await audit.WriteAsync(user.ExternalSubject, "LIVING_ARRIVAL_CANCEL", "LIVING", null, AuditOutcome.Success, new { }, ct);
        return await BuildArrival(user, ct);
    }

    private async Task<ArrivalData> BuildArrival(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var self = await living.SelfAsync(user.Id, today, ct) ?? throw NotResident();
        var read = await store.ArrivalAsync(user.Id, today, ct) ?? throw NotResident();
        var slots = read.Slots.Where(s => s.Date >= today || s.Mine)
            .Select(s => new ArrivalSlotData(s.Id, s.Date, s.StartMinute, s.StartMinute + MoveInParameters.LoadingMinutes * 2, s.Capacity, ArrivalRules.Remaining(s.Capacity, s.Booked), s.Mine, s.Booked >= s.Capacity && !s.Mine))
            .ToList();
        var b = read.Booking;
        var booking = b is null ? null : new ArrivalBookingData(b.SlotId, b.Date, b.StartMinute, b.StartMinute + MoveInParameters.LoadingMinutes * 2, b.PassCode, b.StartMinute + MoveInParameters.LoadingMinutes);
        return new ArrivalData(self.MoveIn, Math.Max(0, self.MoveIn.DayNumber - today.DayNumber), today, MoveInParameters.LoadingMinutes, booking, slots, PassNote);
    }

    // ---- Inspection ---------------------------------------------------------------------------------------------

    public async Task<InspectionData> InspectionAsync(UserRecord user, CancellationToken ct) => BuildInspection(await store.InspectionAsync(user.Id, ct) ?? throw NotResident());

    public async Task<InspectionData> SaveInspectionAsync(UserRecord user, string areaCode, InspectionSaveRequest request, CancellationToken ct)
    {
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        var photo = string.IsNullOrWhiteSpace(request.PhotoCode) ? null : request.PhotoCode.Trim();
        var condition = (request.Condition ?? "").Trim().ToUpperInvariant();
        if (!InspectionCatalog.KnownArea(areaCode)) throw ApiException.NotFound();
        if (InspectionCatalog.Check(areaCode, condition, note, photo) is { } problem) throw Bad(problem.Field, problem.Message);
        // An area that is fine carries no note or photo: the answer is just "fine".
        if (condition == InspectionCatalog.Ok) { note = null; photo = null; }
        if (!await store.SaveInspectionAsync(user.Id, areaCode, condition, note, photo, ct))
        {
            if (await store.InspectionAsync(user.Id, ct) is null) throw NotResident();
            throw ApiException.Conflict("This inspection was already submitted.");
        }
        await audit.WriteAsync(user.ExternalSubject, "LIVING_INSPECTION_SAVE", "LIVING", null, AuditOutcome.Success, new { area = areaCode, condition }, ct);
        return BuildInspection(await store.InspectionAsync(user.Id, ct) ?? throw NotResident());
    }

    public async Task<InspectionData> SubmitInspectionAsync(UserRecord user, CancellationToken ct)
    {
        var read = await store.InspectionAsync(user.Id, ct) ?? throw NotResident();
        if (read.Submitted) throw ApiException.Conflict("This inspection was already submitted.");
        if (!InspectionCatalog.Complete(read.Rows.Select(r => r.AreaCode))) throw Bad("areas", "Answer every area before you submit.");
        await store.SetMilestoneAsync(user.Id, "INSPECTION_SUBMITTED", true, clock.Today, ct);
        await audit.WriteAsync(user.ExternalSubject, "LIVING_INSPECTION_SUBMIT", "LIVING", null, AuditOutcome.Success, new { defects = read.Rows.Count(r => r.ConditionCode == InspectionCatalog.Defect) }, ct);
        return BuildInspection(await store.InspectionAsync(user.Id, ct) ?? throw NotResident());
    }

    private static InspectionData BuildInspection(InspectionRead read)
    {
        var by = read.Rows.ToDictionary(r => r.AreaCode);
        var areas = InspectionCatalog.Areas.Select(a => by.TryGetValue(a.Code, out var r)
            ? new InspectionAreaData(a.Code, a.Label, r.ConditionCode, r.NoteText, r.PhotoCode)
            : new InspectionAreaData(a.Code, a.Label, null, null, null)).ToList();
        var answered = areas.Count(a => a.Condition is not null);
        return new InspectionData(areas, InspectionCatalog.SamplePhotos.Select(p => new InspectionPhotoData(p.Code, p.Label)).ToList(), answered, areas.Count,
            areas.Count(a => a.Condition == InspectionCatalog.Defect), read.Submitted, !read.Submitted && answered == areas.Count, InspectionNote);
    }

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static ApiException NotResident() => ApiException.Forbidden("This account is not a Campus Living resident.");
}
