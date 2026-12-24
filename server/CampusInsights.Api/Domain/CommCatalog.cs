namespace CampusInsights.Api.Domain;

/// <summary>How loudly something arrives (ATT-01). Only <see cref="Now"/> interrupts.</summary>
public static class Attention
{
    public const string Now = "NOW";
    public const string ByDate = "BY_DATE";
    public const string Info = "INFO";

    public static readonly IReadOnlyList<string> All = [Now, ByDate, Info];
}

/// <summary>What a message may show outside the app. Slack reads this from SL1; nothing leaves the app today.</summary>
public static class Redaction
{
    /// <summary>A title, a property and a reference. No names, amounts or free text.</summary>
    public const string Reference = "REFERENCE";
    /// <summary>A count only.</summary>
    public const string CountOnly = "COUNT_ONLY";
    /// <summary>Never leaves the app.</summary>
    public const string InAppOnly = "IN_APP_ONLY";
}

/// <summary>One kind of business event. <see cref="Code"/> is also the bell's notification type code.</summary>
public sealed record CommEventType(string Code, string Label, string SourceApp, string SubjectType, string AttentionCode, string? DutyCode, string RedactionCode, int Version = 1);

/// <summary>
/// The published event catalogue (HUB-01, plan 6.5). Every event raised must be listed here; src/gates/commCatalog.test.ts checks it. Events that repeat are made once by the
/// deduplication key the raiser gives.
/// </summary>
public static class CommCatalog
{
    public const string Insights = "INSIGHTS";
    public const string Mycroft = "MYCROFT";
    public const string Living = "LIVING";
    public const string Crew = "CREW";
    public const string Connect = "CONNECT";
    public const string Leasing = "LEASING";
    public const string Family = "FAMILY";

    private static CommEventType E(string code, string label, string subject, string attention, string redaction = Redaction.Reference, string source = Insights, string? duty = null)
        => new(code, label, source, subject, attention, duty, redaction);

    public static readonly IReadOnlyList<CommEventType> Events =
    [
        E("EXCEPTION_OWNER", "You own an exception", "EXCEPTION", Attention.Now),
        E("EXCEPTION_OVERDUE", "An exception missed its response time", "EXCEPTION", Attention.Now),
        E("EXCEPTION", "New exception, for information", "EXCEPTION", Attention.Info),
        E("EXCEPTION_SUMMARY", "Several new exceptions", "EXCEPTION", Attention.Info, Redaction.CountOnly),
        E("REMINDER_EXCEPTION", "A reminder about an exception", "EXCEPTION", Attention.ByDate),
        E("REMINDER_ACTION", "A reminder that something is waiting on you", "ACTION", Attention.ByDate),
        E("DATA_FEED", "A data feed needs attention", "DATASET", Attention.Info, duty: "DATA"),
        E("ACTION_ASSIGNED", "An action was assigned to you", "ACTION", Attention.ByDate),
        E("ACTION_COMMENT", "New comment on an action", "ACTION", Attention.Info, Redaction.InAppOnly),
        E("ACTION_MENTION", "You were mentioned on an action", "ACTION", Attention.ByDate, Redaction.InAppOnly),
        E("ACTION_SHARED", "You were added to an action", "ACTION", Attention.Info),
        E("ACTION_ESCALATED", "An action was escalated", "ACTION", Attention.Now),
        E("ACTION_REQUEST", "A question for you", "ACTION", Attention.ByDate, Redaction.InAppOnly),
        E("ACTION_ANSWERED", "Your question was answered", "ACTION", Attention.Info, Redaction.InAppOnly),
        E("ACTION_HANDOFF", "An action is being handed to you", "ACTION", Attention.ByDate),
        E("HANDOFF_ACCEPTED", "Your hand-off was accepted", "ACTION", Attention.Info),
        E("HANDOFF_RETURNED", "Your hand-off was returned", "ACTION", Attention.ByDate),
        E("DUTY_HANDOFF", "Work passed to your duty", "HANDOFF", Attention.ByDate, Redaction.InAppOnly),
        E("DUTY_HANDOFF_UPDATE", "Work you passed on changed", "HANDOFF", Attention.Info, Redaction.InAppOnly),
        E("THREAD_MENTION", "You were mentioned in a conversation", "THREAD", Attention.ByDate, Redaction.InAppOnly),
        E("THREAD_QUESTION", "A question for you in a conversation", "THREAD", Attention.ByDate, Redaction.InAppOnly),
        E("THREAD_ANSWERED", "Your question was answered in a conversation", "THREAD", Attention.Info, Redaction.InAppOnly),
        E("THREAD_REPLY", "A reply in a conversation", "THREAD", Attention.Info, Redaction.InAppOnly),
        E("CASE_LEAD_OFFER", "A case is being handed to you", "CASE", Attention.ByDate),
        E("CASE_LEAD_ANSWERED", "Your case hand-over was answered", "CASE", Attention.Info),
        E("CASE_ADDED", "You were added to a case", "CASE", Attention.Info),
        E("BLOCKER_WAITING", "Someone is waiting on you", "BLOCKER", Attention.ByDate, Redaction.InAppOnly),
        E("BLOCKER_CLEARED", "What you were waiting on is cleared", "BLOCKER", Attention.Info, Redaction.InAppOnly),
        E("FIGURE_QUESTION", "A question about a figure", "QUESTION", Attention.ByDate, Redaction.InAppOnly),
        E("FIGURE_ANSWERED", "Your question about a figure was answered", "QUESTION", Attention.Info, Redaction.InAppOnly),
        E("ANNOUNCEMENT", "An announcement", "ANNOUNCEMENT", Attention.Info),
        E("ANNOUNCEMENT_CONFIRM", "Please read and confirm", "ANNOUNCEMENT", Attention.ByDate),
        E("ANNOUNCEMENT_APPROVAL", "An announcement needs a second person", "ANNOUNCEMENT", Attention.ByDate),
        E("ANNOUNCEMENT_RETURNED", "Your announcement was returned", "ANNOUNCEMENT", Attention.ByDate),
        E("ANNOUNCEMENT_QUESTION", "A question about your announcement", "ANNOUNCEMENT", Attention.ByDate, Redaction.InAppOnly),
        E("ANNOUNCEMENT_ANSWERED", "Your question about an announcement was answered", "ANNOUNCEMENT", Attention.Info, Redaction.InAppOnly),
        E("DAY_PASSED", "Something in the day book was passed to you", "DAY_ENTRY", Attention.ByDate, Redaction.InAppOnly),
        E("DAY_ACKNOWLEDGED", "Your day book entry was acknowledged", "DAY_ENTRY", Attention.Info, Redaction.InAppOnly),
        E("MYCROFT_FINDING", "A finding for you", "FINDING", Attention.ByDate, source: Mycroft),
        E("NOTE_MENTION", "You were mentioned in a note", "NOTE", Attention.ByDate, Redaction.InAppOnly),
        E("NOTE_REPLY", "A reply to your note", "NOTE", Attention.Info, Redaction.InAppOnly),
        E("FOLLOW_ACTION", "Something you follow changed", "ACTION", Attention.Info),
        E("FOLLOW_PROPERTY", "A property you follow changed", "PROPERTY", Attention.Info),
        E("SHARED_PAGE", "You were sent a page", "PAGE", Attention.Info, Redaction.InAppOnly),
        E("REPORT_SHARED", "A scheduled report will be sent to you", "REPORT", Attention.Info, Redaction.InAppOnly),
        E("EXPORT_READY", "Your report is ready", "REPORT", Attention.Info, Redaction.InAppOnly),
        E("EXPORT_FAILED", "A scheduled report was not produced", "REPORT", Attention.Info, Redaction.InAppOnly),
        E("TARGET_DECISION", "A target was decided", "TARGET", Attention.Info, Redaction.InAppOnly),
        E("REVIEW_HANDOFF", "Work handed over from a review", "REVIEW_RECORD", Attention.ByDate),
        E("REVIEW_HANDOFF_PRIVATE", "Private work handed over from a review", "REVIEW_RECORD", Attention.ByDate, Redaction.InAppOnly),
        E("RESIDENT_RECOVERY", "A resident asked for follow-up", "REQUEST", Attention.ByDate, source: Living, duty: "MAINTENANCE"),
        E("RESIDENT_OVERDUE", "Resident requests are overdue", "PROPERTY", Attention.ByDate, Redaction.CountOnly, Living, "MAINTENANCE"),
        E("DESK_HANDOFF", "A front desk hand-over", "DESK_HANDOFF", Attention.ByDate, source: Living, duty: "FRONT_DESK"),
        E("TURN_AT_RISK", "Units may not be ready", "PROPERTY", Attention.ByDate, Redaction.CountOnly, duty: "TURNS"),
        E("TURN_MISSED", "Units missed their move-in date", "PROPERTY", Attention.ByDate, Redaction.CountOnly, duty: "TURNS"),
        E("VENDOR_COMPLETION", "Vendor work to review", "CREW_JOB", Attention.ByDate, source: Crew, duty: "MAINTENANCE"),
        E("VENDOR_BLOCKED", "A vendor visit is blocked", "CREW_JOB", Attention.ByDate, source: Crew, duty: "MAINTENANCE"),
        E("VENDOR_DOCS", "Vendor documents expiring", "ORGANIZATION", Attention.Info, Redaction.CountOnly, Crew, "VENDOR"),
        E("PARTNER_COMMENT", "A partner commented", "CONNECT_PACKAGE", Attention.ByDate, source: Connect, duty: "PARTNER"),
        E("PARTNER_MILESTONE", "Partnership follow-ups due", "ORGANIZATION", Attention.Info, Redaction.CountOnly, Connect, "PARTNER"),
        E("LEAD_FOLLOWUP", "Prospect follow-ups overdue", "PROPERTY", Attention.Info, Redaction.CountOnly, Leasing, "LEASING"),
        E("RENEWAL_DEADLINE", "Renewal offers near their deadline", "PROPERTY", Attention.Info, Redaction.CountOnly, Leasing, "RENEWALS"),
        E("GUARANTOR_OVERDUE", "Guarantor tasks overdue", "PROPERTY", Attention.Info, Redaction.CountOnly, Family, "COLLECTIONS"),
        E("KNOCKON_RAISED", "Something may affect your work", "KNOCKON", Attention.ByDate),
        E("KNOCKON_SUMMARY", "Several things may affect your work", "KNOCKON", Attention.Info, Redaction.CountOnly),
        E("HEADSUP_RAISED", "A heads-up for your duty", "HEADSUP", Attention.ByDate),
        E("HEADSUP_CLOSED", "Your heads-up was closed", "HEADSUP", Attention.Info, Redaction.InAppOnly),
        E("CYCLE_STEP_OPEN", "A cycle step is yours to do", "CYCLE_STEP", Attention.ByDate),
        E("CYCLE_STEP_OVERDUE", "A cycle step is late", "CYCLE_STEP", Attention.ByDate),
        E("COMMENTARY_SUBMITTED", "Commentary is waiting for your review", "COMMENTARY", Attention.ByDate, Redaction.InAppOnly),
        E("COMMENTARY_RETURNED", "Your commentary was returned with a question", "COMMENTARY", Attention.ByDate, Redaction.InAppOnly),
        E("DECISION_ASKED", "A decision is asked of you", "DECISION_REQUEST", Attention.ByDate),
        E("DECISION_CONSULT", "Your view is asked on a decision", "DECISION_REQUEST", Attention.ByDate),
        E("DECISION_RETURNED", "Your decision request was returned with a question", "DECISION_REQUEST", Attention.ByDate, Redaction.InAppOnly),
        E("DECISION_ANSWERED", "The question on a decision was answered", "DECISION_REQUEST", Attention.ByDate, Redaction.InAppOnly),
        E("DECISION_MADE", "A decision was made", "DECISION_REQUEST", Attention.Info),
        E("DECISION_WITHDRAWN", "A decision request was withdrawn", "DECISION_REQUEST", Attention.Info),
        E("DECISION_LATE", "A decision is past its date", "DECISION_REQUEST", Attention.ByDate),
        E("DECISION_REVIEW_DUE", "Did a decision do what was expected?", "DECISION_REQUEST", Attention.ByDate),
        E("MEETING_INVITED", "You were added to a meeting", "MEETING", Attention.Info, Redaction.InAppOnly),
        E("MEETING_PREREAD", "Your meeting is tomorrow", "MEETING", Attention.Info, Redaction.InAppOnly),
        E("MEETING_MINUTES", "Minutes are ready", "MEETING", Attention.Info, Redaction.InAppOnly),
        E("MEETING_ABSENT", "What you missed at a meeting", "MEETING", Attention.ByDate, Redaction.InAppOnly),
        E("INCIDENT_DECLARED", "An incident was declared", "INCIDENT", Attention.Now),
        E("INCIDENT_ROLE", "An incident role is being handed to you", "INCIDENT", Attention.Now),
        E("INCIDENT_CHECK", "Are you reachable and safe to work?", "INCIDENT", Attention.Now),
        E("SITREP_DUE", "A situation report is late", "INCIDENT", Attention.Now),
        E("INCIDENT_STATUS_APPROVAL", "A status line is waiting for approval", "INCIDENT", Attention.ByDate),
        E("INCIDENT_STOOD_DOWN", "An incident was stood down", "INCIDENT", Attention.Info),
        E("RESIDENT_SAFETY", "An urgent resident report during an incident", "INCIDENT", Attention.Now, source: Living),
        E("RESIDENT_NOTICE_APPROVAL", "A resident notice is waiting for approval", "RESIDENT_NOTICE", Attention.ByDate),
        E("HANDOVER_OFFERED", "Work is being handed over to you", "HANDOVER", Attention.ByDate),
        E("HANDOVER_ANSWERED", "Your handover was answered", "HANDOVER", Attention.Info),
        E("KNOWLEDGE_REVIEW_DUE", "A saved answer of yours is due for review", "KNOWLEDGE", Attention.ByDate, Redaction.InAppOnly),
        E("AUTOMATION_DRAFT", "An automation drafted something for you", "AUTOMATION_DRAFT", Attention.ByDate),
        E("ACCESS_DELEGATION", "Delegated access", "ACCESS", Attention.Info, Redaction.InAppOnly),
    ];

    /// <summary>Names held for the five proposed apps (C4). Nothing raises them and they are not events until an app has accounts.</summary>
    public static readonly IReadOnlyList<string> Reserved =
    [
        "CAPITAL_PACK_PUBLISHED", "CAPITAL_DECISION_NEEDED", "PROJECT_GATE_WAITING", "PROJECT_SLIPPED", "TALENT_GAP_OPENED", "TALENT_TRAINING_DUE",
        "MARKET_ORDER_LATE", "MARKET_ITEM_RECALLED", "SAFETY_REPORT_MADE", "SAFETY_CHECK_MISSED",
    ];

    private static readonly Dictionary<string, CommEventType> ByCode = Events.ToDictionary(e => e.Code, StringComparer.Ordinal);

    public static CommEventType? Find(string code) => ByCode.GetValueOrDefault(code);
}
