using CampusInsights.Api.Auth;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain;

/// <summary>
/// Proposals: how Winston "takes action" (Winston everywhere, X2 and X3). A proposal is a typed, prepared step. The server checks it here and says what confirming would do; the
/// client then calls the existing endpoint with the person's own token, so permission, scope, four-eyes rules and audit are exactly what they are today. Nothing in this file
/// reads data or writes a record. Tier 3 (approve, reject, publish, certify, recover, delegate) is navigation only, by this catalogue and not by judgement.
/// </summary>
public static class ProposalEffects
{
    /// <summary>A link: nothing is created.</summary>
    public const string Navigate = "NAVIGATE";
    /// <summary>A form the person completes and saves with the existing screen; nothing is created until they save it.</summary>
    public const string Form = "FORM";
    /// <summary>One existing endpoint is called when the person confirms.</summary>
    public const string Write = "WRITE";
    /// <summary>Only how something is arranged on the person's own screen changes; nothing is saved unless they also ask to keep it as a named view.</summary>
    public const string Display = "DISPLAY";
}

public static class ProposalKinds
{
    public const string OpenView = "OPEN_VIEW";
    public const string OpenApproval = "OPEN_APPROVAL";
    public const string Annotate = "ANNOTATE";
    public const string CreateAction = "CREATE_ACTION";
    public const string CommentAction = "COMMENT_ACTION";
    public const string UpdateException = "UPDATE_EXCEPTION";
    public const string AddMeetingItem = "ADD_MEETING_ITEM";
    public const string SaveView = "SAVE_VIEW";
    public const string ExportTable = "EXPORT_TABLE";
    public const string CreateReportDraft = "CREATE_REPORT_DRAFT";
    public const string SaveScenario = "SAVE_SCENARIO";
    public const string ResetHome = "RESET_HOME";
    public const string PartnerIssue = "PARTNER_ISSUE";
    public const string GateEvidence = "GATE_EVIDENCE";
    public const string BulkActions = "BULK_ACTIONS";
    public const string SubmitReport = "SUBMIT_REPORT";
    public const string RequestRecipient = "REQUEST_RECIPIENT";
    public const string SetSchedule = "SET_SCHEDULE";
    public const string UpdateAction = "UPDATE_ACTION";
    public const string MarkNotificationsRead = "MARK_NOTIFICATIONS_READ";
    public const string ForecastVersion = "FORECAST_VERSION";
    public const string RecordMeeting = "RECORD_MEETING";
    public const string TableView = "TABLE_VIEW";
}

/// <summary>One kind Winston may propose. <c>Tier</c> 0 moves around, 1 changes personal state, 2 creates or changes a shared record, 3 is a governed decision (navigation only).</summary>
public sealed record ProposalKind(string Code, string Title, int Tier, string Effect, string[] Permissions, string Endpoint, string WillNot);

/// <summary>The parameters a proposal may carry. Fixed fields only, public ids only; text is length-capped and shown to the person to edit.</summary>
public sealed record ProposalParams(Guid? ActionId = null, Guid? ExceptionId = null, Guid? PropertyId = null, string? Route = null, string? Text = null, string? Title = null,
    string? StatusCode = null, string? MetricCode = null,
    string? ModuleCode = null, string? Dashboard = null, string? WidgetKey = null,
    decimal? PaceShiftPoints = null, decimal? RentChangePercent = null, int? OfflineBeds = null,
    Guid? AgreementId = null, string? SeverityCode = null, Guid? ProjectId = null, Guid? GateId = null, string? ReferenceCode = null,
    IReadOnlyList<Guid>? ExceptionIds = null,
    Guid? ReportId = null, Guid? RecipientUserId = null, string? FrequencyCode = null, string? TimeZoneCode = null,
    string? ActionStatusCode = null, DateOnly? DueDate = null, Guid? AssigneeUserId = null,
    string? ModelCode = null, Guid? PackId = null, DateOnly? HeldOn = null, TableViewParams? View = null);

/// <summary>What confirming would do, in words, before anything happens. <c>Editable</c> names the fields the person can change in the review sheet.</summary>
public sealed record ProposalPreview(string Kind, string Title, int Tier, string Effect, IReadOnlyList<string> Lines, IReadOnlyList<string> Editable, string WillNot, string? Route);

public static class WinstonProposalCatalogue
{
    public const int Version = 1;
    public const int MaxTextChars = 1000;
    public const int MaxTitleChars = 200;
    /// <summary>The most records one review sheet may create together.</summary>
    public const int MaxBulk = 10;

    private static readonly string[] None = [];

    public static readonly IReadOnlyList<ProposalKind> All =
    [
        new(ProposalKinds.OpenView, "Open a view", 0, ProposalEffects.Navigate, None, "none", "It only opens the page."),
        new(ProposalKinds.OpenApproval, "Open the review screen", 3, ProposalEffects.Navigate, None, "none", "It never approves, rejects, publishes or decides anything. The decision is yours, on the review screen."),
        new(ProposalKinds.Annotate, "Add a note to a property or metric", 1, ProposalEffects.Write, [PermissionCodes.PortfolioRead], "POST /annotations", "It adds one note under your name; it changes no figure."),
        new(ProposalKinds.CreateAction, "Create an action", 2, ProposalEffects.Form, [PermissionCodes.ActionsWrite], "New action form", "Nothing is created until you save the form."),
        new(ProposalKinds.CommentAction, "Comment on an action", 2, ProposalEffects.Write, [PermissionCodes.ActionsWrite], "POST /actions/{id}/comments", "It adds one comment under your name; it does not change the action's status or owner."),
        new(ProposalKinds.UpdateException, "Update an exception", 2, ProposalEffects.Write, [PermissionCodes.ActionsWrite], "PATCH /exceptions/{id}", "It changes this one exception's status; it does not close related actions."),
        new(ProposalKinds.AddMeetingItem, "Add a view to a meeting pack", 2, ProposalEffects.Write, [PermissionCodes.ReportsExport], "PUT /meeting-packs/{id}", "It adds one agenda item to a pack you own; it does not change the meeting date."),
        new(ProposalKinds.SaveView, "Save this view", 1, ProposalEffects.Write, [PermissionCodes.PortfolioRead], "POST /saved-views", "It saves your current filters under a name, for you only. It shares nothing."),
        new(ProposalKinds.ExportTable, "Download a table", 1, ProposalEffects.Write, [PermissionCodes.ReportsExport], "GET /exports/table", "The server builds a CSV of what you can already see. It changes no record."),
        new(ProposalKinds.CreateReportDraft, "Start a report draft", 2, ProposalEffects.Write, [PermissionCodes.ReportsExport], "POST /reports", "It saves an internal report for you. It is not submitted, approved, sent or exported."),
        new(ProposalKinds.SaveScenario, "Save a what-if scenario", 1, ProposalEffects.Write, [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.ForecastManage], "POST /forecasts/scenarios", "It saves the inputs for you only. It is hypothetical and changes no forecast."),
        new(ProposalKinds.ResetHome, "Put Home back to your role's layout", 1, ProposalEffects.Write, [PermissionCodes.PortfolioRead], "PUT /me/dashboard-layouts/{persona}", "It clears your own order and hidden cards; nobody else's Home changes."),
        new(ProposalKinds.PartnerIssue, "Raise a partner issue", 2, ProposalEffects.Write, [PermissionCodes.PartnerRead], "POST /partnerships/{id}/issues", "It records one issue on the agreement; it sends nothing to the partner."),
        new(ProposalKinds.GateEvidence, "Add stage gate evidence", 2, ProposalEffects.Write, [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead], "POST /development/projects/{id}/gates/{gateId}/evidence", "It records a title and a reference code. It never approves the gate."),
        new(ProposalKinds.BulkActions, "Create actions for several exceptions", 2, ProposalEffects.Write, [PermissionCodes.ActionsWrite], "POST /actions, once for each", "Only the ones you tick are created, now. Nothing runs later and no owner is assigned."),
        new(ProposalKinds.SubmitReport, "Submit a report for approval", 2, ProposalEffects.Write, [PermissionCodes.ReportsExport], "POST /reports/{id}/submit", "It sends the report to be reviewed. Someone else decides; nothing is approved or exported."),
        new(ProposalKinds.RequestRecipient, "Ask for a report recipient", 2, ProposalEffects.Write, [PermissionCodes.ReportsExport], "POST /reports/{id}/recipients", "It is a request. An access administrator decides, and nothing is delivered until they do."),
        new(ProposalKinds.SetSchedule, "Schedule a report", 2, ProposalEffects.Write, [PermissionCodes.ReportsExport], "PUT /reports/{id}/schedule", "Delivery stays inside the app. It adds no recipient."),
        new(ProposalKinds.UpdateAction, "Update an action", 2, ProposalEffects.Write, [PermissionCodes.ActionsWrite], "PATCH /actions/{id}", "It changes only what you filled in on this one action."),
        new(ProposalKinds.MarkNotificationsRead, "Mark notifications read", 1, ProposalEffects.Write, [PermissionCodes.PortfolioRead], "POST /notifications/{id}/read, once for each", "It marks your own notifications only; the items behind them are unchanged."),
        new(ProposalKinds.ForecastVersion, "Start a forecast version", 2, ProposalEffects.Write, [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.ForecastManage], "POST /forecasts/versions", "It stores a draft of the baseline. It is not reviewed or published."),
        new(ProposalKinds.RecordMeeting, "Record a meeting as held", 2, ProposalEffects.Write, [PermissionCodes.PortfolioRead], "POST /meeting-packs/{id}/held", "It records the date and your notes and moves the next meeting on."),
        new(ProposalKinds.TableView, "Set up this table", 0, ProposalEffects.Display, None, "none", "It changes only how this table is arranged on your screen, and you can undo it. It changes no figure and no record. Keeping it as a named view saves it for you alone."),
    ];

    private static readonly Dictionary<string, ProposalKind> ByCode = All.ToDictionary(k => k.Code, StringComparer.Ordinal);

    public static bool TryGet(string? code, out ProposalKind? kind)
    {
        kind = null;
        return code is not null && ByCode.TryGetValue(code, out kind);
    }

    /// <summary>The status changes an exception proposal may suggest. Reopening is left to the exception screen.</summary>
    public static readonly IReadOnlySet<string> ExceptionStatuses = new HashSet<string>(["IN_PROGRESS", "RESOLVED", "DISMISSED"], StringComparer.Ordinal);

    private static readonly string[] DashboardKinds = [ProposalKinds.SaveView, ProposalKinds.ExportTable, ProposalKinds.CreateReportDraft, ProposalKinds.AddMeetingItem];

    /// <summary>What Winston may offer on a page, before the person's permissions are applied. A page not listed offers only OPEN_VIEW through its next steps.</summary>
    private static readonly Dictionary<string, string[]> OfferedOnPage = new(StringComparer.Ordinal)
    {
        ["home"] = [ProposalKinds.AddMeetingItem, ProposalKinds.ResetHome],
        ["work"] = [ProposalKinds.BulkActions, ProposalKinds.MarkNotificationsRead],
        ["reports"] = [ProposalKinds.SubmitReport, ProposalKinds.RequestRecipient, ProposalKinds.SetSchedule],
        ["meetings"] = [ProposalKinds.RecordMeeting],
        ["development"] = [ProposalKinds.GateEvidence],
        ["partnerships"] = [ProposalKinds.PartnerIssue],
        ["performance"] = DashboardKinds,
        ["property"] = [ProposalKinds.Annotate, ProposalKinds.CreateAction],
        ["finance"] = DashboardKinds,
        ["facilities"] = DashboardKinds,
        ["marketing"] = DashboardKinds,
        ["procurement"] = DashboardKinds,
        ["work-action"] = [ProposalKinds.CommentAction, ProposalKinds.UpdateAction],
        ["work-exception"] = [ProposalKinds.CreateAction, ProposalKinds.UpdateException],
        ["analysis"] = [ProposalKinds.SaveScenario, ProposalKinds.ForecastVersion, ProposalKinds.AddMeetingItem],
    };

    /// <summary>The proposal kinds offered on a page to a person holding these permissions, minus any switched off.</summary>
    public static IReadOnlyList<string> Offered(string pageKey, IReadOnlySet<string> permissions, IReadOnlySet<string> disabled)
    {
        var offered = OfferedOnPage.TryGetValue(pageKey, out var kinds)
            ? kinds.Where(k => !disabled.Contains(k) && ByCode[k].Permissions.All(permissions.Contains)).ToList()
            : [];
        // Arranging a table needs no permission of its own (it shows only what the person already sees); the screen offers it only where a table is on view.
        if (!disabled.Contains(ProposalKinds.TableView)) offered.Add(ProposalKinds.TableView);
        return offered;
    }
}

public static class WinstonProposalRules
{
    private static string? Clean(string? s, int max) => s is null ? null : new string(s.Where(c => !char.IsControl(c) || c is '\n').ToArray()).Trim() is { Length: > 0 } t ? (t.Length > max ? t[..max] : t) : null;

    private static bool InApp(string? route) => route is { Length: > 0 } && route[0] == '/' && !route.StartsWith("//", StringComparison.Ordinal) && route.All(c => char.IsAsciiLetterOrDigit(c) || c is '/' or '-' or '_');

    /// <summary>
    /// Checks a proposal and says what confirming would do. A problem is a plain message for a 422: an unknown or switched-off kind, a permission the person lacks, a missing or malformed field.
    /// Text is length-capped here, and the person can still edit it before confirming.
    /// </summary>
    public static (ProposalPreview? Preview, string? Problem) Preview(string? kindCode, ProposalParams p, IReadOnlySet<string> permissions, IReadOnlySet<string> disabled)
    {
        if (!WinstonProposalCatalogue.TryGet(kindCode, out var kind) || kind is null || disabled.Contains(kind.Code)) return (null, "That is not a step Winston can prepare.");
        if (!kind.Permissions.All(permissions.Contains)) return (null, "That is not a step Winston can prepare.");
        var text = Clean(p.Text, WinstonProposalCatalogue.MaxTextChars);
        var title = Clean(p.Title, WinstonProposalCatalogue.MaxTitleChars);
        List<string> lines;
        List<string> editable;
        string? route = null;
        switch (kind.Code)
        {
            case ProposalKinds.OpenView:
                if (!InApp(p.Route)) return (null, "The view is not one Winston can open.");
                route = p.Route; lines = [$"Opens {p.Route}."]; editable = [];
                break;
            case ProposalKinds.OpenApproval:
                if (p.Route is not ("/me/reports" or "/me/access" or "/me/data-health")) return (null, "The review screen is not one Winston can open.");
                route = p.Route; lines = ["Opens the screen where the decision is made. You decide there."]; editable = [];
                break;
            case ProposalKinds.Annotate:
                if (p.PropertyId is null && p.MetricCode is null) return (null, "A note needs a property or a metric.");
                if (p.MetricCode is not null && !AnnotationRules.IsMetricCode(p.MetricCode)) return (null, "The metric code is not valid.");
                if (text is null) return (null, "Write the note.");
                lines = ["Adds a note under your name.", $"Text: {text}"]; editable = ["text"];
                break;
            case ProposalKinds.CreateAction:
                if (title is null) return (null, "An action needs a title.");
                lines = [$"Opens the New action form with the title “{title}”.", p.ExceptionId is not null ? "Linked to the exception you came from." : "Not linked to an exception."]; editable = ["title"];
                break;
            case ProposalKinds.CommentAction:
                if (p.ActionId is null) return (null, "A comment needs an action.");
                if (text is null) return (null, "Write the comment.");
                lines = ["Adds a comment to this action under your name.", $"Text: {text}"]; editable = ["text"];
                break;
            case ProposalKinds.UpdateException:
                if (p.ExceptionId is null) return (null, "An update needs an exception.");
                if (p.StatusCode is null || !WinstonProposalCatalogue.ExceptionStatuses.Contains(p.StatusCode)) return (null, "The status must be IN_PROGRESS, RESOLVED or DISMISSED.");
                lines = [$"Sets the exception to {p.StatusCode}.", text is null ? "No note." : $"Note: {text}"]; editable = ["statusCode", "text"];
                break;
            case ProposalKinds.SaveView:
                if (SavedViewRules.ValidateName(title) is { } badName) return (null, badName);
                if (SavedViewRules.ValidateModule(p.ModuleCode) is { } badModule) return (null, badModule);
                lines = [$"Saves your current filters as “{title}”."]; editable = ["title"];
                break;
            case ProposalKinds.ExportTable:
            case ProposalKinds.CreateReportDraft:
                if (p.Dashboard is null || p.Dashboard == ExportCatalog.DataScope || !ExportCatalog.Dashboards.ContainsKey(p.Dashboard) || !ExportCatalog.IsWidgetKey(p.WidgetKey)) return (null, "Choose a table from this page.");
                if (!ExportCatalog.Required(p.Dashboard).All(permissions.Contains)) return (null, "Your role cannot export from that page.");
                if (kind.Code == ProposalKinds.ExportTable)
                {
                    lines = ["Downloads the table as a CSV, with your current filters."]; editable = [];
                    break;
                }
                if (SavedViewRules.ValidateName(title) is { } badReport) return (null, badReport);
                lines = [$"Saves a report named “{title}” over this table, with your current filters."]; editable = ["title"];
                break;
            case ProposalKinds.SaveScenario:
                if (ScenarioRules.NameProblem(title) is { } badScenario) return (null, badScenario);
                if (p.PaceShiftPoints is not { } shift || Math.Abs(shift) > ScenarioParameters.MaxShiftPoints) return (null, $"The pace shift must be between -{ScenarioParameters.MaxShiftPoints} and {ScenarioParameters.MaxShiftPoints} points.");
                if (p.RentChangePercent is not { } rent || Math.Abs(rent) > ScenarioParameters.MaxRentChangePercent) return (null, $"The rent change must be between -{ScenarioParameters.MaxRentChangePercent}% and {ScenarioParameters.MaxRentChangePercent}%.");
                if (p.OfflineBeds is not >= 0) return (null, "Offline beds must be 0 or more.");
                lines = [$"Saves the scenario “{title}”: pace {shift} points, rent {rent}%, {p.OfflineBeds} beds offline."]; editable = ["title"];
                break;
            case ProposalKinds.ResetHome:
                lines = ["Shows every card your role offers on Home, in the role's order."]; editable = [];
                break;
            case ProposalKinds.PartnerIssue:
                if (p.AgreementId is null) return (null, "Choose an agreement.");
                // The due date is not part of the proposal, so the rule is asked without one.
                if (PartnerRules.IssueProblems(title, p.SeverityCode, null, DateOnly.MinValue).Values.FirstOrDefault() is { } badIssue) return (null, badIssue);
                lines = [$"Raises a {p.SeverityCode} issue, “{title}”, on the agreement you chose."]; editable = ["title", "severityCode"];
                break;
            case ProposalKinds.GateEvidence:
                if (p.ProjectId is null || p.GateId is null) return (null, "Choose a project and a gate that is waiting for a decision.");
                if (StageGates.EvidenceProblems(title, p.ReferenceCode).Values.FirstOrDefault() is { } badEvidence) return (null, badEvidence);
                lines = [$"Adds the evidence “{title}” ({p.ReferenceCode!.Trim()}) to the gate."]; editable = ["title", "referenceCode"];
                break;
            case ProposalKinds.BulkActions:
                var chosen = p.ExceptionIds?.Distinct().Count() ?? 0;
                if (chosen is 0 or > WinstonProposalCatalogue.MaxBulk) return (null, $"Choose 1 to {WinstonProposalCatalogue.MaxBulk} exceptions.");
                lines = [$"Creates {chosen} action{(chosen == 1 ? "" : "s")}, one for each exception you ticked."]; editable = [];
                break;
            case ProposalKinds.SubmitReport:
                if (p.ReportId is null) return (null, "Choose a report.");
                lines = ["Submits the report you chose for approval."]; editable = [];
                break;
            case ProposalKinds.RequestRecipient:
                if (p.ReportId is null || p.RecipientUserId is null) return (null, "Choose a report and a person.");
                lines = ["Asks for that person to receive the report."]; editable = [];
                break;
            case ProposalKinds.SetSchedule:
                if (p.ReportId is null) return (null, "Choose a report.");
                if (p.FrequencyCode is null || !ScheduleRules.Frequencies.Contains(p.FrequencyCode)) return (null, "Use DAILY, WEEKLY, MONTHLY or QUARTERLY.");
                if (ScheduleRules.Zone(p.TimeZoneCode) is null) return (null, "Use a time zone id such as America/Denver.");
                lines = [$"Runs the report {p.FrequencyCode.ToLowerInvariant()}, on {p.TimeZoneCode} time, and delivers it in the app."]; editable = ["frequencyCode"];
                break;
            case ProposalKinds.UpdateAction:
                if (p.ActionId is null) return (null, "An update needs an action.");
                if (p.ActionStatusCode is not null && !Lifecycle.ActionStatuses.Contains(p.ActionStatusCode)) return (null, "That is not an action status.");
                lines = [];
                if (p.ActionStatusCode is not null) lines.Add($"Sets the status to {p.ActionStatusCode}.");
                if (p.DueDate is { } due) lines.Add($"Sets the due date to {due:yyyy-MM-dd}.");
                if (p.AssigneeUserId is not null) lines.Add("Gives the action to the person you chose.");
                if (lines.Count == 0) return (null, "Change the status, the due date or the owner.");
                editable = ["actionStatusCode", "dueDate", "assigneeUserId"];
                break;
            case ProposalKinds.MarkNotificationsRead:
                lines = ["Marks up to 100 of your unread notifications as read."]; editable = [];
                break;
            case ProposalKinds.ForecastVersion:
                if (p.ModelCode is null || !ForecastLifecycle.Models.Contains(p.ModelCode)) return (null, "Use LEASING_PACE or OCCUPANCY.");
                lines = [$"Stores a draft {(p.ModelCode == ForecastLifecycle.LeasingPace ? "leasing pace" : "occupancy")} forecast version for your current filters."]; editable = ["modelCode"];
                break;
            case ProposalKinds.RecordMeeting:
                if (p.PackId is null || p.HeldOn is not { } held) return (null, "Choose a meeting pack and the date it was held.");
                if (text is { Length: > ReportCollaboration.MaxNotesLength }) return (null, "The notes are too long.");
                lines = [$"Records the meeting as held on {held:yyyy-MM-dd}.", text is null ? "No notes." : $"Notes: {text}"]; editable = ["text"];
                break;
            case ProposalKinds.TableView:
                var (viewLines, viewProblem) = TableViewProposalRules.Describe(p.View);
                if (viewProblem is not null) return (null, viewProblem);
                lines = [.. viewLines]; editable = [];
                break;
            default:
                if (!InApp(p.Route) || !ReportCollaboration.AgendaRoutes.Contains(p.Route!, StringComparer.Ordinal)) return (null, "That view cannot be added to a meeting pack.");
                if (title is null) return (null, "The agenda item needs a title.");
                lines = [$"Adds “{title}” to a meeting pack you own, opening {p.Route}."]; editable = ["title"]; route = p.Route;
                break;
        }
        return (new ProposalPreview(kind.Code, kind.Title, kind.Tier, kind.Effect, lines, editable, kind.WillNot, route), null);
    }
}

/// <summary>Outcome counts for the use report (X7): what was offered, confirmed and dismissed, by kind and page. Counts only, never content or a person.</summary>
public static class ProposalOutcomes
{
    public const string Offered = "OFFERED";
    public const string Confirmed = "CONFIRMED";
    public const string Dismissed = "DISMISSED";
    public static readonly IReadOnlyList<string> All = [Offered, Confirmed, Dismissed];
}
