namespace CampusInsights.Api.Domain;

public sealed record FieldCode(string Code, string Label, bool Flagged = false);

/// <summary>One kind of check: what is looked at and the answers each item can take.</summary>
public sealed record FieldKind(string Code, string Label, IReadOnlyList<FieldCode> Items, IReadOnlyList<FieldCode> Conditions);

/// <summary>
/// Field mode (V5e, docs/industry-expansion-v5-plan.md). A check is codes only: no photos, files or free text, and nothing about the people who live there. An item not looked at
/// is said to be so rather than left out, so a check never reads as passing what nobody saw.
/// </summary>
public static class FieldCheckRules
{
    public const string MoveIn = "MOVE_IN";
    public const string MoveOut = "MOVE_OUT";
    public const string Inspection = "INSPECTION";
    public const string Pest = "PEST";
    public const string Water = "WATER";
    public const string NotChecked = "NOT_CHECKED";

    /// <summary>The kinds a crew technician records on a job; move days are the property team's.</summary>
    public static readonly IReadOnlyList<string> CrewKinds = [Pest, Water, Inspection];

    private static readonly FieldCode Unchecked = new(NotChecked, "Not checked");
    private static readonly IReadOnlyList<FieldCode> Condition = [new("GOOD", "Good"), new("WORN", "Worn", true), new("DAMAGED", "Damaged", true), new("MISSING", "Missing", true), Unchecked];
    private static readonly IReadOnlyList<FieldCode> PestFinding = [new("CLEAR", "Clear"), new("SIGNS", "Signs seen", true), new("ACTIVE", "Pests seen", true), Unchecked];
    private static readonly IReadOnlyList<FieldCode> WaterFinding = [new("CLEAR", "Dry"), new("SIGNS", "Damp or stain", true), new("ACTIVE", "Leaking", true), Unchecked];

    private static readonly IReadOnlyList<FieldCode> Room =
    [
        new("ENTRY_DOOR", "Entry door and lock"), new("WALLS", "Walls and ceiling"), new("FLOOR", "Floor"), new("BED", "Bed and mattress"),
        new("DESK_CHAIR", "Desk and chair"), new("KITCHEN", "Kitchen"), new("BATHROOM", "Bathroom"), new("SMOKE_ALARM", "Smoke alarm"),
    ];

    public static readonly IReadOnlyList<FieldKind> Kinds =
    [
        new(MoveIn, "Move-in", Room, Condition),
        new(MoveOut, "Move-out", Room, Condition),
        new(Inspection, "Unit inspection", [new("SMOKE_ALARM", "Smoke alarm"), new("EXTINGUISHER", "Fire extinguisher"), new("WINDOWS", "Windows and locks"), new("ELECTRICAL", "Outlets and switches"), new("PLUMBING", "Taps and drains"), new("HEATING", "Heating and cooling")], Condition),
        new(Pest, "Pest check", [new("KITCHEN", "Kitchen"), new("BATHROOM", "Bathroom"), new("BEDROOMS", "Bedrooms"), new("ENTRY", "Entry"), new("BINS", "Bins and storage")], PestFinding),
        new(Water, "Water check", [new("KITCHEN_SINK", "Kitchen sink"), new("BATHROOM_SINK", "Bathroom sink"), new("SHOWER", "Shower or tub"), new("TOILET", "Toilet"), new("CEILINGS", "Ceilings")], WaterFinding),
    ];

    public static FieldKind? Find(string? code) => Kinds.FirstOrDefault(k => k.Code == code);

    public static bool IsFlagged(string kind, string condition) => Find(kind)?.Conditions.FirstOrDefault(c => c.Code == condition)?.Flagged == true;

    /// <summary>Problems by field. A check must answer every item of its kind, once, with one of that kind's answers, and look at something.</summary>
    public static Dictionary<string, string[]> Problems(string? kind, IReadOnlyList<(string? Item, string? Condition)> answers)
    {
        var errors = new Dictionary<string, string[]>();
        if (Find(kind) is not { } found)
        {
            errors["kind"] = ["Choose a kind of check."];
            return errors;
        }
        if (answers.Count != found.Items.Count || found.Items.Any(i => answers.Count(a => a.Item == i.Code) != 1))
            errors["items"] = ["Answer every item once."];
        else if (answers.Any(a => found.Conditions.All(c => c.Code != a.Condition)))
            errors["items"] = ["Choose one of the answers offered for each item."];
        else if (answers.All(a => a.Condition == NotChecked))
            errors["items"] = ["Check at least one item."];
        return errors;
    }
}
