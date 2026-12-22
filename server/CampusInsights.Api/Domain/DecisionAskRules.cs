namespace CampusInsights.Api.Domain;

/// <summary>Decision requests and committee votes (collaboration C8, DEC-01 to DEC-07). A request changes no record; it asks for a choice and keeps how it was made.</summary>
public static class DecisionAskRules
{
    public const string Open = "OPEN";
    public const string Returned = "RETURNED";
    public const string Decided = "DECIDED";
    public const string Withdrawn = "WITHDRAWN";

    public const string Consulted = "CONSULTED";
    public const string Voter = "VOTER";

    public const string Agree = "AGREE";
    public const string Disagree = "DISAGREE";
    public const string NoView = "NO_VIEW";
    public const string Vote = "VOTE";
    public const string Abstain = "ABSTAIN";

    public static readonly IReadOnlyList<string> Outcomes = ["AS_EXPECTED", "PARTLY", "NOT", "TOO_EARLY"];

    // Starting values, untuned (docs/collaboration-c8-plan.md).
    public const int MinOptions = 2;
    public const int MaxOptions = 5;
    public const int MaxOption = 120;
    public const int MaxTitle = 160;
    public const int MaxQuestion = 500;
    public const int MaxNote = 400;
    public const int MaxReason = 600;
    public const int MinVoters = 3;
    public const int MaxPeople = 12;
    public const int RespondDaysBefore = 2;

    public sealed record Draft(string? Title, string? Question, IReadOnlyList<string>? Options, int? RecommendedOption, string? Recommendation,
        Guid? DeciderId, IReadOnlyList<Guid>? ConsultedIds, IReadOnlyList<Guid>? VoterIds, bool IsCommittee, DateOnly? NeededBy, DateOnly? ReviewDate);

    public static IReadOnlyDictionary<string, string> Problems(Draft d, Guid requester, DateOnly today)
    {
        var e = new Dictionary<string, string>();
        if (d.Title?.Trim() is not { Length: > 0 and <= MaxTitle }) e["title"] = $"Give a title of at most {MaxTitle} characters.";
        if (d.Question?.Trim() is not { Length: > 0 and <= MaxQuestion }) e["question"] = $"Ask the question in at most {MaxQuestion} characters.";
        var options = d.Options?.Select(o => o?.Trim() ?? "").ToList() ?? [];
        if (options.Count is < MinOptions or > MaxOptions) e["options"] = $"Give {MinOptions} to {MaxOptions} options.";
        else if (options.Any(o => o.Length is 0 or > MaxOption || o.Contains('\n'))) e["options"] = $"Each option is one line of at most {MaxOption} characters.";
        else if (options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Count) e["options"] = "Each option must differ.";
        if (d.RecommendedOption is not { } r || r < 1 || r > options.Count) e["recommendedOption"] = "Recommend one of the options.";
        if (d.Recommendation?.Trim() is { Length: > MaxQuestion }) e["recommendation"] = $"Keep the reason to {MaxQuestion} characters.";
        if (d.DeciderId is not { } decider) e["deciderId"] = "Name who decides.";
        else if (decider == requester) e["deciderId"] = "You cannot decide your own request.";
        if (d.NeededBy is not { } by) e["neededBy"] = "Say by when a decision is needed.";
        else if (by < today) e["neededBy"] = "The date cannot be in the past.";
        else if (d.ReviewDate is { } review && review <= by) e["reviewDate"] = "Review after the date it is needed.";
        var people = (d.IsCommittee ? d.VoterIds : d.ConsultedIds) ?? [];
        var key = d.IsCommittee ? "voterIds" : "consultedIds";
        if (people.Count > MaxPeople) e[key] = $"At most {MaxPeople} people.";
        else if (people.Distinct().Count() != people.Count) e[key] = "Name each person once.";
        else if (people.Contains(requester) || (d.DeciderId is { } x && people.Contains(x))) e[key] = "The requester and the decider are not listed here.";
        else if (d.IsCommittee && people.Count < MinVoters) e[key] = $"A committee has at least {MinVoters} voters.";
        return e;
    }

    /// <summary>Consulted people and voters answer before the decision is needed, never before today.</summary>
    public static DateOnly RespondBy(DateOnly neededBy, DateOnly today)
    {
        var by = neededBy.AddDays(-RespondDaysBefore);
        return by < today ? today : by;
    }

    public static int VotesNeeded(int voters) => voters / 2 + 1;

    /// <summary>Why the request cannot be decided yet, or null. Silence from a consulted person never blocks.</summary>
    public static string? CannotDecide(string status, bool isCommittee, int voters, int votesIn) =>
        status == Returned ? "It was returned with a question that is not yet answered."
        : status != Open ? "It is closed."
        : isCommittee && votesIn < VotesNeeded(voters) ? $"It needs {VotesNeeded(voters)} of {voters} votes first."
        : null;

    public static bool ValidResponse(string role, string? response, int? option, int options) => role == Voter
        ? (response == Abstain && option is null) || (response == Vote && option >= 1 && option <= options)
        : response is Agree or Disagree or NoView && (option is null || (option >= 1 && option <= options));
}

/// <summary>When an approval is due and what waits on it (DEC-03). The days are starting values, untuned.</summary>
public static class ApprovalTiming
{
    public static int DueDays(string kind) => kind switch { "RATE_CHANGE" => 3, "WRITE_OFF" => 5, "REPORT" => 5, "STAGE_GATE" => 7, "SNAPSHOT" => 3, _ => 5 };

    public static string Waiting(string kind) => kind switch
    {
        "RATE_CHANGE" => "The new rate is not used until this is decided.",
        "WRITE_OFF" => "The balance stays on the account until this is decided.",
        "REPORT" => "The report cannot be sent until this is decided.",
        "STAGE_GATE" => "The project stays at its current stage until this is decided.",
        "SNAPSHOT" => "The snapshot stays a draft until this is decided.",
        "DECISION_REQUEST" => "The person who asked is waiting for your choice.",
        _ => "The work stays open until this is decided.",
    };
}
