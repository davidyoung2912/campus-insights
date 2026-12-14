using System.Text.Json;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Mycroft.Findings;

/// <summary>One policy line of a rule version's audience policy: who (by role), in what class, from what severity, with what view template.</summary>
public sealed record AudienceEntry(IReadOnlyList<string> Roles, string ClassCode, string MinimumSeverity, string? ViewTemplate);

/// <summary>A person who holds one of the roles, is in scope for the finding's property and holds the permissions its evidence needs. The key is internal.</summary>
public sealed record AudienceCandidate(long UserKey, string RoleCode);

/// <summary>A person chosen for a finding, with the class they receive it in. The key is internal and never serialized.</summary>
public sealed record AudienceMember(long UserKey, string RoleCode, string ClassCode, string? ViewTemplate);

/// <summary>
/// Audience resolution (plan 6.4), pure. The rule version's policy picks roles by class and minimum severity; the store narrows the people to those in scope with the permission the evidence
/// needs; this ranks them. Persona alone never grants access: a role with no candidate gets nobody. A person who qualifies in more than one class gets the strongest.
/// </summary>
public static class AudienceRules
{
    public const string Owner = "OWNER";
    public const string Action = "ACTION";
    public const string Inform = "INFORM";
    public const string Escalate = "ESCALATE";

    /// <summary>Strongest first.</summary>
    private static readonly string[] ClassOrder = [Owner, Escalate, Action, Inform];

    public static IReadOnlyList<AudienceEntry> Parse(string json)
    {
        var entries = new List<AudienceEntry>();
        var root = ParameterJson.Root(json);
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("policies", out var list) || list.ValueKind != JsonValueKind.Array) return entries;
        foreach (var p in list.EnumerateArray())
        {
            if (p.ValueKind != JsonValueKind.Object) continue;
            var roles = ParameterJson.Strings(p, "roles", []);
            var cls = p.TryGetProperty("class", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString()! : "";
            var min = p.TryGetProperty("minimumSeverity", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString()! : "";
            var view = p.TryGetProperty("view", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            if (roles.Count == 0 || Array.IndexOf(ClassOrder, cls) < 0 || !SeverityLadder.IsValid(min)) continue; // a malformed line addresses nobody
            entries.Add(new AudienceEntry(roles, cls, min, view));
        }
        return entries;
    }

    /// <summary>The roles whose policy line the finding's severity reaches: what the store looks people up by.</summary>
    public static IReadOnlyList<string> RolesFor(IReadOnlyList<AudienceEntry> policy, string severity) =>
        policy.Where(e => SeverityLadder.AtLeast(severity, e.MinimumSeverity)).SelectMany(e => e.Roles).Distinct(StringComparer.Ordinal).ToList();

    public static IReadOnlyList<AudienceMember> Resolve(IReadOnlyList<AudienceEntry> policy, string severity, IReadOnlyList<AudienceCandidate> candidates)
    {
        var chosen = new Dictionary<long, AudienceMember>();
        foreach (var entry in policy.Where(e => SeverityLadder.AtLeast(severity, e.MinimumSeverity)))
            foreach (var c in candidates.Where(c => entry.Roles.Contains(c.RoleCode)).OrderBy(c => c.UserKey))
            {
                var member = new AudienceMember(c.UserKey, c.RoleCode, entry.ClassCode, entry.ViewTemplate);
                if (!chosen.TryGetValue(c.UserKey, out var have) || Array.IndexOf(ClassOrder, member.ClassCode) < Array.IndexOf(ClassOrder, have.ClassCode)) chosen[c.UserKey] = member;
            }
        return chosen.Values.OrderBy(m => Array.IndexOf(ClassOrder, m.ClassCode)).ThenBy(m => m.UserKey).ToList();
    }
}
