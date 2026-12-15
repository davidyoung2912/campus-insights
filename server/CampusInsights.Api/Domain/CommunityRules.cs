namespace CampusInsights.Api.Domain;

/// <summary>Starting values for the household pages (Campus Living CL10). Untuned; listed in docs/kpi-fixtures.md section 44c.</summary>
public static class CommunityParameters
{
    public const int MaxIntro = 120, MaxInterests = 4;
}

public sealed record HouseholdOption(string Code, string Label);
public sealed record AgreementTopic(string Code, string Label, IReadOnlyList<HouseholdOption> Options);
public sealed record ChoreKind(string Code, string Label);

/// <summary>
/// The household pages (plan CL10), pure. Sharing is the member's own choice and shows a first name, a short intro and interest codes only. The agreement is the household's own
/// understanding in fixed topics and options (never free text, never a lease term); a new version needs everyone to confirm again. The chore rota is worked out from the week and the
/// member order, so nothing is stored but the done marks.
/// </summary>
public static class HouseholdRules
{
    public static readonly IReadOnlyList<HouseholdOption> Interests =
    [
        new("MUSIC", "Music"), new("SPORT", "Sport"), new("GAMING", "Gaming"), new("COOKING", "Cooking"), new("FILM", "Film"),
        new("OUTDOORS", "The outdoors"), new("STUDY_GROUP", "Study groups"), new("EARLY_BIRD", "Early riser"), new("NIGHT_OWL", "Night owl"), new("QUIET_HOME", "Quiet at home"),
    ];

    public static readonly IReadOnlyList<AgreementTopic> Topics =
    [
        new("QUIET", "Quiet hours start", [new("21", "9 pm"), new("22", "10 pm"), new("23", "11 pm"), new("00", "Midnight")]),
        new("GUESTS", "Overnight guests", [new("0", "None"), new("1", "One night a week"), new("2", "Two nights a week"), new("ASK", "Ask first")]),
        new("CLEANING", "Shared spaces", [new("ROTA", "Take turns on the rota"), new("OWN", "Everyone cleans up after themselves"), new("SPLIT", "Split by area")]),
        new("FOOD", "Food and supplies", [new("SHARE", "Share staples"), new("LABEL", "Label what is yours"), new("SEPARATE", "Keep everything separate")]),
    ];

    public static readonly IReadOnlyList<ChoreKind> Chores =
        [new("KITCHEN", "Kitchen and dishes"), new("BATHROOM", "Bathroom"), new("RUBBISH", "Rubbish and recycling"), new("FLOORS", "Floors")];

    public const string AgreementNote = "This is your household's own understanding of how you will live together. It is not part of anyone's lease and the property is not a party to it. Changing it asks everyone to confirm again.";
    public const string SharingNote = "You choose what your roommates see: a first name, a short intro and a few interests. Nothing else is shared, and you can stop sharing at any time.";
    public const string ChoreNote = "The rota turns by week so everyone does each chore in turn. Marking a chore done tells your household; it is not checked and nothing is scored.";

    /// <summary>Someone who has not shared shows as "Roommate N", N being their place in the household.</summary>
    public static string DisplayName(string firstName, bool shared, int position) => shared ? firstName : $"Roommate {position}";

    public static (string Field, string Message)? CheckSharing(string? intro, IReadOnlyList<string>? interests)
    {
        var text = intro?.Trim() ?? "";
        if (text.Length > CommunityParameters.MaxIntro) return ("intro", $"Keep your intro to {CommunityParameters.MaxIntro} characters.");
        if (text.Length > 0 && !RequestRules.PlainText(text)) return ("intro", "Use plain words only: no web or email addresses.");
        var list = interests ?? [];
        if (list.Count > CommunityParameters.MaxInterests) return ("interests", $"Pick at most {CommunityParameters.MaxInterests} interests.");
        if (list.Distinct().Count() != list.Count || list.Any(i => Interests.All(o => o.Code != i))) return ("interests", "Pick interests from the list, each once.");
        return null;
    }

    /// <summary>Every topic exactly once with one of its own options.</summary>
    public static (string Field, string Message)? CheckChoices(IReadOnlyList<(string Topic, string Option)>? choices)
    {
        var list = choices ?? [];
        if (list.Count != Topics.Count || list.Select(c => c.Topic).Distinct().Count() != Topics.Count) return ("choices", "Choose one option for every topic.");
        foreach (var c in list)
        {
            var topic = Topics.FirstOrDefault(t => t.Code == c.Topic);
            if (topic is null || topic.Options.All(o => o.Code != c.Option)) return ("choices", "Pick an option from the list for each topic.");
        }
        return null;
    }

    public static string Encode(IReadOnlyList<(string Topic, string Option)> choices) =>
        string.Join(',', Topics.Select(t => $"{t.Code}={choices.First(c => c.Topic == t.Code).Option}"));

    public static IReadOnlyList<(string Topic, string Option)> Decode(string text) =>
        text.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2)).Where(p => p.Length == 2).Select(p => (p[0], p[1])).ToList();

    public static IReadOnlyList<string> SplitInterests(string? codes) =>
        (codes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(c => Interests.Any(o => o.Code == c)).ToList();

    /// <summary>NONE with no version, IN_FORCE when every member has confirmed the current version, else WAITING.</summary>
    public static string AgreementStatus(bool hasVersion, int confirmed, int members) =>
        !hasVersion ? "NONE" : members > 0 && confirmed >= members ? "IN_FORCE" : "WAITING";

    /// <summary>The Monday on or before a date.</summary>
    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    /// <summary>The member (by position, 0-based) who has a chore this week: the rota turns one place each week.</summary>
    public static int Assignee(int choreIndex, DateOnly weekStart, int members) =>
        members <= 0 ? -1 : (int)(((choreIndex + weekStart.DayNumber / 7L) % members + members) % members);
}
