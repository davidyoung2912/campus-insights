using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The tools about the record or property in view. Each source is read as the person, by its own page's rules.</summary>
public sealed partial class ToolService
{
    /// <summary>Items of each list read at most. Untuned.</summary>
    private const int OpenItemRead = 100;

    private Task<ToolRun>? RecordTool(string code, UserRecord user, IReadOnlySet<string> permissions, ToolScope scope, IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "open-items" => OpenItemsAsync(user, permissions, scope, choices, ct),
        "who-to-ask" => WhoToAskAsync(user, permissions, scope, choices, ct),
        "record-clock" => RecordClockAsync(user, permissions, choices, ct),
        "record-brief" => RecordBriefAsync(user, permissions, scope, choices, ct),
        _ => null,
    };

    /// <summary>The record the page has selected, if it is one with a record page. The record's own permissions decide.</summary>
    private async Task<RecordData?> SelectedRecordAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        if (!choices.TryGetValue("record", out var id)) return null;
        if (!choices.TryGetValue("kind", out var kind) || !Guid.TryParse(id, out var recordId)) throw ApiException.NotFound();
        return await records.GetAsync(user, permissions, kind, recordId, ct);
    }

    private async Task<ToolRun> OpenItemsAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        if (await SelectedRecordAsync(user, permissions, choices, ct) is { } record)
            return Recorded(ToolCalculators.RecordOpenItems(record), true);

        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        if (property is null) return Recorded(ToolCalculators.OpenItems(null, [], [], [], false, chooser), false);
        var exceptions = await queues.ListExceptionsAsync(user, new ExceptionFilter(null, property.PropertyId, null, null), null, OpenItemRead, ct);
        var actions = await queues.ListActionsAsync(user, new ActionFilter(property.PropertyId, null, null, false), null, OpenItemRead, ct);
        var mine = await findings.MineAsync(user, permissions, "open", null, MycroftFindingService.MaxLimit, ct);
        var data = ToolCalculators.OpenItems(property.PropertyName,
            exceptions.Items.Where(e => e.StatusCode is not (Lifecycle.Resolved or Lifecycle.Dismissed)).ToList(),
            actions.Items.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled)).ToList(),
            mine.Items.Where(f => f.PropertyId == property.PropertyId).ToList(),
            exceptions.Page.HasMore || actions.Page.HasMore, chooser);
        return Recorded(data, true);
    }

    private async Task<ToolRun> WhoToAskAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        if (await SelectedRecordAsync(user, permissions, choices, ct) is { } record)
        {
            var at = record.PropertyId is { } p ? await duties.WhoAsync(user, p, ct) : [];
            return Recorded(ToolCalculators.WhoToAsk(record.Title, at, null), record.PropertyId is not null);
        }
        var (property, chooser) = await PropertyAsync(user.Id, s, choices, ct);
        var who = property is null ? [] : await duties.WhoAsync(user, property.PropertyId, ct);
        return Recorded(ToolCalculators.WhoToAsk(property?.PropertyName, who, chooser), property is not null);
    }

    private async Task<ToolRun> RecordBriefAsync(UserRecord user, IReadOnlySet<string> permissions, ToolScope s, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var record = await SelectedRecordAsync(user, permissions, choices, ct);
        ToolChooserData? chooser = null;
        if (record is null)
        {
            var (property, pick) = await PropertyAsync(user.Id, s, choices, ct);
            chooser = pick;
            if (property is not null) record = await records.GetAsync(user, permissions, RecordKinds.Property, property.PropertyId, ct);
        }
        var who = record?.PropertyId is { } p ? await duties.WhoAsync(user, p, ct) : [];
        return Recorded(ToolCalculators.RecordBrief(record, who, clock.Today, chooser), record is not null);
    }

    private async Task<ToolRun> RecordClockAsync(UserRecord user, IReadOnlySet<string> permissions, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        Guid? Chosen(string key) => !choices.TryGetValue(key, out var v) ? null : Guid.TryParse(v, out var id) ? id : throw ApiException.NotFound();
        async Task<IReadOnlyList<BlockerData>> On(string type, Guid id) => (await blockers.ListAsync(user, permissions, type, id, ct)).Blockers;

        ClockItem? item = null;
        if (Chosen("action") is { } actionId)
        {
            var a = await workItems.GetActionAsync(user, actionId, ct);
            var done = a.StatusCode is Lifecycle.Completed or Lifecycle.Cancelled;
            item = new("Action", a.Title, a.StatusCode, DateOnly.FromDateTime(a.CreatedAtUtc), a.DueDate, done, done ? [] : await On(BlockerRules.ItemAction, actionId));
        }
        else if (Chosen("exception") is { } exceptionId)
        {
            var e = await workItems.GetExceptionAsync(user, exceptionId, ct);
            var next = e.Actions.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled)).Min(a => a.DueDate);
            var done = e.StatusCode is Lifecycle.Resolved or Lifecycle.Dismissed;
            item = new("Exception", e.Title, e.StatusCode, DateOnly.FromDateTime(e.DetectedAtUtc), next, done, []);
        }
        else if (Chosen("case") is { } caseId)
        {
            var c = await cases.GetAsync(user, permissions, caseId, ct);
            var done = c.ClosedAtUtc is not null;
            item = new("Case", c.Title, c.Stage, DateOnly.FromDateTime(c.OpenedAtUtc), c.NextDate, done, done ? [] : await On(BlockerRules.ItemCase, caseId));
        }
        return Recorded(ToolCalculators.RecordClock(item, clock.Today), item is not null);
    }
}
