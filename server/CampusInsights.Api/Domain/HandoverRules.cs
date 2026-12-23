namespace CampusInsights.Api.Domain;

/// <summary>Who is primary and backup for one duty at a property after a handover.</summary>
public sealed record DutyHolders(long PrimaryUserKey, long? BackupUserKey);

/// <summary>Handing a property or one duty to someone else (collaboration C10, MEM-01). Pure checks; a problem method returns the problem, or null. Ownership moves; access never does.</summary>
public static class HandoverRules
{
    public const string Offered = "OFFERED";
    public const string Accepted = "ACCEPTED";
    public const string Returned = "RETURNED";
    public const string Withdrawn = "WITHDRAWN";

    /// <summary>Starting values, untuned.</summary>
    public const int MaxNote = 500, MaxReason = 300, MinReason = 5;

    public static string? OfferProblem(Guid from, Guid to, string? dutyCode, string? note) =>
        from == to ? "Choose someone else to take it on."
        : dutyCode is not null && !ResponsibilityRules.IsDuty(dutyCode) ? "Choose a duty from the list."
        : note is { Length: > MaxNote } ? $"Keep the note to {MaxNote} characters."
        : null;

    /// <summary>A returned pack says why.</summary>
    public static string? AnswerProblem(bool accept, string? reason) =>
        accept ? null
        : reason?.Trim() is { Length: >= MinReason and <= MaxReason } ? null
        : $"Say why, in {MinReason} to {MaxReason} characters.";

    /// <summary>
    /// The holders once `from` hands over to `to`, or null when `from` holds neither place. Nobody is both primary and backup: if the new person already holds the other place, the backup is left empty.
    /// </summary>
    public static DutyHolders? Replace(DutyHolders now, long from, long to)
    {
        if (now.PrimaryUserKey == from) return new DutyHolders(to, now.BackupUserKey == to ? null : now.BackupUserKey);
        if (now.BackupUserKey == from) return new DutyHolders(now.PrimaryUserKey, now.PrimaryUserKey == to ? null : to);
        return null;
    }
}
