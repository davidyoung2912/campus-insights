namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Crew field execution (CRW3, docs/campus-ecosystem-plan.md section 7). Pure rules for the work on site: the visit's state (not started, on site, blocked, done), who may work an accepted job,
/// the fixed checklist, material and labour lines, the sample evidence a finished job needs, the fixed exception reasons, and what is still missing before a job can be handed to the property for review.
/// Only the person a job is assigned to works it. Evidence is a sample picker in this demonstration: a code, never a file. The work order itself is never changed. Starting values are named constants and untuned.
/// </summary>
public static class CrewFieldRules
{
    public const int Version = 1;

    /// <summary>The most lines (materials and labour together) on one job. A starting value, untuned.</summary>
    public const int MaxLines = 12;
    /// <summary>The most materials of one kind on one line. A starting value, untuned.</summary>
    public const int MaxMaterialQuantity = 99;
    /// <summary>The most hours on one labour line, in quarter hours. A starting value, untuned.</summary>
    public const decimal MaxLabourHours = 12m;

    public const string NotStarted = "NOT_STARTED", Arrived = "ARRIVED", Blocked = "BLOCKED", Completed = "COMPLETED";
    public const string Material = "MATERIAL", Labour = "LABOUR";

    public static readonly IReadOnlyList<string> ChecklistItems = ["SAFE", "SCOPE", "DONE", "TESTED", "CLEAN"];
    public static readonly IReadOnlyList<string> ExceptionReasons = ["NO_ACCESS", "WRONG_SCOPE", "PARTS_DELAY", "UNSAFE"];
    public static readonly IReadOnlyList<string> Materials = ["FILTER", "FIXTURE", "FASTENERS", "SEALANT", "PAINT", "SMALL_PART", "LARGE_PART", "OTHER"];
    public static readonly IReadOnlyList<string> Samples = ["BEFORE_WIDE", "BEFORE_CLOSE", "AFTER_WIDE", "AFTER_CLOSE", "PART_LABEL"];

    public static string ChecklistTitle(string code) => code switch
    {
        "SAFE" => "Area made safe", "SCOPE" => "Scope confirmed on site", "DONE" => "Work done as described", "TESTED" => "Result tested", "CLEAN" => "Area cleaned up", _ => code,
    };

    public static string ExceptionTitle(string code) => code switch
    {
        "NO_ACCESS" => "No access to the place", "WRONG_SCOPE" => "The work is not what was described", "PARTS_DELAY" => "Parts are delayed", "UNSAFE" => "The place is not safe to work in", _ => code,
    };

    public static string MaterialTitle(string code) => code switch
    {
        "FILTER" => "Filter", "FIXTURE" => "Fixture", "FASTENERS" => "Fasteners", "SEALANT" => "Sealant", "PAINT" => "Paint", "SMALL_PART" => "Small part", "LARGE_PART" => "Large part", "OTHER" => "Other material", _ => code,
    };

    public static string SampleTitle(string code) => code switch
    {
        "BEFORE_WIDE" => "Before, wide view", "BEFORE_CLOSE" => "Before, close up", "AFTER_WIDE" => "After, wide view", "AFTER_CLOSE" => "After, close up", "PART_LABEL" => "Part label", _ => code,
    };

    public static string StateLabel(string state) => state switch
    {
        NotStarted => "Not started", Arrived => "On site", Blocked => "Blocked", Completed => "Done, waiting for the property to review", _ => state,
    };

    public static string FieldLabel(string state, string? exceptionCode) =>
        state == Blocked && exceptionCode is not null ? $"Blocked: {ExceptionTitle(exceptionCode).ToLowerInvariant()}" : StateLabel(state);

    public static bool IsChecklistItem(string? code) => code is not null && ChecklistItems.Contains(code);
    public static bool IsExceptionReason(string? code) => code is not null && ExceptionReasons.Contains(code);
    public static bool IsMaterial(string? code) => code is not null && Materials.Contains(code);
    public static bool IsSample(string? code) => code is not null && Samples.Contains(code);
    public static bool IsBefore(string code) => code is "BEFORE_WIDE" or "BEFORE_CLOSE";
    public static bool IsAfter(string code) => code is "AFTER_WIDE" or "AFTER_CLOSE";

    /// <summary>The state of a job's visit: no record means not started.</summary>
    public static string VisitState(string? stored) => stored ?? NotStarted;

    /// <summary>Why this person cannot work the job on site, or null when they can. Only an accepted job, only the person it is assigned to, and only while the company and the person can take work.</summary>
    public static string? WorkBlock(string jobState, bool assignedToYou, string? vendorBlock)
    {
        if (jobState != CrewJobRules.Accepted) return "Work starts once the job is accepted.";
        if (!assignedToYou) return "Only the person this job is assigned to works on it.";
        return vendorBlock;
    }

    /// <summary>Why arrival cannot be recorded, or null. A blocked visit can be resumed by arriving again.</summary>
    public static string? ArriveBlock(string? workBlock, string visit) =>
        workBlock ?? visit switch
        {
            NotStarted or Blocked => null,
            Arrived => "You are already on site.",
            Completed => "This job is done. The property team reviews it from here.",
            _ => "This visit cannot be changed.",
        };

    /// <summary>Why the checklist, lines, evidence or an exception cannot be changed, or null. They change only while on site.</summary>
    public static string? EditBlock(string? workBlock, string visit) =>
        workBlock ?? visit switch
        {
            Arrived => null,
            NotStarted => "Record your arrival first.",
            Blocked => "The job is blocked. Record your arrival again once it is clear.",
            Completed => "This job is done. The property team reviews it from here.",
            _ => "This visit cannot be changed.",
        };

    /// <summary>What is still missing before the job can go to the property for review, in plain words. Empty when it is ready.</summary>
    public static IReadOnlyList<string> CompleteMissing(IReadOnlyCollection<string> doneChecks, IReadOnlyCollection<string> kinds, IReadOnlyCollection<string> samples)
    {
        var missing = new List<string>();
        var left = ChecklistItems.Count(c => !doneChecks.Contains(c));
        if (left > 0) missing.Add(left == 1 ? "One checklist item is not done." : $"{left} checklist items are not done.");
        if (!kinds.Contains(Labour)) missing.Add("Add your labour time.");
        if (!samples.Any(IsBefore)) missing.Add("Add a before picture.");
        if (!samples.Any(IsAfter)) missing.Add("Add an after picture.");
        return missing;
    }

    /// <summary>Why this person cannot hand the job over, or null. The edit block comes first, then what is missing.</summary>
    public static string? CompleteBlock(string? editBlock, IReadOnlyList<string> missing) => editBlock ?? (missing.Count > 0 ? "Not ready yet: " + string.Join(" ", missing) : null);

    /// <summary>
    /// The checks on a line. A material line needs one of the fixed materials and a whole quantity from 1 to <see cref="MaxMaterialQuantity"/>; a labour line takes no material and hours in quarter hours
    /// from a quarter hour to <see cref="MaxLabourHours"/>. Returns the problems by field; empty when valid.
    /// </summary>
    public static Dictionary<string, string[]> CheckLine(string? kind, string? itemCode, decimal? quantity)
    {
        var errors = new Dictionary<string, string[]>();
        if (kind is not (Material or Labour)) { errors["kind"] = ["Choose materials or labour."]; return errors; }
        if (kind == Material)
        {
            if (!IsMaterial(itemCode)) errors["itemCode"] = ["Choose the material."];
            if (quantity is not { } q || q < 1 || q > MaxMaterialQuantity || q != decimal.Truncate(q)) errors["quantity"] = [$"Enter a whole number from 1 to {MaxMaterialQuantity}."];
        }
        else
        {
            if (itemCode is not null) errors["itemCode"] = ["Labour has no material."];
            if (quantity is not { } h || h < 0.25m || h > MaxLabourHours || h * 4 != decimal.Truncate(h * 4)) errors["quantity"] = [$"Enter hours in quarter hours, from 0.25 to {MaxLabourHours}."];
        }
        return errors;
    }

    public static string LineTitle(string kind, string? itemCode) => kind == Labour ? "Labour" : MaterialTitle(itemCode ?? "OTHER");

    public static string QuantityLabel(string kind, decimal quantity) =>
        kind == Labour ? $"{quantity:0.##} hours" : $"{quantity:0} ×";
}
