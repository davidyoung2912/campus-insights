using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IFamilyMoveInService
{
    Task<FamilyMoveInData> MoveInAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyMoveInData> CompleteAsync(UserRecord user, Guid? relationshipId, string itemCode, CancellationToken ct);
    Task<FamilyNotificationsData> NotificationsAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyNotificationsData> SetNotificationAsync(UserRecord user, Guid? relationshipId, string category, FamilyNotificationChangeRequest request, CancellationToken ct);
}

/// <summary>
/// FAM4. A person reads move-in information only through their own family relationship and only the pages its catalogue row allows (an emergency contact gets notices alone). The checklist
/// is the guarantor's. Notification choices are the person's own, one row per relationship and category, apart from the resident's. The "would be sent" log is worked out on each read
/// from the person's own charges, tasks and checklist; nothing is sent or stored. Changes are audited with the category only.
/// </summary>
public sealed class FamilyMoveInService(IFamilyMoveInStore store, IFamilyMoneyStore money, IFamilyWorkStore work, IAuditLog audit, IClock clock) : IFamilyMoveInService
{
    public async Task<FamilyMoveInData> MoveInAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var (rows, rule) = await LoadAsync(user, relationshipId, FamilyMoveInRules.RequiredTab, ct);
        var code = rows.Relationship.RelationshipCode;
        var showArrival = FamilyMoveInRules.PageOpen(rule, FamilyMoveInRules.RequiredTab, "arrival");
        var showChecklist = FamilyMoveInRules.PageOpen(rule, FamilyMoveInRules.RequiredTab, "checklist");
        var visible = rows.Notices.Where(n => FamilyMoveInRules.NoticeVisible(code, n.KindCode)).ToList();
        var arrival = showArrival ? visible.Where(n => FamilyMoveInRules.ArrivalKinds.Contains(n.KindCode)).Select(Notice).ToList() : [];
        var notices = visible.Where(n => !FamilyMoveInRules.ArrivalKinds.Contains(n.KindCode)).Select(Notice).ToList();
        var checklist = showChecklist
            ? rows.Checklist.Select(i => new FamilyChecklistItemData(i.ItemCode, FamilyMoveInRules.ChecklistTitle(i.ItemCode), FamilyMoveInRules.ChecklistExplanation(i.ItemCode), i.StatusCode, i.DoneAtUtc,
                FamilyMoveInRules.CanComplete(code, i.StatusCode))).ToList()
            : [];
        return new FamilyMoveInData(code, rule.Name, rows.Relationship.PropertyName, clock.Today, showArrival, showChecklist, arrival, checklist, notices,
            "A move-in appointment is shown here only if the resident chooses to share it. Sharing is not part of the demonstration, so none is shown.",
            "For anything blocked on the day, contact the property office. The property's own notices above are the only source for arrival details.");
    }

    public async Task<FamilyMoveInData> CompleteAsync(UserRecord user, Guid? relationshipId, string itemCode, CancellationToken ct)
    {
        if (!FamilyMoveInRules.IsChecklistCode(itemCode)) throw ApiException.NotFound();
        var (rows, rule) = await LoadAsync(user, relationshipId, FamilyMoveInRules.RequiredTab, ct);
        if (!FamilyMoveInRules.PageOpen(rule, FamilyMoveInRules.RequiredTab, "checklist")) throw ApiException.Forbidden("Your relationship does not include these pages.");
        var item = rows.Checklist.FirstOrDefault(i => i.ItemCode == itemCode) ?? throw ApiException.NotFound();
        if (!FamilyMoveInRules.CanComplete(rows.Relationship.RelationshipCode, item.StatusCode)) throw ApiException.Conflict("This item cannot be marked done by you right now. It may already be done.");
        if (!await store.CompleteAsync(user.Id, rows.Relationship.PublicId, itemCode, clock.UtcNow, ct)) throw ApiException.Conflict("This item has already changed. Reload and check its status.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CHECKLIST_DONE", "FamilyChecklistItem", rows.Relationship.PublicId, AuditOutcome.Success, new { item = itemCode }, ct);
        return await MoveInAsync(user, relationshipId, ct);
    }

    public async Task<FamilyNotificationsData> NotificationsAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var (rows, rule) = await LoadAsync(user, relationshipId, null, ct);
        var code = rows.Relationship.RelationshipCode;
        var enabled = rows.Preferences;
        var categories = FamilyMoveInRules.CategoriesFor(code).Select(c => new FamilyNotificationCategoryData(c, FamilyMoveInRules.CategoryTitle(c), FamilyMoveInRules.CategoryExplanation(c),
            FamilyMoveInRules.IsLocked(c) || !enabled.TryGetValue(c, out var v) || v, FamilyMoveInRules.IsLocked(c))).ToList();

        var candidates = new List<FamilyMoveInRules.Candidate>();
        var today = clock.Today;
        if (rule.Tabs.Contains(FamilyMoneyRules.RequiredTab) && await money.LoadAsync(user.Id, relationshipId, clock.UtcNow, ct) is { } m)
            foreach (var c in m.Charges.Where(c => c.StatusCode != FamilyMoneyRules.Paid))
            {
                var due = DateOnly.FromDateTime(c.DueDate);
                var state = FamilyMoneyRules.State(c.StatusCode, due, today);
                if (state is FamilyMoneyRules.Overdue or FamilyMoneyRules.DueSoon) candidates.Add(new(FamilyMoveInRules.Financial, $"{FamilyMoneyRules.ChargeTitle(c.ChargeCode)} is {When(due, today)}."));
            }
        if (rule.Tabs.Contains(FamilyTaskRules.RequiredTab) && await work.LoadAsync(user.Id, relationshipId, clock.UtcNow, ct) is { } w)
            foreach (var t in w.Tasks.Where(t => t.StatusCode != FamilyTaskRules.Done))
            {
                var due = DateOnly.FromDateTime(t.DueDate);
                var state = FamilyTaskRules.TaskState(t.StatusCode, due, today);
                if (state is FamilyTaskRules.Overdue or FamilyTaskRules.DueSoon) candidates.Add(new(FamilyMoveInRules.Document, $"{FamilyTaskRules.TaskTitle(t.TaskCode)} is {When(due, today)}."));
            }
        if (rule.Tabs.Contains(FamilyTaskRules.RequiredTab) && await work.LoadAsync(user.Id, relationshipId, clock.UtcNow, ct) is { } held)
            foreach (var d in held.Documents.Where(d => d.DocumentCode == FamilyTaskRules.InsuranceProof && d.ExpiryDate is not null))
                if (FamilyGuarantyRules.InsuranceReminder(DateOnly.FromDateTime(d.ExpiryDate!.Value), today) is { } reminder) candidates.Add(new(FamilyMoveInRules.Document, reminder));
        if (rule.Tabs.Contains(FamilyMoveInRules.RequiredTab) && code == "GUARANTOR")
            foreach (var i in rows.Checklist.Where(i => i.StatusCode == FamilyMoveInRules.Open))
                candidates.Add(new(FamilyMoveInRules.MoveIn, $"Checklist: {FamilyMoveInRules.ChecklistTitle(i.ItemCode)}."));
        foreach (var n in rows.Notices.Where(n => n.KindCode == FamilyMoveInRules.EmergencyNotice))
            candidates.Add(new(FamilyMoveInRules.Emergency, $"Emergency notice: {n.Title}."));

        var log = FamilyMoveInRules.BuildLog(code, enabled, candidates)
            .Select(l => new FamilyDeliveryLineData(l.Category, FamilyMoveInRules.CategoryTitle(l.Category), l.Text, l.Sent, l.Reason)).ToList();
        return new FamilyNotificationsData(code, categories, log,
            "These are your own choices for this relationship, kept apart from the resident's. The log shows what would be sent under them; the demonstration sends nothing by email, text or push.");
    }

    public async Task<FamilyNotificationsData> SetNotificationAsync(UserRecord user, Guid? relationshipId, string category, FamilyNotificationChangeRequest request, CancellationToken ct)
    {
        var (rows, _) = await LoadAsync(user, relationshipId, null, ct);
        var errors = FamilyMoveInRules.CheckChange(rows.Relationship.RelationshipCode, category, request.Enabled);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        if (!await store.SetPreferenceAsync(user.Id, rows.Relationship.PublicId, category, request.Enabled!.Value, clock.UtcNow, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_NOTIFICATION_CHANGED", "FamilyNotificationPref", rows.Relationship.PublicId, AuditOutcome.Success, new { category, enabled = request.Enabled }, ct);
        return await NotificationsAsync(user, relationshipId, ct);
    }

    private static FamilyNoticeData Notice(FamilyNoticeRow n) => new(n.PublicId, n.KindCode, FamilyMoveInRules.KindTitle(n.KindCode), n.Title, n.Body, n.PostedUtc);

    private static string When(DateOnly due, DateOnly today)
    {
        var d = due.DayNumber - today.DayNumber;
        return d < 0 ? $"overdue by {-d} day{(d == -1 ? "" : "s")}" : d == 0 ? "due today" : $"due in {d} day{(d == 1 ? "" : "s")}";
    }

    private async Task<(FamilyMoveInRows Rows, ConstituentRelationshipRule Rule)> LoadAsync(UserRecord user, Guid? relationshipId, string? requiredTab, CancellationToken ct)
    {
        var rows = await store.LoadAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        var rule = ConstituentCatalog.Find("family", rows.Relationship.RelationshipCode);
        if (rule is null || (requiredTab is not null && !rule.Tabs.Contains(requiredTab))) throw ApiException.Forbidden("Your relationship does not include these pages.");
        if ((FamilyGuarantyRules.ClosedReason(rows.Relationship.GuarantyEndDate, clock.Today) ?? FamilyPayerRules.ClosedReason(rows.Relationship.PayerExpiryDate, clock.Today)) is { } closed)
            throw ApiException.Forbidden(closed);
        return (rows, rule);
    }
}
