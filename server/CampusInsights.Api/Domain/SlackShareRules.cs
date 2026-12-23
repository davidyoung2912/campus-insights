using System.Globalization;
using System.Text.Json;

namespace CampusInsights.Api.Domain;

/// <summary>What can be shared to Slack, where to, and what the message says (collaboration SL3, strategy SLK-051). Pure.</summary>
public static class SlackShareRules
{
    /// <summary>Untuned.</summary>
    public const int MaxNote = 200;

    /// <summary>The records that can be shared, with the word a message uses and the page it opens.</summary>
    private static readonly Dictionary<string, (string Word, string Path)> Records = new(StringComparer.Ordinal)
    {
        [ThreadSubjects.Exception] = ("an exception", "/work/exceptions/"),
        [ThreadSubjects.Finding] = ("a finding", "/findings/"),
        [ThreadSubjects.Action] = ("an action", "/work/actions/"),
        [ThreadSubjects.Case] = ("a case", "/work/cases/"),
        [ThreadSubjects.Analysis] = ("an analysis", "/datascope/a/"),
    };

    public static bool CanShare(string? subjectType) => subjectType is not null && Records.ContainsKey(subjectType);

    public static string? NoteProblem(string? note) => (note?.Trim().Length ?? 0) > MaxNote ? $"Keep the note to {MaxNote} characters." : null;

    /// <summary>
    /// A channel a record at this place may go to: an active triage or duty channel, or the channel of its own region or property. Never the critical, data or announcement
    /// channels, which carry only what the rules send there.
    /// </summary>
    public static bool Fits(SlackBinding binding, long? propertyKey, long? regionKey, DateTime nowUtc)
        => binding.Active && (binding.ExpiresAtUtc is null || binding.ExpiresAtUtc > nowUtc) && binding.PurposeCode switch
        {
            SlackPurposes.Triage or SlackPurposes.Duty => true,
            SlackPurposes.Region => binding.RegionKey == regionKey && regionKey is not null,
            SlackPurposes.Property => binding.PropertyKey == propertyKey && propertyKey is not null,
            _ => false,
        };

    private static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>The card for a shared record. The only free text in it is the sharer's own note, which they see before sending.</summary>
    public static SlackCard Compose(string subjectType, Guid subjectId, string? propertyCode, string? propertyName, string sharedBy, string? note, string baseUrl, DateTime nowUtc)
    {
        var (word, path) = Records[subjectType];
        var headline = $"A colleague shared {word}.";
        var reference = $"{subjectType[..2]}-{subjectId.ToString("N")[..8].ToUpperInvariant()}";
        var fields = new List<string>();
        if (propertyCode is not null) fields.Add($"*Property:* {Escape(propertyName ?? propertyCode)} ({Escape(propertyCode)})");
        fields.Add($"*Reference:* {reference}");
        fields.Add($"*Shared by:* {Escape(sharedBy)}");
        if (note?.Trim() is { Length: > 0 } words) fields.Add($"*Note:* {Escape(words)}");

        var blocks = new object[]
        {
            new { type = "header", text = new { type = "plain_text", text = $"Campus One | {headline}" } },
            new { type = "section", text = new { type = "mrkdwn", text = string.Join("\n", fields) } },
            new { type = "context", elements = new object[] { new { type = "mrkdwn", text = $"As of {nowUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC. Details are in Campus One." } } },
            new { type = "actions", elements = new object[] { new { type = "button", action_id = SlackActionIds.Open, text = new { type = "plain_text", text = "Open" }, url = baseUrl.TrimEnd('/') + path + subjectId.ToString("D") } } },
        };
        return new SlackCard($"{headline} {reference}", JsonSerializer.Serialize(blocks));
    }
}
