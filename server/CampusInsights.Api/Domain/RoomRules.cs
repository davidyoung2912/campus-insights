namespace CampusInsights.Api.Domain;

/// <summary>
/// Place pages (collaboration C4, ROM-01..05). A place is a property, region, duty or project; who belongs to it is read from access every time and never stored. Pure.
/// </summary>
public static class RoomRules
{
    public const string Property = "PROPERTY";
    public const string Region = "REGION";
    public const string Duty = "DUTY";
    public const string Project = "PROJECT";

    public static readonly IReadOnlyList<string> Kinds = [Property, Region, Duty, Project];

    public static readonly IReadOnlyList<(string Code, string Label)> ThreadTypes = [("QUESTION", "Question"), ("UPDATE", "Update"), ("IDEA", "Idea"), ("PROBLEM", "Problem")];

    public const int MinTitle = 5;
    public const int MaxTitle = 80;

    /// <summary>ROM-02: no untitled posts.</summary>
    public static string? ThreadProblem(string? type, string? title) =>
        !ThreadTypes.Any(t => t.Code == type) ? "Choose what kind of conversation this is."
        : title?.Trim() is not { Length: >= MinTitle and <= MaxTitle } ? $"Give it a title of {MinTitle} to {MaxTitle} characters."
        : null;

    /// <summary>ROM-05: only a project's page is archived; an archived page is read only.</summary>
    public static bool CanArchive(string kind) => kind == Project;
}
