using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>
/// One kind of event raised from another app's records (collaboration SL3). <see cref="Counted"/> ones are a number per property and week. A card says only
/// <see cref="Headline"/>, the property and a count, so no name, unit or amount can leave. <see cref="DutyChannel"/> posts to the duty's own channel where one takes it.
/// </summary>
public sealed record AppEventKind(string Code, string Duty, string Headline, bool Counted, bool DutyChannel = false);

/// <summary>What the sweep looks for, and the starting values behind it. Pure.</summary>
public static class AppEvents
{
    public const string ResidentRecovery = "RESIDENT_RECOVERY";
    public const string ResidentOverdue = "RESIDENT_OVERDUE";
    public const string DeskHandoff = "DESK_HANDOFF";
    public const string TurnAtRisk = "TURN_AT_RISK";
    public const string TurnMissed = "TURN_MISSED";
    public const string VendorCompletion = "VENDOR_COMPLETION";
    public const string VendorBlocked = "VENDOR_BLOCKED";
    public const string VendorDocs = "VENDOR_DOCS";
    public const string PartnerComment = "PARTNER_COMMENT";
    public const string PartnerMilestone = "PARTNER_MILESTONE";
    public const string LeadFollowUp = "LEAD_FOLLOWUP";
    public const string RenewalDeadline = "RENEWAL_DEADLINE";
    public const string GuarantorOverdue = "GUARANTOR_OVERDUE";

    // Untuned starting values.
    public const int LookBackHours = 24;
    public const int RequestOverdueDays = 3;
    public const int TurnRiskDays = 7;
    public const int VendorDocumentDays = 30;
    public const int PartnerMilestoneDays = 7;
    public const int RenewalDays = 7;
    public const int SweepSeconds = 30;

    public static readonly IReadOnlyList<AppEventKind> All =
    [
        new(ResidentRecovery, "MAINTENANCE", "A resident asked for follow-up on a completed repair.", false),
        new(ResidentOverdue, "MAINTENANCE", "Resident requests are past their response time.", true),
        new(DeskHandoff, "FRONT_DESK", "The front desk handed something over.", false, DutyChannel: true),
        new(TurnAtRisk, "TURNS", "Units may not be ready for move-in.", true),
        new(TurnMissed, "TURNS", "Units missed their move-in date.", true),
        new(VendorCompletion, "MAINTENANCE", "A vendor sent in completed work to review.", false, DutyChannel: true),
        new(VendorBlocked, "MAINTENANCE", "A vendor visit is blocked.", false, DutyChannel: true),
        new(VendorDocs, "VENDOR", "Vendor documents are about to expire.", true),
        new(PartnerComment, "PARTNER", "A university partner left a comment.", false),
        new(PartnerMilestone, "PARTNER", "Partnership follow-ups are due or late.", true),
        new(LeadFollowUp, "LEASING", "Prospect follow-ups are overdue.", true, DutyChannel: true),
        new(RenewalDeadline, "RENEWALS", "Renewal offers are close to their deadline.", true, DutyChannel: true),
        new(GuarantorOverdue, "COLLECTIONS", "Guarantor tasks are overdue.", true),
    ];

    private static readonly Dictionary<string, AppEventKind> ByCode = All.ToDictionary(k => k.Code, StringComparer.Ordinal);

    public static AppEventKind? Find(string code) => ByCode.GetValueOrDefault(code);

    /// <summary>A counted event is told once a week for a place; anything else once for its record (or once for each time it happened, with a mark).</summary>
    public static string DedupText(AppEventKind kind, Guid subjectId, DateOnly today, DateTime? happenedUtc = null)
    {
        var text = $"APP:{kind.Code}:{subjectId:N}";
        if (kind.Counted)
            return string.Create(CultureInfo.InvariantCulture, $"{text}:{ISOWeek.GetYear(today.ToDateTime(TimeOnly.MinValue))}-{ISOWeek.GetWeekOfYear(today.ToDateTime(TimeOnly.MinValue)):D2}");
        return happenedUtc is { } at ? string.Create(CultureInfo.InvariantCulture, $"{text}:{at:yyyyMMddHHmmss}") : text;
    }

    /// <summary>The bell's text: the place and, for a counted event, the number.</summary>
    public static string Summary(AppEventKind kind, string? place, int count)
    {
        var where = place ?? "All places";
        return kind.Counted ? string.Create(CultureInfo.InvariantCulture, $"{where}: {count}.") : $"{where}.";
    }
}
