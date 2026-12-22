using System.Globalization;
using System.Security.Cryptography;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Rules = CampusInsights.Api.Domain.FamilyDelegateRules;

namespace CampusInsights.Api.Services;

public interface IFamilyDelegateService
{
    Task<FamilyDelegateArrivalData> ArrivalAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilySupportTasksData> TasksAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilySupportTasksData> CompleteAsync(UserRecord user, Guid? relationshipId, Guid taskId, CancellationToken ct);
    Task<FamilyPickupsData> PickupsAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyStatusData> StatusAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyDelayViewData> DelayAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyDelayViewData> ReportDelayAsync(UserRecord user, Guid? relationshipId, ReportFamilyDelayRequest request, CancellationToken ct);
    Task<FamilyDelayViewData> WithdrawDelayAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyReceiptData> ReceiptAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyVerificationData> VerificationAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyVerificationData> StartVerificationAsync(UserRecord user, Guid? relationshipId, StartFamilyVerificationRequest request, CancellationToken ct);
    Task<FamilyVerificationData> ConfirmVerificationAsync(UserRecord user, Guid? relationshipId, ConfirmFamilyVerificationRequest request, CancellationToken ct);
    Task<FamilyContactNoticeData> NoticesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyContactNoticeData> SetNoticeAsync(UserRecord user, Guid? relationshipId, string category, FamilyContactChangeRequest request, CancellationToken ct);
    Task<FamilyResidentDelegateData> ResidentAsync(UserRecord user, CancellationToken ct);
    Task<FamilyResidentDelegateData> NamePickupAsync(UserRecord user, Guid relationshipId, NameFamilyPickupRequest request, CancellationToken ct);
    Task<FamilyResidentDelegateData> WithdrawPickupAsync(UserRecord user, Guid pickupId, CancellationToken ct);
    Task<DeskDelegatePickupsData> DeskPickupsAsync(UserRecord user, CancellationToken ct);
    Task<DeskDelegatePickupsData> ReleaseAsync(UserRecord user, ReleaseDelegatePickupRequest request, CancellationToken ct);
}

/// <summary>
/// FAM8. A delegate reads only through their own DELEGATE relationship in force, and anything private only under a grant active on this read, which is recorded for the resident. The
/// Contacts pages are also the emergency contact's. Changes are audited with codes only: no phone number, pickup code or internal key.
/// </summary>
public sealed class FamilyDelegateService(IFamilyDelegateStore store, IFamilySupporterStore shared, IAuditLog audit, IClock clock) : IFamilyDelegateService
{
    private const string NotShared = "The resident has not shared this with you.";
    private static readonly string[] DelegateOnly = [FamilySharingRules.Delegate];
    private static readonly string[] Contacts = [FamilySharingRules.Delegate, "EMERGENCY"];

    public async Task<FamilyDelegateArrivalData> ArrivalAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, DelegateOnly, ct);
        var notices = (await shared.NoticesAsync(x.PropertyKey, clock.UtcNow, ct)).Where(n => FamilyMoveInRules.ArrivalKinds.Contains(n.KindCode)).Select(Notice).ToList();
        var granted = Has(x, FamilySharingRules.MoveInLogistics);
        FamilyAppointmentData? appointment = null;
        FamilyArrivalPassData? pass = null;
        if (granted)
        {
            if (await shared.ProgressAsync(x.ResidentProfileKey, clock.Today, ct) is { BookedDate: { } d, BookedMinute: { } m })
            {
                appointment = new FamilyAppointmentData(d, m);
                pass = new FamilyArrivalPassData(Rules.PassReference(x.RelationshipId), user.DisplayName, x.PropertyName, d, m);
            }
            await LogAsync(x, FamilySharingRules.MoveInLogistics, ct);
        }
        return new FamilyDelegateArrivalData(x.PropertyName, notices, granted, appointment, pass,
            "Show the pass at the front desk if you are asked who you are with. It is not a key: it opens no door and gives no access to a room.");
    }

    public async Task<FamilySupportTasksData> TasksAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await TaskListAsync(await ContextAsync(user, relationshipId, DelegateOnly, ct), ct);

    public async Task<FamilySupportTasksData> CompleteAsync(UserRecord user, Guid? relationshipId, Guid taskId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, DelegateOnly, ct);
        if (!Has(x, FamilySharingRules.MoveInTasks)) throw ApiException.Forbidden(NotShared);
        if (!await shared.CompleteAsync(x.RelationshipKey, taskId, clock.UtcNow, ct)) throw ApiException.Conflict("This task has already changed. Reload and check it.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_TASK_DONE", "FamilyShareTask", taskId, AuditOutcome.Success, null, ct);
        return await TaskListAsync(x, ct);
    }

    private async Task<FamilySupportTasksData> TaskListAsync(DelegateContext x, CancellationToken ct)
    {
        if (!Has(x, FamilySharingRules.MoveInTasks)) return new FamilySupportTasksData(false, [], NotShared);
        var today = clock.Today;
        var tasks = (await shared.TasksAsync(x.RelationshipKey, ct)).Select(t =>
        {
            var choice = FamilySupporterRules.FindTask(t.TaskCode);
            var due = DateOnly.FromDateTime(t.DueDate);
            return new FamilySupportTaskData(t.PublicId, t.TaskCode, choice?.Title ?? t.TaskCode, choice?.Instruction ?? "", due,
                FamilyTaskRules.TaskState(t.StatusCode, due, today), t.AcknowledgedAtUtc is not null, t.CompletedAtUtc);
        }).ToList();
        await LogAsync(x, FamilySharingRules.MoveInTasks, ct);
        return new FamilySupportTasksData(true, tasks, "The resident gave you these. Marking one done tells them, and changes no lease, key, payment or inspection.");
    }

    public async Task<FamilyPickupsData> PickupsAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, DelegateOnly, ct);
        if (!Has(x, FamilySharingRules.MoveInPickup)) return new FamilyPickupsData(false, [], NotShared);
        var now = clock.UtcNow;
        var pickups = (await store.PickupsAsync(x.RelationshipKey, ct)).Select(p =>
        {
            var state = Rules.PickupState(p.StatusCode, p.ExpiresAtUtc, now);
            return new FamilyPickupData(p.PublicId, Rules.ItemLabel(p.ItemCode), state == Rules.PickupOpen ? p.TaskCode : null, state, p.ExpiresAtUtc, p.ReleasedAtUtc);
        }).ToList();
        await LogAsync(x, FamilySharingRules.MoveInPickup, ct);
        return new FamilyPickupsData(true, pickups,
            "Give the code to the front desk and bring photo identification. A staff member hands the item over and records it. The code opens no door and cannot be used twice.");
    }

    public async Task<FamilyStatusData> StatusAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, DelegateOnly, ct);
        var stamps = await store.StampsAsync(x.ResidentProfileKey, ct);
        var progress = await shared.ProgressAsync(x.ResidentProfileKey, clock.Today, ct);
        var fields = new List<FamilyStatusFieldData>();

        async Task Add(string topic, string code, string label, Func<Task<(string Value, DateTime? Updated)>> read)
        {
            if (!Has(x, topic)) { fields.Add(new FamilyStatusFieldData(code, label, false, "Not shared", null)); return; }
            var (value, updated) = await read();
            fields.Add(new FamilyStatusFieldData(code, label, true, value, updated));
            await LogAsync(x, topic, ct);
        }

        await Add(FamilySharingRules.MoveInLogistics, "APPOINTMENT", "Arrival time", () => Task.FromResult((
            progress is { BookedDate: { } d, BookedMinute: { } m } ? $"{d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)} at {m / 60:00}:{m % 60:00}" : "Not booked yet",
            stamps.BookedAtUtc)));
        await Add(FamilySharingRules.MoveInStatus, "CHECKLIST", "Move-in checklist", () => Task.FromResult((
            FamilySupporterRules.Progress(progress.BookedDate is not null, progress.Checklist)[1].State, stamps.ChecklistUpdatedUtc)));
        await Add(FamilySharingRules.MoveInTasks, "TASKS", "Your tasks", async () =>
        {
            var tasks = await shared.TasksAsync(x.RelationshipKey, ct);
            var open = tasks.Count(t => t.StatusCode == FamilySupporterRules.Open);
            return ($"{open} waiting, {tasks.Count - open} done", tasks.Max(t => t.CompletedAtUtc ?? t.AcknowledgedAtUtc));
        });
        await Add(FamilySharingRules.MoveInPickup, "PICKUP", "Pickups", async () =>
        {
            var pickups = await store.PickupsAsync(x.RelationshipKey, ct);
            var waiting = pickups.Count(p => Rules.PickupState(p.StatusCode, p.ExpiresAtUtc, clock.UtcNow) == Rules.PickupOpen);
            return ($"{waiting} waiting", pickups.Max(p => p.ReleasedAtUtc));
        });
        return new FamilyStatusData(fields, "Only what the resident chose is shown. A time is when that fact last changed, where one is kept.");
    }

    public async Task<FamilyDelayViewData> DelayAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await DelayViewAsync(await ContextAsync(user, relationshipId, DelegateOnly, ct), ct);

    public async Task<FamilyDelayViewData> ReportDelayAsync(UserRecord user, Guid? relationshipId, ReportFamilyDelayRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, DelegateOnly, ct);
        if (!Has(x, FamilySharingRules.MoveInLogistics)) throw ApiException.Forbidden(NotShared);
        var errors = Rules.CheckDelay(request.ReasonCode, request.ExpectedDate, request.ExpectedMinute, clock.Today);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        await store.ReportDelayAsync(x.RelationshipKey, request.ReasonCode!, request.ExpectedDate!.Value, request.ExpectedMinute!.Value, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_DELAY_REPORTED", "FamilyArrivalDelay", null, AuditOutcome.Success, new { reason = request.ReasonCode }, ct);
        return await DelayViewAsync(x, ct);
    }

    public async Task<FamilyDelayViewData> WithdrawDelayAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, DelegateOnly, ct);
        if (!await store.WithdrawDelayAsync(x.RelationshipKey, clock.UtcNow, ct)) throw ApiException.Conflict("There is no delay report to take back.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_DELAY_WITHDRAWN", "FamilyArrivalDelay", null, AuditOutcome.Success, null, ct);
        return await DelayViewAsync(x, ct);
    }

    private async Task<FamilyDelayViewData> DelayViewAsync(DelegateContext x, CancellationToken ct)
    {
        var granted = Has(x, FamilySharingRules.MoveInLogistics);
        var row = granted ? await store.DelayAsync(x.RelationshipKey, ct) : null;
        return new FamilyDelayViewData(granted, Rules.DelayReasons.Select(r => new FamilyDelayReasonData(r.Code, r.Label)).ToList(),
            row is null ? null : new FamilyDelayData(Rules.ReasonLabel(row.ReasonCode), DateOnly.FromDateTime(row.ExpectedDate), row.ExpectedMinute, row.CreatedAtUtc),
            clock.Today, Rules.MaxDelayDays,
            granted
                ? "The resident sees this on their Family access page. It changes no booking: if you need another time, the resident has to move it."
                : NotShared);
    }

    public async Task<FamilyReceiptData> ReceiptAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, DelegateOnly, ct);
        var tasks = (await shared.TasksAsync(x.RelationshipKey, ct)).Where(t => t.CompletedAtUtc is not null)
            .Select(t => new FamilyReceiptEntryData($"You marked done: {FamilySupporterRules.FindTask(t.TaskCode)?.Title ?? t.TaskCode}.", t.CompletedAtUtc!.Value));
        var pickups = (await store.PickupsAsync(x.RelationshipKey, ct)).Where(p => p.ReleasedAtUtc is not null)
            .Select(p => new FamilyReceiptEntryData($"Handed to you at the front desk: {Rules.ItemLabel(p.ItemCode).ToLowerInvariant()}.", p.ReleasedAtUtc!.Value));
        return new FamilyReceiptData(tasks.Concat(pickups).OrderByDescending(e => e.AtUtc).ToList(), "Your own completed steps only. Nothing about the resident's account is included.");
    }

    public async Task<FamilyVerificationData> VerificationAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await VerificationDataAsync(await ContextAsync(user, relationshipId, Contacts, ct), ct);

    public async Task<FamilyVerificationData> StartVerificationAsync(UserRecord user, Guid? relationshipId, StartFamilyVerificationRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, Contacts, ct);
        var errors = Rules.CheckPhone(request.Phone);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("000000", CultureInfo.InvariantCulture);
        await store.StartVerificationAsync(x.RelationshipKey, request.Phone!.Trim(), code, clock.UtcNow.AddMinutes(Rules.CodeMinutes), ct);
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CONTACT_CODE_SHOWN", "FamilyContactVerification", null, AuditOutcome.Success, null, ct);
        return await VerificationDataAsync(x, ct);
    }

    public async Task<FamilyVerificationData> ConfirmVerificationAsync(UserRecord user, Guid? relationshipId, ConfirmFamilyVerificationRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, Contacts, ct);
        if (!await store.ConfirmVerificationAsync(x.RelationshipKey, request.Code?.Trim() ?? "", Rules.MaxCodeAttempts, clock.UtcNow, ct))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["code"] = ["That code does not match or has run out. Ask for a new one."] });
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CONTACT_VERIFIED", "FamilyContactVerification", null, AuditOutcome.Success, null, ct);
        return await VerificationDataAsync(x, ct);
    }

    private async Task<FamilyVerificationData> VerificationDataAsync(DelegateContext x, CancellationToken ct)
    {
        var row = await store.ContactAsync(x.RelationshipKey, ct);
        var live = row?.PendingExpiresAtUtc > clock.UtcNow;
        return new FamilyVerificationData(row?.ContactPhone, row?.VerifiedAtUtc, live ? row!.PendingPhone : null, live ? row!.PendingCode : null, live ? row!.PendingExpiresAtUtc : null,
            "Your own number, used only to reach you about the property. A real service would send the code to the phone; here it is shown. No detail of any incident is shown in this app.");
    }

    public async Task<FamilyContactNoticeData> NoticesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await NoticeDataAsync(await ContextAsync(user, relationshipId, Contacts, ct), ct);

    public async Task<FamilyContactNoticeData> SetNoticeAsync(UserRecord user, Guid? relationshipId, string category, FamilyContactChangeRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, Contacts, ct);
        var errors = Rules.CheckNotice(x.RelationshipCode, category, request.Enabled, request.Channel);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        await shared.SetPreferenceAsync(x.RelationshipKey, category, request.Enabled!.Value, request.Channel!, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CONTACT_CHANGED", "FamilyNotificationPref", null, AuditOutcome.Success,
            new { category, enabled = request.Enabled, channel = request.Channel }, ct);
        return await NoticeDataAsync(x, ct);
    }

    private async Task<FamilyContactNoticeData> NoticeDataAsync(DelegateContext x, CancellationToken ct)
    {
        var chosen = (await shared.PreferencesAsync(x.RelationshipKey, ct)).ToDictionary(p => p.CategoryCode);
        var categories = Rules.Categories(x.RelationshipCode).Select(c =>
        {
            chosen.TryGetValue(c.Code, out var p);
            var on = c.Code == FamilyMoveInRules.Emergency || p?.IsEnabled == true;
            return new FamilyContactCategoryData(c.Code, c.Title, c.Explanation, on, p?.ChannelCode ?? FamilySupporterRules.DefaultChannel, p?.UpdatedAtUtc);
        }).ToList();
        var service = categories.Any(c => c.Code == FamilySupporterRules.Service && c.Enabled);
        var notices = (await shared.NoticesAsync(x.PropertyKey, clock.UtcNow, ct))
            .Where(n => n.KindCode == FamilyMoveInRules.EmergencyNotice || (service && n.KindCode == FamilyMoveInRules.Service)).Select(Notice).ToList();
        return new FamilyContactNoticeData(categories, FamilySupporterRules.Channels.Select(c => new FamilyChannelData(c.Code, c.Label)).ToList(), notices,
            "Emergency notices are always on. Nothing is emailed, texted or pushed: current notices are shown here.");
    }

    public async Task<FamilyResidentDelegateData> ResidentAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await store.ResidentAsync(user.Id, ct);
        var now = clock.UtcNow;
        return new FamilyResidentDelegateData(
            Rules.PickupItems.Select(i => new FamilyPickupItemData(i.Code, i.Label)).ToList(),
            rows.Pickups.Select(p => new FamilyResidentPickupData(p.PublicId, p.ShareId, Rules.ItemLabel(p.ItemCode), Rules.PickupState(p.StatusCode, p.ExpiresAtUtc, now), p.ExpiresAtUtc)).ToList(),
            rows.Delays.Select(d => new FamilyResidentDelayData(d.Person, Rules.ReasonLabel(d.ReasonCode), DateOnly.FromDateTime(d.ExpectedDate), d.ExpectedMinute, d.CreatedAtUtc)).ToList(),
            $"A pickup code lasts {Rules.PickupDays} days and is shown only to your delegate. A delay report changes no booking.");
    }

    public async Task<FamilyResidentDelegateData> NamePickupAsync(UserRecord user, Guid relationshipId, NameFamilyPickupRequest request, CancellationToken ct)
    {
        if (Rules.PickupItems.All(i => i.Code != request.ItemCode))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["itemCode"] = ["Choose what they may collect."] });
        var now = clock.UtcNow;
        if (!await store.NamePickupAsync(user.Id, relationshipId, request.ItemCode!, Rules.PickupCode(RandomNumberGenerator.GetBytes(6)), now.AddDays(Rules.PickupDays), now, ct))
            throw ApiException.Conflict("That pickup could not be named. Check that pickup is shared with this person and that the item is not already waiting.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_PICKUP_NAMED", "Relationship", relationshipId, AuditOutcome.Success, new { item = request.ItemCode }, ct);
        return await ResidentAsync(user, ct);
    }

    public async Task<FamilyResidentDelegateData> WithdrawPickupAsync(UserRecord user, Guid pickupId, CancellationToken ct)
    {
        if (!await store.WithdrawPickupAsync(user.Id, pickupId, ct)) throw ApiException.NotFound("There is no waiting pickup to take back.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_PICKUP_WITHDRAWN", "FamilyPickup", pickupId, AuditOutcome.Success, null, ct);
        return await ResidentAsync(user, ct);
    }

    public async Task<DeskDelegatePickupsData> DeskPickupsAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await store.DeskPickupsAsync(user.Id, clock.UtcNow, ct) ?? throw ApiException.Forbidden("This account has no front desk assignment.");
        return new DeskDelegatePickupsData(rows.Select(r => new DeskDelegatePickupData(r.PublicId, Rules.ItemLabel(r.ItemCode), r.Delegate, r.Resident, r.UnitCode, r.ExpiresAtUtc)).ToList(),
            "Check photo identification, then type the code the delegate shows. Handing over is recorded in your name. No door or locker system is involved.");
    }

    public async Task<DeskDelegatePickupsData> ReleaseAsync(UserRecord user, ReleaseDelegatePickupRequest request, CancellationToken ct)
    {
        var code = Rules.Normalize(request.Code);
        var released = code.Length == 0 ? null : await store.ReleasePickupAsync(user.Id, code, clock.UtcNow, ct);
        if (released is null) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["code"] = ["That code matches nothing waiting at this property."] });
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_PICKUP_RELEASED", "FamilyPickup", released, AuditOutcome.Success, null, ct);
        return await DeskPickupsAsync(user, ct);
    }

    private async Task<DelegateContext> ContextAsync(UserRecord user, Guid? relationshipId, IReadOnlyList<string> roles, CancellationToken ct) =>
        await store.ContextAsync(user.Id, relationshipId, roles, clock.Today, clock.UtcNow, ct)
        ?? throw ApiException.Forbidden("You have no open access from a resident for this.");

    private Task LogAsync(DelegateContext x, string topic, CancellationToken ct) => shared.LogAsync(x.RelationshipKey, topic, clock.UtcNow, ct);

    private static bool Has(DelegateContext x, string topic) => (x.Topics ?? "").Split(',').Contains(topic);

    private static FamilyNoticeData Notice(FamilyNoticeRow n) => new(n.PublicId, n.KindCode, FamilyMoveInRules.KindTitle(n.KindCode), n.Title, n.Body, n.PostedUtc);
}
