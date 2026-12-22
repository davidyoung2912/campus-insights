using System.Text.Json;

namespace CampusInsights.Api.Domain;

public static class SlackActionIds
{
    public const string Open = "open_record";
    public const string Evidence = "view_evidence";
    public const string AcknowledgeException = "exception_acknowledge";
    public const string AssignToMe = "exception_assign_to_me";
    public const string AcknowledgeFinding = "finding_acknowledge";

    /// <summary>The buttons that change something (SLK-033). Open and View evidence are links.</summary>
    public static readonly IReadOnlyList<string> Acting = [AcknowledgeException, AssignToMe, AcknowledgeFinding];
}

/// <summary>What a press came to. Every one has an answer for the person who pressed (SLK-036).</summary>
public static class SlackResults
{
    public const string Acknowledged = "ACKNOWLEDGED";
    public const string Assigned = "ASSIGNED";
    public const string Already = "ALREADY";
    public const string NotLinked = "NOT_LINKED";
    public const string Inactive = "INACTIVE";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string NotOwner = "NOT_OWNER";
    public const string Closed = "CLOSED";
    public const string NotAllowedHere = "NOT_ALLOWED_HERE";
    public const string UnknownMessage = "UNKNOWN_MESSAGE";
    public const string Failed = "FAILED";

    public static string Text(string result) => result switch
    {
        Acknowledged => "Acknowledged in Campus One.",
        Assigned => "You now own this in Campus One.",
        Already => "Nothing to change: this was already done.",
        NotLinked => "Connect your Slack account in Campus One, then press again. Nothing was changed.",
        Inactive => "Your Campus One account is not active. Nothing was changed.",
        Forbidden => "Your Campus One role does not allow that. Nothing was changed.",
        NotFound => "That record is not one you can open. Nothing was changed.",
        NotOwner => "Someone else owns this now. Open it in Campus One. Nothing was changed.",
        Closed => "That record is closed. Nothing was changed.",
        NotAllowedHere => "Actions are switched off for this channel. Nothing was changed.",
        UnknownMessage => "That message is not one Campus One posted. Nothing was changed.",
        _ => "It did not work. Nothing was changed. Try again in Campus One.",
    };
}

/// <summary>One press, cut down to what the handler needs. Every value is untrusted until checked against what the server holds.</summary>
public sealed record SlackPress(string WorkspaceRef, string UserRef, string ChannelRef, string MessageTs, string ActionId, Guid SubjectId, string ActionTs)
{
    /// <summary>Slack sends the same press again with the same values (SLK-032).</summary>
    public string DedupText => $"I:{WorkspaceRef}:{UserRef}:{MessageTs}:{ActionId}:{ActionTs}";
}

public sealed record SlackEventCall(string Type, string? Challenge, string? EventId, string? WorkspaceRef, string? EventType)
{
    /// <summary>The member an <c>app_home_opened</c> or <c>link_shared</c> is about.</summary>
    public string? UserRef { get; init; }
    public string? ChannelRef { get; init; }
    public string? MessageTs { get; init; }
    /// <summary>The links of a <c>link_shared</c>, at most three, each short.</summary>
    public IReadOnlyList<string>? Links { get; init; }
}

/// <summary>Reads Slack's payload shapes. Anything missing, too long or unexpected gives null. Pure.</summary>
public static class SlackPayloads
{
    private const int MaxRef = 64;

    private static string? Str(JsonElement e, string name, int max = MaxRef)
        => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s && s.Length <= max ? s : null;

    private static JsonElement Obj(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) ? v : default;

    public static SlackPress? Press(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (Str(root, "type") != "block_actions") return null;
            var actions = Obj(root, "actions");
            if (actions.ValueKind != JsonValueKind.Array || actions.GetArrayLength() != 1) return null;
            var action = actions[0];
            var container = Obj(root, "container");
            if (Str(Obj(root, "team"), "id") is not { } team || Str(Obj(root, "user"), "id") is not { } user || Str(container, "channel_id") is not { } channel
                || Str(container, "message_ts") is not { } ts || Str(action, "action_id") is not { } id || Str(action, "action_ts") is not { } at
                || !Guid.TryParse(Str(action, "value"), out var subject) || !SlackActionIds.Acting.Contains(id))
                return null;
            return new SlackPress(team, user, channel, ts, id, subject, at);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>The value behind a button in a card's Block Kit, or null when the card has no such button.</summary>
    public static string? ButtonValue(string blocksJson, string actionId)
    {
        try
        {
            using var doc = JsonDocument.Parse(blocksJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
            foreach (var block in doc.RootElement.EnumerateArray())
            {
                var elements = Obj(block, "elements");
                if (Str(block, "type") != "actions" || elements.ValueKind != JsonValueKind.Array) continue;
                foreach (var e in elements.EnumerateArray())
                    if (Str(e, "action_id") == actionId) return Str(e, "value");
            }
        }
        catch (JsonException) { }
        return null;
    }

    public static SlackEventCall? Event(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var inner = Obj(root, "event");
            var links = Obj(inner, "links");
            return Str(root, "type") is { } type
                ? new SlackEventCall(type, Str(root, "challenge", 200), Str(root, "event_id"), Str(root, "team_id"), Str(inner, "type"))
                {
                    UserRef = Str(inner, "user"), ChannelRef = Str(inner, "channel"), MessageTs = Str(inner, "message_ts"),
                    Links = links.ValueKind == JsonValueKind.Array ? links.EnumerateArray().Select(l => Str(l, "url", 200)).OfType<string>().Take(3).ToList() : null,
                }
                : null;
        }
        catch (JsonException) { return null; }
    }
}

/// <summary>Where a record stands, as a card says it, and what to say in the thread when that changes (SLK-023). No person is ever named. Pure.</summary>
public static class SlackStates
{
    public const string Open = "OPEN";
    public const string Acknowledged = "ACKNOWLEDGED";
    public const string Closed = "CLOSED";

    public static string ExceptionStage(string statusCode, bool acknowledged)
        => statusCode is "RESOLVED" or "DISMISSED" ? Closed : acknowledged || statusCode == "IN_PROGRESS" ? Acknowledged : Open;

    public static string FindingStage(string stateCode, bool acknowledged)
        => stateCode is "RECOVERED" or "RESOLVED" or "DISMISSED_WITH_REASON" ? Closed
            : acknowledged || stateCode is "ACKNOWLEDGED" or "IN_PROGRESS" or "MONITORING_RECOVERY" ? Acknowledged : Open;

    /// <summary>The stored form: the stage and a mark that changes when the owner does.</summary>
    public static string Text(string stage, long ownerMark) => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{stage}|{ownerMark}");

    public static string StageOf(string? state) => state?.Split('|')[0] ?? Open;

    public static string Label(string stage) => stage switch { Closed => "Closed", Acknowledged => "Acknowledged", _ => "Open" };

    /// <summary>The thread reply for a change, or null when there is nothing to say.</summary>
    public static string? Reply(string? before, string after)
    {
        if (before is null || before == after) return null;
        var (was, now) = (StageOf(before), StageOf(after));
        if (now == Closed) return was == Closed ? null : "Closed in Campus One.";
        var parts = new List<string>();
        if (was == Closed) parts.Add("Reopened in Campus One.");
        if (before.Split('|')[^1] != after.Split('|')[^1]) parts.Add("The owner changed.");
        if (now == Acknowledged && was == Open) parts.Add("Acknowledged.");
        return parts.Count == 0 ? null : string.Join(" ", parts);
    }
}
