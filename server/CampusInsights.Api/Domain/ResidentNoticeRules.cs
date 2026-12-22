namespace CampusInsights.Api.Domain;

public sealed record NoticePart(string Code, string Label);

/// <summary>A notice type: a fixed opening sentence and the parts that must be filled in (RES-01).</summary>
public sealed record NoticeTemplate(string Code, string Label, string Title, string Opening, IReadOnlyList<NoticePart> Parts, string CategoryCode);

/// <summary>
/// Resident and family notices (collaboration C6, RES-01..05). Pure. Staff fill in parts; the server writes the text, so a required part cannot be removed.
/// Audiences are places or a lease phase, never a personal characteristic.
/// </summary>
public static class ResidentNoticeRules
{
    public const string Pending = "PENDING";
    public const string Published = "PUBLISHED";
    public const string Returned = "RETURNED";
    public const string Withdrawn = "WITHDRAWN";

    /// <summary>Starting values, untuned. The body matches the resident store's limit.</summary>
    public const int MaxPart = 120, MaxBody = 400;

    public const string FamilyNote = "Only a notice for the whole property can also be shown to families.";

    public static readonly IReadOnlyList<string> Audiences = [ResidentAudiences.Unit, ResidentAudiences.Building, ResidentAudiences.Phase, ResidentAudiences.Property];

    private static NoticeTemplate T(string code, string label, string title, string opening, string category, params (string Code, string Label)[] parts) =>
        new(code, label, title, opening, parts.Select(p => new NoticePart(p.Code, p.Label)).ToList(), category);

    public static readonly IReadOnlyList<NoticeTemplate> Templates =
    [
        T("ENTRY", "Entry", "Someone needs to come in", "Staff or a repairer will need to enter.", "SERVICE", ("WHEN", "When"), ("WHY", "Why"), ("WHO", "Who will come")),
        T("OUTAGE", "Outage", "A service will be off", "A service will be interrupted.", "SERVICE", ("WHAT", "What is off"), ("WHEN", "From and until"), ("MEANWHILE", "What to do meanwhile")),
        T("MOVEIN", "Move-in", "About your move-in", "Please read this before you move in.", "SERVICE", ("WHAT", "What changes"), ("WHEN", "When"), ("DO", "What to do")),
        T("DEPOSIT", "Deposit", "About your deposit", "This is about your deposit.", "ACTION", ("WHAT", "What happens"), ("WHEN", "By when"), ("DO", "What to do")),
        T("RENEWAL", "Renewal", "About your renewal", "This is about renewing your lease.", "ACTION", ("WHAT", "What is offered"), ("WHEN", "Answer by"), ("DO", "How to answer")),
        T("INCIDENT", "Incident", "An incident at your building", "Something is affecting your building. In an emergency call the emergency services first.", "URGENT", ("WHAT", "What is happening"), ("DO", "What to do"), ("NEXT", "When you will hear more")),
    ];

    public static NoticeTemplate? Find(string? code) => Templates.FirstOrDefault(t => t.Code == code);

    /// <summary>The template code a resident update is stored under.</summary>
    public static string TouchpointCode(string code) => "COMPOSED_" + code;

    /// <summary>The text a resident reads: the opening, then each part under its label.</summary>
    public static string Compose(NoticeTemplate template, IReadOnlyDictionary<string, string> parts) =>
        string.Join(" ", new[] { template.Opening }.Concat(template.Parts.Select(p => $"{p.Label}: {parts[p.Code].Trim().TrimEnd('.')}.")));

    /// <summary>The residents a notice reaches: a place or a lease phase, inside one property.</summary>
    public static IReadOnlyList<AudienceMember> Receivers(IEnumerable<AudienceMember> property, string kind, string? code)
    {
        var c = code?.Trim() ?? "";
        bool Same(string a) => string.Equals(a, c, StringComparison.OrdinalIgnoreCase);
        return property.Where(m => kind switch
        {
            ResidentAudiences.Unit => Same(m.UnitCode),
            ResidentAudiences.Building => Same(m.BuildingCode),
            ResidentAudiences.Phase => Same(m.Stage),
            _ => true,
        }).ToList();
    }

    public static string? Problem(string? templateCode, string? audienceKind, string? audienceCode, IReadOnlyDictionary<string, string>? parts, bool familyCopy)
    {
        if (Find(templateCode) is not { } template) return "Choose a kind of notice.";
        if (audienceKind is null || !Audiences.Contains(audienceKind)) return "Choose who it is for.";
        if (ResidentAudiences.NeedsCode(audienceKind))
        {
            var code = audienceCode?.Trim();
            if (string.IsNullOrEmpty(code) || code.Length > 40) return "Name the unit, building or lease phase.";
            if (audienceKind == ResidentAudiences.Phase && !LivingStages.IsStage(code)) return "Use a lease phase code such as DAILY.";
        }
        if (familyCopy && audienceKind != ResidentAudiences.Property) return FamilyNote;
        foreach (var p in template.Parts)
            if (parts is null || !parts.TryGetValue(p.Code, out var text) || text.Trim() is not { Length: > 0 and <= MaxPart }) return $"Fill in \"{p.Label}\" in up to {MaxPart} characters.";
        return Compose(template, parts!).Length <= MaxBody ? null : $"Shorten the parts: the notice is longer than {MaxBody} characters.";
    }
}
