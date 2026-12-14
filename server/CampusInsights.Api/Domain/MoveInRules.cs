namespace CampusInsights.Api.Domain;

/// <summary>Starting values for move-in (Campus Living CL8). Untuned; listed in docs/kpi-fixtures.md section 44.</summary>
public static class MoveInParameters
{
    /// <summary>How long the loading zone is held for a booked arrival, from the slot's start.</summary>
    public const int LoadingMinutes = 30;
    public const int MaxNoteLength = 200;
    public const int MinReferenceLength = 4;
    public const int MaxReferenceLength = 24;
}

public static class ReadinessKinds
{
    public const string Task = "TASK", Document = "DOCUMENT", Insurance = "INSURANCE", Guarantor = "GUARANTOR";
}

public static class ReadinessStatuses
{
    public const string NotStarted = "NOT_STARTED", Started = "STARTED", Submitted = "SUBMITTED", Verified = "VERIFIED";

    /// <summary>Submitted by the resident or verified by staff. Started (a hand-off still open) is not done.</summary>
    public static bool IsDone(string status) => status is Submitted or Verified;
}

public static class ReadinessActions
{
    /// <summary>Open the hand-off (a document only).</summary>
    public const string Start = "START";
    /// <summary>Mark a task done, or bring a document back from the simulated portal.</summary>
    public const string Complete = "COMPLETE";
    /// <summary>Give the reference code for an insurance policy or a guarantor.</summary>
    public const string Reference = "REFERENCE";
    /// <summary>Take it back to not started (never once staff have verified it).</summary>
    public const string Reset = "RESET";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Start, Complete, Reference, Reset };
}

/// <summary>One thing on the readiness checklist. <see cref="Group"/> is TASKS, DOCUMENTS or INSURANCE and decides which page lists it.</summary>
public sealed record ReadinessItem(string Code, string Group, string Kind, string Label, string Why, bool Required);

public sealed record ReadinessProgress(int Done, int Total, int? Percent)
{
    public bool Ready => Total > 0 && Done == Total;
}

/// <summary>The result of a resident action on an item: the new status and reference code, or a reason it cannot be done.</summary>
public sealed record ReadinessStep(bool Ok, string Status, string? Reference, string? Reason)
{
    public static ReadinessStep Done(string status, string? reference) => new(true, status, reference, null);
    public static ReadinessStep No(string reason) => new(false, "", null, reason);
}

/// <summary>
/// The readiness checklist (plan CL8), pure. The catalogue is data; documents and signatures are a hand-off to a simulated portal that stands in for the property management system, and
/// insurance and guarantor status is a reference code only (never a document). Progress is a ratio of counts: required items done over required items, and no value when nothing is required.
/// </summary>
public static class ReadinessRules
{
    public const string GroupTasks = "TASKS", GroupDocuments = "DOCUMENTS", GroupInsurance = "INSURANCE";

    public static readonly IReadOnlyList<(string Code, string Label)> Groups =
    [
        (GroupTasks, "To do"),
        (GroupDocuments, "Documents and signatures"),
        (GroupInsurance, "Insurance and guarantor"),
    ];

    public static readonly IReadOnlyList<ReadinessItem> Items =
    [
        new("confirm-details", GroupTasks, ReadinessKinds.Task, "Confirm your contact details", "So the building can reach you about move-in.", true),
        new("emergency-contact", GroupTasks, ReadinessKinds.Task, "Add an emergency contact", "Someone to call if the building ever needs to reach family.", true),
        new("read-handbook", GroupTasks, ReadinessKinds.Task, "Read the community handbook", "Quiet hours, guests, trash and the rules that keep the building pleasant.", true),
        new("lease-signature", GroupDocuments, ReadinessKinds.Document, "Lease signature", "Your lease is signed in the leasing portal. Campus Living never signs for you.", true),
        new("payment-setup", GroupDocuments, ReadinessKinds.Document, "First payment set up", "Set up how you will pay in the payments portal. Campus Living never moves money.", true),
        new("student-status", GroupDocuments, ReadinessKinds.Document, "Enrolment letter", "Optional: lets the building confirm you are enrolled.", false),
        new("renters-insurance", GroupInsurance, ReadinessKinds.Insurance, "Renter insurance", "Give your policy reference code. Only the code is kept, never the policy.", true),
        new("guarantor", GroupInsurance, ReadinessKinds.Guarantor, "Guarantor", "Give the reference code your guarantor was sent. Only the code is kept.", true),
    ];

    public static ReadinessItem? Find(string code) => Items.FirstOrDefault(i => i.Code == code);

    /// <summary>The actions a resident may take on an item in a status (the client offers only these).</summary>
    public static IReadOnlyList<string> Allowed(ReadinessItem item, string status)
    {
        if (status == ReadinessStatuses.Verified) return [];
        var list = new List<string>();
        switch (item.Kind)
        {
            case ReadinessKinds.Task:
                if (status == ReadinessStatuses.NotStarted) list.Add(ReadinessActions.Complete);
                break;
            case ReadinessKinds.Document:
                if (status == ReadinessStatuses.NotStarted) list.Add(ReadinessActions.Start);
                else if (status == ReadinessStatuses.Started) list.Add(ReadinessActions.Complete);
                break;
            default:
                list.Add(ReadinessActions.Reference);
                break;
        }
        if (status != ReadinessStatuses.NotStarted) list.Add(ReadinessActions.Reset);
        return list;
    }

    /// <summary>A reference code is letters, digits and hyphens, four to twenty-four long: a code, never a document number pasted in full or a sentence.</summary>
    public static bool ValidReference(string? code) =>
        code is { Length: >= MoveInParameters.MinReferenceLength and <= MoveInParameters.MaxReferenceLength } && code.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    /// <summary>
    /// Applies one action. <paramref name="receipt"/> is the simulated portal's receipt code, made by the caller (it is random), used when a document comes back signed.
    /// </summary>
    public static ReadinessStep Apply(ReadinessItem item, string status, string action, string? reference, string receipt)
    {
        if (!Allowed(item, status).Contains(action)) return ReadinessStep.No(status == ReadinessStatuses.Verified ? "Staff have verified this item, so it cannot be changed here." : "That is not possible for this item now.");
        switch (action)
        {
            case ReadinessActions.Start: return ReadinessStep.Done(ReadinessStatuses.Started, null);
            case ReadinessActions.Complete:
                return ReadinessStep.Done(ReadinessStatuses.Submitted, item.Kind == ReadinessKinds.Document ? receipt : null);
            case ReadinessActions.Reference:
                var trimmed = reference?.Trim().ToUpperInvariant();
                return ValidReference(trimmed)
                    ? ReadinessStep.Done(ReadinessStatuses.Submitted, trimmed)
                    : ReadinessStep.No("Use four to twenty-four letters, digits or hyphens.");
            default: return ReadinessStep.Done(ReadinessStatuses.NotStarted, null);
        }
    }

    /// <summary>Required items done over required items, as whole percent rounded half away from zero. No value when nothing is required (never 0).</summary>
    public static ReadinessProgress Progress(IReadOnlyDictionary<string, string> statusByItem)
    {
        var required = Items.Where(i => i.Required).ToList();
        var done = required.Count(i => statusByItem.TryGetValue(i.Code, out var s) && ReadinessStatuses.IsDone(s));
        return new ReadinessProgress(done, required.Count, required.Count == 0 ? null : (int)Math.Round(100m * done / required.Count, MidpointRounding.AwayFromZero));
    }
}

/// <summary>Inspection areas, conditions and the bundled sample photos (decision D4: a picker of sample codes, never an upload).</summary>
public static class InspectionCatalog
{
    public const string Ok = "OK", Defect = "DEFECT";

    public static readonly IReadOnlyList<(string Code, string Label)> Areas =
    [
        ("entry-door", "Entry door and lock"), ("walls-floor", "Walls and floor"), ("windows", "Windows and blinds"), ("bedroom", "Bedroom and closet"),
        ("bathroom", "Bathroom"), ("kitchen", "Kitchen"), ("appliances", "Appliances"), ("lights-power", "Lights and outlets"),
    ];

    public static readonly IReadOnlyList<(string Code, string Label)> SamplePhotos =
    [
        ("SAMPLE-SCUFF", "Scuff or mark"), ("SAMPLE-STAIN", "Stain"), ("SAMPLE-CRACK", "Crack or chip"), ("SAMPLE-LEAK", "Leak or damp"), ("SAMPLE-BROKEN", "Broken or loose"), ("SAMPLE-CLEAN", "Needs cleaning"),
    ];

    public static bool KnownArea(string code) => Areas.Any(a => a.Code == code);

    /// <summary>The field and message of the first problem with an answer, or null when it is acceptable.</summary>
    public static (string Field, string Message)? Check(string area, string? condition, string? note, string? photo)
    {
        if (!KnownArea(area)) return ("area", "Unknown area.");
        if (condition is not (Ok or Defect)) return ("condition", "Use OK or DEFECT.");
        var n = note?.Trim();
        if (n is { Length: > MoveInParameters.MaxNoteLength }) return ("note", $"Keep the note to {MoveInParameters.MaxNoteLength} characters.");
        if (n is not null && n.Any(char.IsControl)) return ("note", "The note cannot hold control characters.");
        if (photo is not null && !SamplePhotos.Any(p => p.Code == photo)) return ("photoCode", "Pick one of the sample photos.");
        if (condition == Defect && (n is null || n.Length < 3)) return ("note", "Say what is wrong in a few words.");
        return null;
    }

    /// <summary>Every area has an answer. Only then may the inspection be submitted.</summary>
    public static bool Complete(IEnumerable<string> answeredAreas) => Areas.All(a => answeredAreas.Contains(a.Code));
}

/// <summary>Arrival slots and the fast-pass code, pure.</summary>
public static class ArrivalRules
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static int Remaining(int capacity, int booked) => Math.Max(0, capacity - booked);

    /// <summary>A fast-pass code from random bytes: FP- and six letters or digits that cannot be misread (no 0, 1, I or O). It is a business code that means nothing outside its booking.</summary>
    public static string PassCode(ReadOnlySpan<byte> random)
    {
        var chars = new char[6];
        for (var i = 0; i < 6; i++) chars[i] = Alphabet[random[i % random.Length] % Alphabet.Length];
        return "FP-" + new string(chars);
    }

    /// <summary>A receipt for the simulated portal: SIM- and six characters. It proves nothing outside the demonstration.</summary>
    public static string Receipt(ReadOnlySpan<byte> random) => "SIM-" + PassCode(random)[3..];
}
