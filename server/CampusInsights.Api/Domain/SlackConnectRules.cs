using System.Globalization;
using System.Text.Json;

namespace CampusInsights.Api.Domain;

/// <summary>What a shared-channel card may say (collaboration SL5). <see cref="Text"/> is used only when the approved data scope allows it.</summary>
public sealed record SlackConnectFacts(string Kind, Guid PublicationId, DateOnly? ReplyBy, string? Text, DateTime AtUtc);

/// <summary>
/// Sharing one Slack channel with an outside organisation, simulated (collaboration SL5, SLK-040 to 043). A share is off until a second person approves it, and only what staff
/// publish outward (C9) goes to it. Pure rules; a problem method returns the problem, or null.
/// </summary>
public static class SlackConnectRules
{
    public const string Proposed = "PROPOSED", Approved = "APPROVED", Revoked = "REVOKED";
    /// <summary>Data scope: say only that there is an update, or also carry the published words.</summary>
    public const string Notice = "NOTICE", TextScope = "TEXT";
    public const string Vendor = "VENDOR", University = "UNIVERSITY";
    /// <summary>Untuned: the longest a share may run before it is asked for again.</summary>
    public const int MaxDays = 365;

    public static Dictionary<string, string[]> ProposeProblems(string? scope, DateOnly? expiresOn, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (scope is not (Notice or TextScope)) errors["scope"] = ["Choose what may be posted."];
        if (expiresOn is not { } end || end <= today || end > today.AddDays(MaxDays)) errors["expiresOn"] = [$"Choose an end date within {MaxDays} days."];
        return errors;
    }

    /// <summary>SLK-041: a different person approves, while the request still makes sense.</summary>
    public static string? ApprovalProblem(string status, long requestedBy, long decider, DateOnly expiresOn, DateOnly today, bool organisationActive) =>
        status != Proposed ? "This is not waiting for approval."
        : requestedBy == decider ? "Somebody else must approve what you asked for."
        : expiresOn <= today ? "The end date has passed. Ask again."
        : organisationActive ? null : "That organisation is not active.";

    public static bool InForce(string status, DateOnly expiresOn, DateOnly today, bool organisationActive) =>
        status == Approved && expiresOn >= today && organisationActive;

    /// <summary>The state a person reads: an approved share past its date has ended.</summary>
    public static string Shown(string status, DateOnly expiresOn, DateOnly today) =>
        status != Revoked && expiresOn < today ? "ENDED" : status;

    /// <summary>"ext-" and the organisation's name in Slack's channel characters.</summary>
    public static string ChannelName(string organisation)
    {
        var slug = new string(organisation.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-').ToArray());
        var name = "ext-" + string.Join('-', slug.Split('-', StringSplitOptions.RemoveEmptyEntries));
        return name.Length > 80 ? name[..80].TrimEnd('-') : name;
    }

    public static string Portal(string kind) => kind == PublicationRules.CrewJob ? "Campus Crew" : "Campus Connect";

    private static string Route(string kind) => kind == PublicationRules.CrewJob ? "/crew/jobs" : "/connect";

    public static string Reference(Guid publicationId) => $"PB-{publicationId.ToString("N")[..8].ToUpperInvariant()}";

    /// <summary>What the preview says happens in the shared channel.</summary>
    public static string PreviewNote(string channel, string organisation, string scope) =>
        $"Also posted to #{channel}, shared with {organisation} (simulated): " + (scope == TextScope ? "these words are included." : "a notice without the words.");

    public static SlackCard Card(SlackConnectFacts facts, string scope, string baseUrl, bool withdrawn = false)
    {
        var headline = withdrawn ? "An update was withdrawn." : "An update was published for you.";
        var reference = Reference(facts.PublicationId);
        var fields = new List<string> { $"*Reference:* {reference}" };
        if (!withdrawn && facts.ReplyBy is { } by) fields.Add($"*Reply by:* {by.ToString("d MMM", CultureInfo.InvariantCulture)}");
        if (!withdrawn && scope == TextScope && facts.Text is { } text) fields.Add(SlackRules.Escape(text));
        var portal = Portal(facts.Kind);
        var blocks = new List<object>
        {
            new { type = "header", text = new { type = "plain_text", text = $"Campus One | {headline}" } },
            new { type = "section", text = new { type = "mrkdwn", text = string.Join("\n", fields) } },
            new { type = "context", elements = new object[] { new { type = "mrkdwn", text = $"As of {facts.AtUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC. Reply in {portal}. Campus One does not read messages here." } } },
        };
        if (!withdrawn)
            blocks.Add(new { type = "actions", elements = new object[] { new { type = "button", action_id = SlackActionIds.Open, text = new { type = "plain_text", text = $"Open {portal}" }, url = baseUrl.TrimEnd('/') + Route(facts.Kind) } } });
        return new SlackCard($"{headline} {reference}", JsonSerializer.Serialize(blocks));
    }
}
