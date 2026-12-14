namespace CampusInsights.Api.Domain;

/// <summary>One version of the exact words a resident is asked to confirm.</summary>
public sealed record AckText(string Code, string Version, string Title, string Text);

/// <summary>
/// The wording of every acknowledgement, versioned (acknowledgement rule 1, plan 4.6). A touchpoint stores the code and version it was sent with, so what a resident confirmed can be
/// shown later exactly. A changed text is a new version; an old version is never edited or removed.
/// </summary>
public static class AckCatalog
{
    public static readonly IReadOnlyList<AckText> All =
    [
        new("FIRE_ALARM_TEST", "1", "Fire-alarm test notice",
            "I have read the notice about the fire-alarm test: when it happens, that the alarm will sound, and that I do not need to leave the building. I understand this is a test."),
        new("INSPECTION_REPORT", "1", "Move-in inspection report",
            "I have read the move-in inspection report, including the items logged as already damaged or missing. I agree that it describes my home when I moved in. If I do not agree with an item I can dispute it with a reason."),
        new("MOVE_OUT_CHARGE", "1", "Move-out charge",
            "I have read the itemised charge above and I agree with it. If I do not agree I can dispute it with a reason, and nothing is settled until the dispute is answered."),
        new("FREEZE_CHECKLIST", "1", "Freeze-warning checklist",
            "I have read the freeze-warning checklist: keep a tap dripping, open cabinet doors under sinks, and keep the heating on. I will follow it while the warning lasts."),
    ];

    /// <summary>The text of one version, or null when there is none.</summary>
    public static AckText? Find(string code, string version) => All.FirstOrDefault(a => a.Code == code && a.Version == version);

    /// <summary>The newest version of an acknowledgement, which a new touchpoint is sent with.</summary>
    public static AckText? Latest(string code) => All.Where(a => a.Code == code).OrderByDescending(a => int.Parse(a.Version)).FirstOrDefault();
}
