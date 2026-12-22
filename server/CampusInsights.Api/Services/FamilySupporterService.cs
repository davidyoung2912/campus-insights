using System.Security.Cryptography;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IFamilySupporterService
{
    Task<FamilyProgressData> ProgressAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyArrivalData> ArrivalAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilySupportTasksData> TasksAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilySupportTasksData> AcknowledgeAsync(UserRecord user, Guid? relationshipId, Guid taskId, CancellationToken ct);
    Task<FamilySupportTasksData> CompleteAsync(UserRecord user, Guid? relationshipId, Guid taskId, CancellationToken ct);
    Task<FamilyContactData> ContactAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyContactData> SetContactAsync(UserRecord user, Guid? relationshipId, string category, FamilyContactChangeRequest request, CancellationToken ct);
    Task<FamilyCasesData> CasesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<FamilyCasesData> AskAsync(UserRecord user, Guid? relationshipId, CreateFamilyCaseRequest request, CancellationToken ct);
    Task<FamilyAnswersData> AnswersAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
}

/// <summary>
/// FAM7. A supporter reads only through their own SUPPORTER relationship in force, and anything private only under a grant active on this read; each shared topic a page opens is recorded for
/// the resident. Changes are audited with codes only, never the message.
/// </summary>
public sealed class FamilySupporterService(IFamilySupporterStore store, IAuditLog audit, IClock clock) : IFamilySupporterService
{
    private const string NotShared = "The resident has not shared this with you.";

    public async Task<FamilyProgressData> ProgressAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        if (!Has(x, FamilySharingRules.MoveInStatus)) return new FamilyProgressData(false, [], NotShared);
        var milestones = await MilestonesAsync(x, ct);
        await LogAsync(x, FamilySharingRules.MoveInStatus, ct);
        return new FamilyProgressData(true, milestones.Select(m => new FamilyMilestoneData(m.Code, m.Title, m.State)).ToList(),
            "Shared by the resident, who can stop sharing at any time. No checklist item, lease or payment is shown.");
    }

    public async Task<FamilyArrivalData> ArrivalAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var notices = (await store.NoticesAsync(x.PropertyKey, clock.UtcNow, ct)).Where(n => FamilyMoveInRules.ArrivalKinds.Contains(n.KindCode)).Select(Notice).ToList();
        var shared = Has(x, FamilySharingRules.MoveInLogistics);
        FamilyAppointmentData? appointment = null;
        if (shared)
        {
            var rows = await store.ProgressAsync(x.ResidentProfileKey, clock.Today, ct);
            if (rows is { BookedDate: { } d, BookedMinute: { } m }) appointment = new FamilyAppointmentData(d, m);
            await LogAsync(x, FamilySharingRules.MoveInLogistics, ct);
        }
        return new FamilyArrivalData(x.PropertyName, notices, shared, appointment,
            "These details are the property's own, dated when they were posted. For anything blocked on the day, ask the property team from Support Request and Human Contact.");
    }

    public async Task<FamilySupportTasksData> TasksAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await TaskListAsync(await ContextAsync(user, relationshipId, ct), ct);

    public Task<FamilySupportTasksData> AcknowledgeAsync(UserRecord user, Guid? relationshipId, Guid taskId, CancellationToken ct) =>
        ChangeTaskAsync(user, relationshipId, taskId, "FAMILY_TASK_ACKNOWLEDGED", store.AcknowledgeAsync, ct);

    public Task<FamilySupportTasksData> CompleteAsync(UserRecord user, Guid? relationshipId, Guid taskId, CancellationToken ct) =>
        ChangeTaskAsync(user, relationshipId, taskId, "FAMILY_TASK_DONE", store.CompleteAsync, ct);

    private async Task<FamilySupportTasksData> ChangeTaskAsync(
        UserRecord user, Guid? relationshipId, Guid taskId, string action, Func<long, Guid, DateTime, CancellationToken, Task<bool>> change, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        if (!Has(x, FamilySharingRules.MoveInTasks)) throw ApiException.Forbidden(NotShared);
        if (!await change(x.RelationshipKey, taskId, clock.UtcNow, ct)) throw ApiException.Conflict("This task has already changed. Reload and check it.");
        await audit.WriteAsync(user.ExternalSubject, action, "FamilyShareTask", taskId, AuditOutcome.Success, null, ct);
        return await TaskListAsync(x, ct);
    }

    private async Task<FamilySupportTasksData> TaskListAsync(SupporterContext x, CancellationToken ct)
    {
        if (!Has(x, FamilySharingRules.MoveInTasks)) return new FamilySupportTasksData(false, [], NotShared);
        var today = clock.Today;
        var tasks = (await store.TasksAsync(x.RelationshipKey, ct)).Select(t =>
        {
            var choice = FamilySupporterRules.FindTask(t.TaskCode);
            var due = DateOnly.FromDateTime(t.DueDate);
            return new FamilySupportTaskData(t.PublicId, t.TaskCode, choice?.Title ?? t.TaskCode, choice?.Instruction ?? "", due,
                FamilyTaskRules.TaskState(t.StatusCode, due, today), t.AcknowledgedAtUtc is not null, t.CompletedAtUtc);
        }).ToList();
        await LogAsync(x, FamilySharingRules.MoveInTasks, ct);
        return new FamilySupportTasksData(true, tasks,
            "The resident gave you these. Marking one done tells them, and changes no lease, key, payment or inspection. There is nothing to upload or sign.");
    }

    public async Task<FamilyContactData> ContactAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await ContactDataAsync(await ContextAsync(user, relationshipId, ct), ct);

    public async Task<FamilyContactData> SetContactAsync(UserRecord user, Guid? relationshipId, string category, FamilyContactChangeRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var errors = FamilySupporterRules.CheckContact(category, request.Enabled, request.Channel);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        await store.SetPreferenceAsync(x.RelationshipKey, category, request.Enabled!.Value, request.Channel!, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CONTACT_CHANGED", "FamilyNotificationPref", null, AuditOutcome.Success,
            new { category, enabled = request.Enabled, channel = request.Channel }, ct);
        return await ContactDataAsync(x, ct);
    }

    private async Task<FamilyContactData> ContactDataAsync(SupporterContext x, CancellationToken ct)
    {
        var chosen = (await store.PreferencesAsync(x.RelationshipKey, ct)).ToDictionary(p => p.CategoryCode);
        var categories = FamilySupporterRules.Categories.Select(c => chosen.TryGetValue(c.Code, out var p)
            ? new FamilyContactCategoryData(c.Code, c.Title, c.Explanation, p.IsEnabled, p.ChannelCode ?? FamilySupporterRules.DefaultChannel, p.UpdatedAtUtc)
            : new FamilyContactCategoryData(c.Code, c.Title, c.Explanation, false, FamilySupporterRules.DefaultChannel, null)).ToList();
        var on = categories.Where(c => c.Enabled).ToDictionary(c => c.Code, c => c.Channel);

        var notices = (await store.NoticesAsync(x.PropertyKey, clock.UtcNow, ct))
            .Where(n => (n.KindCode == FamilyMoveInRules.EmergencyNotice && on.ContainsKey(FamilySupporterRules.Emergency))
                        || (n.KindCode == FamilyMoveInRules.Service && on.ContainsKey(FamilySupporterRules.Service)))
            .ToList();
        var wouldSend = notices.Select(n => new FamilyContactLogData($"{FamilyMoveInRules.KindTitle(n.KindCode)}: {n.Title}.",
            FamilySupporterRules.ChannelLabel(on[n.KindCode == FamilyMoveInRules.EmergencyNotice ? FamilySupporterRules.Emergency : FamilySupporterRules.Service]))).ToList();
        if (on.TryGetValue(FamilySupporterRules.Tasks, out var channel) && Has(x, FamilySharingRules.MoveInTasks))
        {
            var today = clock.Today;
            foreach (var t in await store.TasksAsync(x.RelationshipKey, ct))
            {
                var state = FamilyTaskRules.TaskState(t.StatusCode, DateOnly.FromDateTime(t.DueDate), today);
                if (state is FamilyTaskRules.Overdue or FamilyTaskRules.DueSoon)
                    wouldSend.Add(new FamilyContactLogData($"Task {(state == FamilyTaskRules.Overdue ? "overdue" : "due soon")}: {FamilySupporterRules.FindTask(t.TaskCode)?.Title ?? t.TaskCode}.",
                        FamilySupporterRules.ChannelLabel(channel)));
            }
        }
        return new FamilyContactData(categories, FamilySupporterRules.Channels.Select(c => new FamilyChannelData(c.Code, c.Label)).ToList(), notices.Select(Notice).ToList(), wouldSend,
            "Your own choices, apart from the resident's. Each is off until you turn it on, and you can turn it off at any time. Nothing is emailed, texted or pushed: the list shows what would be.");
    }

    public async Task<FamilyCasesData> CasesAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await CaseListAsync(await ContextAsync(user, relationshipId, ct), ct);

    public async Task<FamilyCasesData> AskAsync(UserRecord user, Guid? relationshipId, CreateFamilyCaseRequest request, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var errors = FamilySupporterRules.CheckCase(request.TopicCode, request.Message);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var reference = FamilySupporterRules.CaseReference(RandomNumberGenerator.GetBytes(6));
        if (!await store.AddCaseAsync(x.RelationshipKey, reference, request.TopicCode!, request.Message!.Trim(), FamilySupporterRules.MaxOpenCases, clock.UtcNow, ct))
            throw ApiException.Conflict($"You already have {FamilySupporterRules.MaxOpenCases} questions waiting for an answer.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_CASE_OPENED", "FamilySupportCase", null, AuditOutcome.Success, new { topic = request.TopicCode }, ct);
        return await CaseListAsync(x, ct);
    }

    private async Task<FamilyCasesData> CaseListAsync(SupporterContext x, CancellationToken ct)
    {
        var cases = (await store.CasesAsync(x.RelationshipKey, ct)).Select(c => new FamilyCaseData(
            c.ReferenceCode, FamilySupporterRules.CaseTopicLabel(c.TopicCode), c.MessageText, c.StatusCode, c.AnswerText, c.CreatedAtUtc, c.AnsweredAtUtc)).ToList();
        return new FamilyCasesData(FamilySupporterRules.CaseTopics.Select(t => new FamilyCaseTopicData(t.Code, t.Label)).ToList(), cases,
            "The property team sees that you are a family supporter and what you write. An answer holds nothing about the resident's account; lease, payment and repair questions go to the resident or their guarantor.");
    }

    public async Task<FamilyAnswersData> AnswersAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var x = await ContextAsync(user, relationshipId, ct);
        var notices = (await store.NoticesAsync(x.PropertyKey, clock.UtcNow, ct)).Where(n => FamilyMoveInRules.ArrivalKinds.Contains(n.KindCode)).Select(n => n.Body).ToList();
        IReadOnlyList<FamilySupporterRules.Milestone>? progress = null;
        if (Has(x, FamilySharingRules.MoveInStatus)) { progress = await MilestonesAsync(x, ct); await LogAsync(x, FamilySharingRules.MoveInStatus, ct); }
        var logistics = Has(x, FamilySharingRules.MoveInLogistics);
        SupporterProgressRows? booking = null;
        if (logistics) { booking = await store.ProgressAsync(x.ResidentProfileKey, clock.Today, ct); await LogAsync(x, FamilySharingRules.MoveInLogistics, ct); }
        int? openTasks = null;
        if (Has(x, FamilySharingRules.MoveInTasks))
        {
            openTasks = (await store.TasksAsync(x.RelationshipKey, ct)).Count(t => t.StatusCode == FamilySupporterRules.Open);
            await LogAsync(x, FamilySharingRules.MoveInTasks, ct);
        }
        var ends = FamilySharingRules.LastDayFor(x.EndUtc) is { } last
            ? $"Your last day of access is {last.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture)}. The resident can stop it sooner."
            : "Your access lasts until the resident stops it.";
        var answers = FamilySupporterRules.Answers(new FamilySupporterRules.Facts(progress, logistics, booking?.BookedDate, booking?.BookedMinute, openTasks, notices, ends));
        return new FamilyAnswersData(answers.Select(a => new FamilyAnswerData(a.Code, a.Question, a.Text, a.Basis, a.Available)).ToList(),
            "These are fixed answers from public and shared facts. No staff note or resident message is read. For anything else, ask a person.");
    }

    private async Task<IReadOnlyList<FamilySupporterRules.Milestone>> MilestonesAsync(SupporterContext x, CancellationToken ct)
    {
        var rows = await store.ProgressAsync(x.ResidentProfileKey, clock.Today, ct);
        return FamilySupporterRules.Progress(rows.BookedDate is not null, rows.Checklist);
    }

    private async Task<SupporterContext> ContextAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await store.ContextAsync(user.Id, relationshipId, clock.UtcNow, ct) ?? throw ApiException.Forbidden("You have no open access from a resident as a family supporter.");

    private Task LogAsync(SupporterContext x, string topic, CancellationToken ct) => store.LogAsync(x.RelationshipKey, topic, clock.UtcNow, ct);

    private static bool Has(SupporterContext x, string topic) => (x.Topics ?? "").Split(',').Contains(topic);

    private static FamilyNoticeData Notice(FamilyNoticeRow n) => new(n.PublicId, n.KindCode, FamilyMoveInRules.KindTitle(n.KindCode), n.Title, n.Body, n.PostedUtc);
}
