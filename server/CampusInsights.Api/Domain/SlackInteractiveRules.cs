using System.Globalization;
using System.Text.Json;

namespace CampusInsights.Api.Domain;

/// <summary>A /campus command, read from Slack's form. Every value is untrusted.</summary>
public sealed record SlackCommand(string WorkspaceRef, string UserRef, string ChannelRef, string Verb, string Argument, string TriggerId);

/// <summary>A shortcut on one message. <see cref="Text"/> is that message only, chosen by the person (plan decision 13); no history is read.</summary>
public sealed record SlackShortcut(string WorkspaceRef, string UserRef, string ChannelRef, string CallbackId, string TriggerId, string MessageTs, string Text);

/// <summary>A modal sent in. <see cref="Values"/> is block id to the one value in it.</summary>
public sealed record SlackSubmission(string WorkspaceRef, string UserRef, string ViewId, string Hash, string CallbackId, IReadOnlyDictionary<string, string> Values);

/// <summary>A link to a record of this app. Only these paths are previewed.</summary>
public sealed record SlackRecordLink(string Url, string SubjectType, Guid SubjectId);

public sealed record SlackChoice(string Value, string Label);

/// <summary>One open item as Slack may list it (SL4): kind, place, reference, due date and a link. There is no title: what is not passed in cannot leave the app.</summary>
public sealed record SlackItem(string SubjectType, Guid? SubjectId, string? Place, DateOnly? DueDate, string Route);

public static class SlackVerbs
{
    public const string Help = "help";
    public const string MyWork = "my work";
    public const string FindProperty = "find property";
    public const string WhoHandles = "who handles";
    public const string HeadsUp = "heads-up";
    public const string FollowUp = "follow-up";
    public const string Incident = "incident";

    public static readonly IReadOnlyList<(string Verb, string Text)> All =
    [
        (MyWork, "what is waiting for you"), ($"{FindProperty} <name or code>", "a link to a property you can see"), ($"{WhoHandles} <property>", "who answers for each duty there"),
        (HeadsUp, "warn a team about something coming"), (FollowUp, "make an action at a property"), (Incident, "declare an incident"), (Help, "this list"),
    ];
}

public static class SlackCallbacks
{
    public const string HeadsUp = "headsup";
    public const string FollowUp = "followup";
    public const string Incident = "incident";
    public const string AddToRecord = "add_to_record";

    /// <summary>The message shortcuts (plan section 6.4).</summary>
    public const string ShortcutAdd = "add_to_campus_one";
    public const string ShortcutFollowUp = "make_follow_up";
    public const string ShortcutHeadsUp = "raise_heads_up";

    public static readonly IReadOnlyList<SlackChoice> Shortcuts =
        [new(ShortcutAdd, "Add to Campus One"), new(ShortcutFollowUp, "Make a follow-up"), new(ShortcutHeadsUp, "Raise a heads-up")];
}

/// <summary>Reading commands, shortcuts and modals, and building what goes back (collaboration SL4). Pure.</summary>
public static class SlackInteractiveRules
{
    /// <summary>Untuned: the most of a copied message that goes into a record's conversation.</summary>
    public const int MaxCopiedText = 1000;
    /// <summary>Untuned: items shown in each lane of my work and App Home.</summary>
    public const int LaneCap = 5;
    /// <summary>Slack takes at most 100 options in a list.</summary>
    public const int MaxOptions = 100;
    /// <summary>Untuned: property matches listed.</summary>
    public const int MaxMatches = 8;
    public const int MaxLinks = 3;
    private const int MaxRef = 64;
    private const int MaxUrl = 200;
    public const string CopiedPrefix = "Copied from Slack: ";

    private static readonly (string Path, string Type)[] Paths =
    [
        ("/work/exceptions/", ThreadSubjects.Exception), ("/work/actions/", ThreadSubjects.Action), ("/work/cases/", ThreadSubjects.Case),
        ("/work/incidents/", ThreadSubjects.Incident), ("/findings/", ThreadSubjects.Finding),
    ];

    public static string Label(string subjectType) => subjectType switch
    {
        ThreadSubjects.Exception => "Exception",
        ThreadSubjects.Action => "Action",
        ThreadSubjects.Case => "Case",
        ThreadSubjects.Incident => "Incident",
        ThreadSubjects.Finding => "Finding",
        "NOTE" => "Note",
        "APPROVAL" => "Approval",
        "HANDOFF" => "Hand-off",
        _ => "Item",
    };

    public static string ReferenceOf(Guid id) => id.ToString("N")[..8].ToUpperInvariant();

    public static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    // ---- reading what comes in ----

    public static IReadOnlyDictionary<string, string> Form(string body)
    {
        var form = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var at = pair.IndexOf('=');
            if (at <= 0) continue;
            form[Uri.UnescapeDataString(pair[..at].Replace('+', ' '))] = Uri.UnescapeDataString(pair[(at + 1)..].Replace('+', ' '));
        }
        return form;
    }

    private static string? Ref(IReadOnlyDictionary<string, string> form, string name)
        => form.TryGetValue(name, out var v) && v.Length is > 0 and <= MaxRef ? v : null;

    public static SlackCommand? Command(string body)
    {
        var form = Form(body);
        if (Ref(form, "command") != "/campus" || Ref(form, "team_id") is not { } team || Ref(form, "user_id") is not { } user
            || Ref(form, "channel_id") is not { } channel || Ref(form, "trigger_id") is not { } trigger) return null;
        var (verb, argument) = Parse(form.GetValueOrDefault("text") ?? "");
        return new SlackCommand(team, user, channel, verb, argument, trigger);
    }

    /// <summary>The verb and what follows it. Anything not understood is help.</summary>
    public static (string Verb, string Argument) Parse(string text)
    {
        var words = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (words.Length > 200) words = words[..200];
        foreach (var verb in new[] { SlackVerbs.MyWork, SlackVerbs.FindProperty, SlackVerbs.WhoHandles, SlackVerbs.HeadsUp, SlackVerbs.FollowUp, SlackVerbs.Incident })
        {
            if (words.Equals(verb, StringComparison.OrdinalIgnoreCase)) return (verb, "");
            if (words.StartsWith(verb + " ", StringComparison.OrdinalIgnoreCase)) return (verb, words[(verb.Length + 1)..]);
        }
        return (SlackVerbs.Help, "");
    }

    private static string? Str(JsonElement e, string name, int max = MaxRef)
        => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s && s.Length <= max ? s : null;

    private static JsonElement Obj(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v : default;

    /// <summary>The kind of an interactive payload, or null.</summary>
    public static string? PayloadType(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return Str(doc.RootElement, "type");
        }
        catch (JsonException) { return null; }
    }

    public static SlackShortcut? Shortcut(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var message = Obj(root, "message");
            if (Str(root, "type") != "message_action" || Str(Obj(root, "team"), "id") is not { } team || Str(Obj(root, "user"), "id") is not { } user
                || Str(Obj(root, "channel"), "id") is not { } channel || Str(root, "trigger_id") is not { } trigger || Str(message, "ts") is not { } ts
                || Str(root, "callback_id") is not { } callback || SlackCallbacks.Shortcuts.All(s => s.Value != callback)) return null;
            var text = Str(message, "text", 8000) ?? "";
            return new SlackShortcut(team, user, channel, callback, trigger, ts, text.Length > MaxCopiedText ? text[..MaxCopiedText] : text);
        }
        catch (JsonException) { return null; }
    }

    public static SlackSubmission? Submission(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var view = Obj(root, "view");
            if (Str(root, "type") != "view_submission" || Str(Obj(root, "team"), "id") is not { } team || Str(Obj(root, "user"), "id") is not { } user
                || Str(view, "id") is not { } id || Str(view, "callback_id") is not { } callback) return null;
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            var state = Obj(Obj(view, "state"), "values");
            if (state.ValueKind == JsonValueKind.Object)
                foreach (var block in state.EnumerateObject())
                {
                    if (block.Value.ValueKind != JsonValueKind.Object) continue;
                    foreach (var action in block.Value.EnumerateObject())
                    {
                        var value = Str(action.Value, "value", 2000) ?? Str(Obj(action.Value, "selected_option"), "value", 100) ?? Str(action.Value, "selected_date", 10);
                        if (value is not null) values[block.Name] = value;
                    }
                }
            return new SlackSubmission(team, user, id, Str(view, "hash") ?? "", callback, values);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>The record a link points at, when it is a page of this app under <paramref name="baseUrl"/> (or a bare path).</summary>
    public static SlackRecordLink? Link(string url, string baseUrl)
    {
        if (url.Length is 0 or > MaxUrl) return null;
        var path = url;
        var root = baseUrl.TrimEnd('/');
        if (root.Length > 0 && url.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase)) path = url[root.Length..];
        foreach (var (prefix, type) in Paths)
        {
            if (!path.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var rest = path[prefix.Length..].Split('?', '#')[0].TrimEnd('/');
            return Guid.TryParse(rest, out var id) ? new SlackRecordLink(url, type, id) : null;
        }
        return null;
    }

    /// <summary>The record links in a typed message, at most <see cref="MaxLinks"/>.</summary>
    public static IReadOnlyList<SlackRecordLink> LinksIn(string text, string baseUrl)
        => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(w => Link(w.Trim('<', '>', '.', ',', ')', '('), baseUrl))
            .OfType<SlackRecordLink>().DistinctBy(l => l.Url).Take(MaxLinks).ToList();

    // ---- building what goes back ----

    private static object Section(string text) => new { type = "section", text = new { type = "mrkdwn", text } };
    private static object Header(string text) => new { type = "header", text = new { type = "plain_text", text } };

    /// <summary>A reply only the asker sees.</summary>
    public static string Reply(string headline, IReadOnlyList<string> lines)
    {
        var blocks = new List<object> { Header($"Campus One | {headline}") };
        if (lines.Count > 0) blocks.Add(Section(string.Join("\n", lines)));
        return JsonSerializer.Serialize(new { response_type = "ephemeral", text = headline, blocks });
    }

    public static IReadOnlyList<string> Help() => SlackVerbs.All.Select(v => Escape($"/campus {v.Verb}: {v.Text}")).ToList();

    public static string Link(string baseUrl, string route, string label) => $"<{baseUrl.TrimEnd('/')}{route}|{label}>";

    public static string ItemLine(SlackItem item, string baseUrl)
    {
        var parts = new List<string> { item.SubjectId is { } id ? $"{Label(item.SubjectType)} {ReferenceOf(id)}" : Label(item.SubjectType) };
        if (!string.IsNullOrEmpty(item.Place)) parts.Add(Escape(item.Place));
        if (item.DueDate is { } due) parts.Add($"due {due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
        return $"• {string.Join(" · ", parts)} {Link(baseUrl, item.Route, "Open")}";
    }

    /// <summary>The lanes as lines, each capped, with the number left out said.</summary>
    public static IReadOnlyList<string> Lanes(IReadOnlyList<(string Name, IReadOnlyList<SlackItem> Items)> lanes, string baseUrl)
    {
        var lines = new List<string>();
        foreach (var (name, items) in lanes)
        {
            if (items.Count == 0) continue;
            lines.Add($"*{name}:* {items.Count}");
            lines.AddRange(items.Take(LaneCap).Select(i => ItemLine(i, baseUrl)));
            if (items.Count > LaneCap) lines.Add($"and {items.Count - LaneCap} more in Campus One.");
        }
        if (lines.Count == 0) lines.Add("Nothing is waiting for you.");
        return lines;
    }

    public static string Home(IReadOnlyList<string> lines, string baseUrl, DateTime nowUtc) => JsonSerializer.Serialize(new
    {
        type = "home",
        blocks = new object[]
        {
            Header("Campus One | My open items"),
            Section(string.Join("\n", lines)),
            Section($"{Link(baseUrl, "/work", "My work")}  {Link(baseUrl, "/work/ahead", "What is coming")}  {Link(baseUrl, "/me/settings", "Notice settings")}"),
            new { type = "context", elements = new object[] { new { type = "mrkdwn", text = $"As of {nowUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC. Simulated: nothing is sent to Slack." } } },
        },
    });

    /// <summary>A preview that says the same to everyone who can see the channel (strategy 5.5): the kind of record and its reference.</summary>
    public static string Unfurls(IReadOnlyList<SlackRecordLink> links, string baseUrl) => JsonSerializer.Serialize(links.ToDictionary(l => l.Url, l => (object)new
    {
        blocks = new object[] { Section($"Campus One | {Label(l.SubjectType)} {ReferenceOf(l.SubjectId)}. Sign in to view.") },
    }));

    // ---- modals ----

    private static object Plain(string text) => new { type = "plain_text", text };

    private static object Input(string id, string label, object element, bool optional = false) => new { type = "input", block_id = id, optional, label = Plain(label), element };

    private static object Select(IReadOnlyList<SlackChoice> options) => new
    {
        type = "static_select", action_id = "v",
        options = options.Take(MaxOptions).Select(o => new { text = Plain(o.Label.Length > 75 ? o.Label[..75] : o.Label), value = o.Value }).ToList(),
    };

    private static object Text(int max, bool multiline = false, string? initial = null) => new
    {
        type = "plain_text_input", action_id = "v", max_length = max, multiline,
        initial_value = initial is null ? null : initial.Length > max ? initial[..max] : initial,
    };

    private static string View(string callbackId, string title, string submit, params object[] blocks) => JsonSerializer.Serialize(new
    {
        type = "modal", callback_id = callbackId, title = Plain(title), submit = Plain(submit), close = Plain("Cancel"), blocks,
    }, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });

    public static string HeadsUpModal(IReadOnlyList<SlackChoice> places, IReadOnlyList<SlackChoice> duties, string? text = null) => View(SlackCallbacks.HeadsUp, "Heads-up", "Raise",
        Input("property", "Property", Select(places)), Input("duty", "Who should know", Select(duties)),
        Input("text", "What may happen", Text(EarlyWarningRules.HeadsUpMax, true, text)),
        Input("date", "Expected date", new { type = "datepicker", action_id = "v" }));

    public static string FollowUpModal(IReadOnlyList<SlackChoice> places, string? text = null) => View(SlackCallbacks.FollowUp, "Follow-up", "Make action",
        Input("property", "Property", Select(places)), Input("title", "What needs doing", Text(180, false, text)),
        Input("priority", "Priority", Select(Lifecycle.Levels.Select(l => new SlackChoice(l, l[..1] + l[1..].ToLowerInvariant())).ToList())),
        Input("date", "Due date", new { type = "datepicker", action_id = "v" }, true));

    public static string IncidentModal(IReadOnlyList<SlackChoice> places) => View(SlackCallbacks.Incident, "Declare incident", "Declare",
        Input("type", "Kind", Select(IncidentRules.Types.Select(t => new SlackChoice(t.Code, t.Label)).ToList())),
        Input("severity", "How serious", Select(IncidentRules.Severities.Select(s => new SlackChoice(s.Code, s.Label)).ToList())),
        Input("title", "What is happening", Text(IncidentRules.MaxTitle)), Input("property", "Property", Select(places)));

    public static string AddModal(IReadOnlyList<SlackChoice> records, string text) => View(SlackCallbacks.AddToRecord, "Add to Campus One", "Add",
        Input("record", "Record", Select(records)), Input("text", "Message to copy", Text(MaxCopiedText, true, text)));

    /// <summary>A view with only words and a Close button: what a finished or refused modal shows.</summary>
    public static object NoticeView(string text) => new { type = "modal", title = Plain("Campus One"), close = Plain("Close"), blocks = new object[] { Section(text) } };

    public static string Updated(string text) => JsonSerializer.Serialize(new { response_action = "update", view = NoticeView(text) });

    public static string Errors(IReadOnlyDictionary<string, string> errors) => JsonSerializer.Serialize(new { response_action = "errors", errors });

    /// <summary>A service's field name as the modal's block id.</summary>
    public static string BlockOf(string field, string callbackId) => field switch
    {
        "propertyId" => "property",
        "dutyCode" => "duty",
        "expectedDate" or "dueDate" => "date",
        "priorityCode" => "priority",
        "text" => "text",
        // Incident checks report one message under "title"; the first block of each modal takes anything else.
        "title" => "title",
        _ => callbackId == SlackCallbacks.AddToRecord ? "record" : callbackId == SlackCallbacks.Incident ? "type" : "property",
    };

    public static (string Type, Guid Id)? Record(string? value)
    {
        var parts = value?.Split(':');
        return parts is { Length: 2 } && ThreadSubjects.All.Contains(parts[0]) && Guid.TryParse(parts[1], out var id) ? (parts[0], id) : null;
    }
}
