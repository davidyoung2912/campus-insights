namespace CampusInsights.Api.Domain;

/// <summary>Saved answers, search and earlier cases (collaboration C10, KNW and MEM-02). Pure checks and word matching; who may read a hit is the data layer's job.</summary>
public static class KnowledgeRules
{
    public const string Current = "CURRENT";
    public const string Retired = "RETIRED";

    public const string FromScratch = "SCRATCH";
    public const string FromQuestion = "FIGURE_QUESTION";
    public const string FromCase = "CASE";
    public static readonly IReadOnlyList<string> Sources = [FromScratch, FromQuestion, FromCase];

    /// <summary>Starting values, untuned.</summary>
    public const int MaxTitle = 120, MaxQuestion = 300, MaxAnswer = 1500, DefaultReviewDays = 180, MaxReviewDays = 730;
    public const int MinQueryLength = 3, MaxQueryLength = 100, MaxWords = 6, MaxHits = 25, MaxEarlier = 5, MaxSeenBefore = 5;

    private static readonly HashSet<string> Common = new(StringComparer.Ordinal)
    {
        "the", "and", "for", "are", "was", "were", "with", "that", "this", "what", "why", "how", "when", "who", "does", "did", "can", "our", "not", "has", "have", "from", "about", "into", "its", "you", "they",
    };

    /// <summary>The words worth matching: lower case, three characters or more, common words left out, at most <see cref="MaxWords"/>.</summary>
    public static IReadOnlyList<string> Words(string? text) =>
        (text ?? "").ToLowerInvariant()
            .Split([' ', '\t', '\r', '\n', '.', ',', ';', ':', '?', '!', '(', ')', '"', '\'', '/'], StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= MinQueryLength && !Common.Contains(w))
            .Distinct().Take(MaxWords).ToList();

    /// <summary>A word as a LIKE pattern, with the wildcards in it escaped by a backslash.</summary>
    public static string Like(string word) => "%" + word.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[") + "%";

    /// <summary>How many of the words the text holds.</summary>
    public static int Score(IReadOnlyList<string> words, string? text) =>
        text is null ? 0 : words.Count(w => text.Contains(w, StringComparison.OrdinalIgnoreCase));

    /// <summary>A company-wide answer has no property; one tied to a playbook step is company-wide.</summary>
    public static string? Problem(string? title, string? question, string? answer, string? dutyCode, DateOnly review, DateOnly today) =>
        title?.Trim() is not { Length: > 0 and <= MaxTitle } ? $"Give a title of up to {MaxTitle} characters."
        : question?.Trim() is not { Length: > 0 and <= MaxQuestion } ? $"Write the question in up to {MaxQuestion} characters."
        : answer?.Trim() is not { Length: > 0 and <= MaxAnswer } ? $"Write the answer in up to {MaxAnswer} characters."
        : dutyCode is not null && !ResponsibilityRules.IsDuty(dutyCode) ? "Choose a duty from the list."
        : review <= today ? "Choose a review date after today."
        : review.DayNumber - today.DayNumber > MaxReviewDays ? $"Choose a review date within {MaxReviewDays} days."
        : null;

    public static bool ReviewDue(DateOnly review, DateOnly today) => review <= today;

    /// <summary>A short piece of a text around the first word found, for a search hit.</summary>
    public static string Snippet(IReadOnlyList<string> words, string text, int length = 160)
    {
        if (text.Length <= length) return text;
        var at = words.Select(w => text.IndexOf(w, StringComparison.OrdinalIgnoreCase)).Where(i => i >= 0).DefaultIfEmpty(0).Min();
        var start = Math.Clamp(at - length / 4, 0, text.Length - length);
        return (start > 0 ? "…" : "") + text.Substring(start, length).Trim() + (start + length < text.Length ? "…" : "");
    }

    /// <summary>
    /// How alike an earlier case is (MEM-02): the same starting template counts most, then a shared kind of linked record, then the same property. Nought means not alike.
    /// </summary>
    public static int SeenBefore(bool sameTemplate, bool sharedLinkType, bool sameProperty, int wordsShared) =>
        sameTemplate || wordsShared >= 2 ? (sameTemplate ? 6 : 0) + Math.Min(wordsShared, 3) + (sharedLinkType ? 1 : 0) + (sameProperty ? 1 : 0) : 0;
}
