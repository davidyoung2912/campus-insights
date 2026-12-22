namespace CampusInsights.Api.Domain;

/// <summary>
/// One thing Campus Insights can say to a resident or ask of them. <see cref="Phases"/> are the lease phases it applies to; <see cref="DueDays"/> is the number of days from issue to the
/// due date (none for a notice, status update or pulse); <see cref="Reminders"/> are days before the due date; <see cref="Silence"/> is what happens when a resident says nothing
/// (never an implied yes); <see cref="SendHour"/> is the local hour a delivery would go out. <see cref="Sender"/> says who may send it: SYSTEM (a rule) or a staff permission (CL7).
/// </summary>
public sealed record TouchpointTemplate(
    string Code, string Kind, string Category, IReadOnlyList<string> Phases, string Title, string Sender,
    int? DueDays, IReadOnlyList<int> Reminders, string Silence, string? AckCode, int SendHour);

/// <summary>
/// The catalogue of touchpoint templates (plan 4.6), pure and versioned like <see cref="ToolCatalog"/>. A resident never sees free text from staff: staff pick a template and fill its fields
/// (CL7). Starting values (due days, reminder ladders, send hours) are untuned.
/// </summary>
public static class TouchpointCatalog
{
    public const int Version = 1;

    private static TouchpointTemplate T(string code, string kind, string category, string phases, string title, int? dueDays, string reminders, string silence, string? ackCode, int sendHour) =>
        new(code, kind, category, phases.Split(','), title, category == NotificationCategories.Urgent && kind == TouchpointKinds.Notice ? "RESIDENTCOMMS.SEND" : "SYSTEM",
            dueDays, reminders.Length == 0 ? [] : reminders.Split(',').Select(int.Parse).ToList(), silence, ackCode, sendHour);

    public static readonly IReadOnlyList<TouchpointTemplate> Templates =
    [
        T("NOTICE_OUTAGE", "NOTICE", "URGENT", "PRE_ARRIVAL,MOVE_IN,DAILY,COMMUNITY,RENEWAL,MOVE_OUT", "Planned service interruption", null, "", "NONE", null, 23),
        T("NOTICE_EMERGENCY", "NOTICE", "URGENT", "PRE_ARRIVAL,MOVE_IN,DAILY,COMMUNITY,RENEWAL,MOVE_OUT", "Emergency notice", null, "", "NONE", null, 6),
        T("ACK_FREEZE_CHECKLIST", "ACKNOWLEDGEMENT", "URGENT", "MOVE_IN,DAILY,COMMUNITY,RENEWAL,MOVE_OUT", "Freeze-warning checklist", 3, "1,0", "ESCALATE", "FREEZE_CHECKLIST", 8),
        T("NOTICE_WELCOME_GUIDE", "NOTICE", "SERVICE", "MOVE_IN", "Wi-Fi and building guide", null, "", "NONE", null, 9),
        T("NOTICE_MOVE_IN_WEEK", "NOTICE", "SERVICE", "PRE_ARRIVAL,MOVE_IN", "Your move-in week", null, "", "NONE", null, 9),
        T("NOTICE_RENT_REMINDER", "NOTICE", "ACTION", "DAILY,COMMUNITY,RENEWAL", "Rent reminder", null, "", "NONE", null, 9),
        T("NOTICE_FILTER_CHANGE", "NOTICE", "SERVICE", "MOVE_IN,DAILY,COMMUNITY,RENEWAL", "Air filter change", null, "", "NONE", null, 10),
        T("NOTICE_PEST_VISIT", "NOTICE", "SERVICE", "MOVE_IN,DAILY,COMMUNITY,RENEWAL", "Pest control visit", null, "", "NONE", null, 10),
        T("NOTICE_EVENT", "NOTICE", "COMMUNITY", "MOVE_IN,DAILY,COMMUNITY,RENEWAL", "Building event", null, "", "NONE", null, 17),
        T("STATUS_REPAIR", "STATUS_UPDATE", "SERVICE", "MOVE_IN,DAILY,COMMUNITY,RENEWAL", "Repair update", null, "", "NONE", null, 10),
        T("STATUS_PACKAGE", "STATUS_UPDATE", "SERVICE", "DAILY,COMMUNITY,RENEWAL", "Package update", null, "", "NONE", null, 14),
        T("STATUS_DEPOSIT", "STATUS_UPDATE", "SERVICE", "MOVE_OUT", "Deposit update", null, "", "NONE", null, 10),
        T("STATUS_RENEWAL_GROUP", "STATUS_UPDATE", "ACTION", "RENEWAL", "Roommate group update", null, "", "NONE", null, 10),
        T("REQ_INSURANCE", "REQUEST", "ACTION", "PRE_ARRIVAL", "Add your renter insurance", 14, "7,3,1,0", "ESCALATE", null, 9),
        T("REQ_GUARANTOR", "REQUEST", "ACTION", "PRE_ARRIVAL", "Confirm your guarantor", 14, "7,3,1,0", "ESCALATE", null, 9),
        T("REQ_ARRIVAL_DETAILS", "REQUEST", "ACTION", "PRE_ARRIVAL", "Confirm your arrival details", 10, "3,1,0", "REMIND", null, 9),
        T("REQ_PARKING_PERMIT", "REQUEST", "ACTION", "PRE_ARRIVAL", "Parking permit", 10, "3,1,0", "REMIND", null, 9),
        T("REQ_PERMISSION_TO_ENTER", "REQUEST", "ACTION", "DAILY,COMMUNITY,RENEWAL", "Permission to enter", 3, "1,0", "REMIND", null, 9),
        T("REQ_ROOMMATE_AGREEMENT", "REQUEST", "ACTION", "COMMUNITY", "Finish your roommate agreement", 14, "7,3,1,0", "REMIND", null, 9),
        T("REQ_RENEWAL_DECISION", "REQUEST", "ACTION", "RENEWAL", "Decide on your renewal offer", 14, "7,3,1,0", "EXPIRE", null, 9),
        T("REQ_FORWARDING_ADDRESS", "REQUEST", "ACTION", "MOVE_OUT", "Give a forwarding address", 14, "7,3,1,0", "REMIND", null, 9),
        T("REQ_KEY_RETURN", "REQUEST", "ACTION", "MOVE_OUT", "Schedule your key return", 10, "7,3,1,0", "ESCALATE", null, 9),
        T("ACK_INSPECTION_REPORT", "ACKNOWLEDGEMENT", "ACTION", "MOVE_IN", "Confirm your move-in inspection", 7, "3,1,0", "ESCALATE", "INSPECTION_REPORT", 9),
        T("ACK_FIRE_ALARM_TEST", "ACKNOWLEDGEMENT", "SERVICE", "MOVE_IN,DAILY,COMMUNITY,RENEWAL,MOVE_OUT", "Fire-alarm test", 7, "3,1,0", "EXPIRE", "FIRE_ALARM_TEST", 9),
        T("ACK_MOVE_OUT_CHARGE", "ACKNOWLEDGEMENT", "ACTION", "MOVE_OUT", "Move-out charge", 10, "7,3,1,0", "ESCALATE", "MOVE_OUT_CHARGE", 9),
        T("PULSE_SETTLED_IN", "PULSE", "SERVICE", "MOVE_IN", "Settled in?", null, "", "NONE", null, 16),
        T("PULSE_REPAIR", "PULSE", "SERVICE", "DAILY,COMMUNITY,RENEWAL", "How was your repair?", null, "", "NONE", null, 16),
    ];

    public static TouchpointTemplate? Find(string code) => Templates.FirstOrDefault(t => t.Code == code);
}
