namespace CampusInsights.Api.Domain;

/// <summary>
/// Pure rules for project stage gates (DEV-006). Gates are passed in order; each is requested, gets evidence (a title and a reference code, never a link), and is decided by someone other than the
/// person who requested it. A gate cannot be approved without evidence.
/// </summary>
public static class StageGates
{
    public const int MaxEvidencePerGate = 12;
    public const int MaxTitleLength = 160;
    public const int MaxReferenceLength = 80;
    public const int MaxNoteLength = 500;

    public static readonly IReadOnlyList<(string Code, string Name)> Gates =
    [
        ("FEASIBILITY", "Feasibility"), ("DESIGN_APPROVAL", "Design approval"), ("CONSTRUCTION_START", "Construction start"), ("COMPLETION", "Completion"),
    ];

    public static string Name(string code) => Gates.FirstOrDefault(g => g.Code == code).Name ?? code;
    public static bool IsGate(string? code) => code is not null && Gates.Any(g => g.Code == code);

    public enum RequestOutcome { Ok, Unknown, AlreadyOpen, OutOfOrder }

    /// <summary>Whether a gate can be requested given the status of the gates already on the project (code to status). A rejected gate can be asked for again; an open or approved one cannot; an earlier gate must be approved first.</summary>
    public static RequestOutcome CanRequest(string code, IReadOnlyDictionary<string, string> existing)
    {
        var index = Gates.ToList().FindIndex(g => g.Code == code);
        if (index < 0) return RequestOutcome.Unknown;
        if (existing.TryGetValue(code, out var status) && status != "REJECTED") return RequestOutcome.AlreadyOpen;
        for (var i = 0; i < index; i++)
            if (!existing.TryGetValue(Gates[i].Code, out var earlier) || earlier != "APPROVED") return RequestOutcome.OutOfOrder;
        return RequestOutcome.Ok;
    }

    public static bool MayDecide(long deciderKey, long requesterKey) => deciderKey != requesterKey;

    /// <summary>The first gate that has not been requested or was rejected, once all earlier ones are approved: what to ask for next. Null when every gate is approved or one is waiting.</summary>
    public static string? NextGate(IReadOnlyDictionary<string, string> existing)
    {
        foreach (var (code, _) in Gates)
        {
            if (!existing.TryGetValue(code, out var s) || s == "REJECTED") return code;
            if (s == "PENDING") return null;
        }
        return null;
    }

    public static IReadOnlyDictionary<string, string> EvidenceProblems(string? title, string? reference)
    {
        var e = new Dictionary<string, string>();
        var t = title?.Trim() ?? "";
        var r = reference?.Trim() ?? "";
        if (t.Length == 0 || t.Length > MaxTitleLength) e["title"] = $"Give a title of 1 to {MaxTitleLength} characters.";
        if (r.Length == 0 || r.Length > MaxReferenceLength) e["referenceCode"] = $"Give a reference code of 1 to {MaxReferenceLength} characters.";
        else if (r.Contains("://") || r.Contains('\\') || r.Contains(' ') && r.Contains('/')) e["referenceCode"] = "Give a document reference code, not a link or a file path.";
        return e;
    }
}
