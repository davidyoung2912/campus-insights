using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Live;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Services;

/// <summary>The person's own findings, for callers that must not be able to change anything.</summary>
public interface IFindingReader
{
    Task<MycroftFindingList> MineAsync(UserRecord user, IReadOnlySet<string> permissions, string scope, string? severity, int limit, CancellationToken ct);
    Task<MycroftFindingDetail> DetailAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, CancellationToken ct);
}

public interface IMycroftRuleListReader
{
    Task<MycroftAdminFindingList> AdminFindingsAsync(string scope, string? severity, string? ruleCode, int limit, CancellationToken ct);
    Task<MycroftRuleList> RulesAsync(CancellationToken ct);
}

public interface IMycroftFindingService : IFindingReader, IMycroftRuleListReader
{
    /// <summary>The marks a chart for this metric draws: findings of the linked monitor this person already hears about (Phase 27 C4).</summary>
    Task<MycroftChartMarkers> ChartMarkersAsync(UserRecord user, IReadOnlySet<string> permissions, string metricCode, Guid? propertyId, CancellationToken ct);
    Task<MycroftEvidenceList> EvidenceAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, CancellationToken ct);
    Task<MycroftAcknowledgement> AcknowledgeAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, Guid correlationId, CancellationToken ct);
    Task<MycroftFindingChange> CommentAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, string? text, Guid correlationId, CancellationToken ct);
    Task<MycroftFindingChange> AssignAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, Guid? assigneeId, string? note, Guid correlationId, CancellationToken ct);
    /// <summary>What happened to this person's findings since <paramref name="after"/>. With no cursor the list is empty and the cursor is "from now".</summary>
    Task<MycroftChangeFeed> ChangesAsync(UserRecord user, string? after, CancellationToken ct);
}

/// <summary>
/// What people and the data administrator can read of Mycroft's findings (M3). A finding reaches a person only through their audience row, with their scope checked in the query and the
/// permission the rule's evidence needs checked here, on every read (plan 6.4): a finding they may no longer see is a 404, never a partial answer.
/// </summary>
public sealed class MycroftFindingService(IMycroftFindingReader reader, EvaluatorRegistry evaluators, IClock clock, IAuditLog audit, IMycroftChangeStore changes) : IMycroftFindingService
{
    /// <summary>The most changes one cursor read returns; a client that gets <c>More</c> calls again.</summary>
    public const int ChangePageSize = 100;

    public const int DefaultLimit = 50;
    public const int MaxLimit = 200;
    public static readonly string[] Scopes = ["open", "recovered", "all"];

    public static int ClampLimit(int? limit) => limit is null or <= 0 ? DefaultLimit : Math.Min(limit.Value, MaxLimit);

    private bool MayRead(MycroftFindingRow row, IReadOnlySet<string> permissions) =>
        evaluators.Find(row.EvaluatorCode) is { } e && permissions.Contains(e.RequiredPermission);

    private async Task<MycroftFindingRow> OwnAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, CancellationToken ct)
    {
        var row = await reader.FindForUserAsync(user.Id, clock.UtcNow, id, ct);
        if (row is null || !MayRead(row, permissions)) throw ApiException.NotFound("That finding was not found.");
        return row;
    }

    public async Task<MycroftFindingList> MineAsync(UserRecord user, IReadOnlySet<string> permissions, string scope, string? severity, int limit, CancellationToken ct)
    {
        var rows = await reader.ListForUserAsync(user.Id, clock.UtcNow, scope, severity, limit, ct);
        return new MycroftFindingList(rows.Where(r => MayRead(r, permissions)).Select(r => r.ToSummary()).ToList(), limit);
    }

    public async Task<MycroftChartMarkers> ChartMarkersAsync(UserRecord user, IReadOnlySet<string> permissions, string metricCode, Guid? propertyId, CancellationToken ct)
    {
        if (!ChartMarkerRules.ValidMetricCode(metricCode)) throw ApiException.Invalid("metricCode is not valid.", new Dictionary<string, string[]> { ["metricCode"] = ["Use a metric code such as LEA-012."] });
        var rows = await reader.ChartMarkersAsync(user.Id, clock.UtcNow, metricCode, propertyId, ChartMarkerRules.MaxMarkers, ct);
        return new MycroftChartMarkers(metricCode, ChartMarkerRules.Build(rows.Where(r => evaluators.Find(r.EvaluatorCode) is { } e && permissions.Contains(e.RequiredPermission))));
    }

    public async Task<MycroftFindingDetail> DetailAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, CancellationToken ct)
    {
        var row = await OwnAsync(user, permissions, id, ct);
        var you = await reader.ViewerAsync(user.Id, id, ct) ?? throw ApiException.NotFound("That finding was not found.");
        // Colleagues are listed only to someone who can hand the finding on; everyone else sees the notes (names of people who already see it) but not the list.
        IReadOnlyList<MycroftPerson> people = you.CanAssign ? await reader.PeopleAsync(user.Id, id, ct) : [];
        return new MycroftFindingDetail(row.ToSummary(), await reader.EvidenceAsync(id, ct), await reader.HistoryAsync(id, ct), await reader.NotesAsync(id, ct), you, people);
    }

    public async Task<MycroftFindingChange> CommentAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, string? text, Guid correlationId, CancellationToken ct)
    {
        if (FindingWorkflow.TextProblem(text, required: true) is { } problem) throw ApiException.Invalid(problem, new Dictionary<string, string[]> { ["text"] = [problem] });
        await OwnAsync(user, permissions, id, ct);
        var state = await reader.AddCommentAsync(user.Id, id, FindingWorkflow.Clean(text), clock.UtcNow, ct) ?? throw ApiException.NotFound("That finding was not found.");
        await audit.WriteAsync(user.ExternalSubject, "MYCROFT_FINDING_COMMENTED", "MYCROFT_FINDING", id, AuditOutcome.Success, new { correlationId }, ct);
        return new MycroftFindingChange(id, state);
    }

    public async Task<MycroftFindingChange> AssignAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, Guid? assigneeId, string? note, Guid correlationId, CancellationToken ct)
    {
        if (assigneeId is null) throw ApiException.Invalid("Choose who to hand it to.", new Dictionary<string, string[]> { ["assigneeId"] = ["Choose who to hand it to."] });
        if (FindingWorkflow.TextProblem(note, required: false) is { } problem) throw ApiException.Invalid(problem, new Dictionary<string, string[]> { ["note"] = [problem] });
        await OwnAsync(user, permissions, id, ct);
        var cleaned = FindingWorkflow.Clean(note);
        var outcome = await reader.AssignAsync(user.Id, id, assigneeId.Value, cleaned.Length == 0 ? null : cleaned, clock.UtcNow, ct) ?? throw ApiException.NotFound("That finding was not found.");
        if (outcome.Outcome == "FORBIDDEN") throw ApiException.Forbidden();
        if (outcome.Outcome == "NOT_IN_AUDIENCE") throw ApiException.Invalid("That person cannot see this finding.", new Dictionary<string, string[]> { ["assigneeId"] = ["Choose someone from the list."] });
        await audit.WriteAsync(user.ExternalSubject, "MYCROFT_FINDING_ASSIGNED", "MYCROFT_FINDING", id, AuditOutcome.Success, new { assignee = assigneeId, state = outcome.State, correlationId }, ct);
        return new MycroftFindingChange(id, outcome.State);
    }

    public async Task<MycroftChangeFeed> ChangesAsync(UserRecord user, string? after, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(after)) return new MycroftChangeFeed([], ChangeCursor.Encode(await changes.HeadAsync(ct)), false);
        if (!ChangeCursor.TryDecode(after, out var position)) throw ApiException.Invalid("That cursor is not valid.", new Dictionary<string, string[]> { ["after"] = ["Use the cursor the last answer gave."] });
        var rows = await changes.ForUserAsync(user.Id, position, ChangePageSize + 1, ct);
        var page = rows.Take(ChangePageSize).ToList();
        // A person with nothing new keeps their cursor; one with a full page moves to the last row they were given.
        var next = page.Count == 0 ? position : page[^1].Key;
        return new MycroftChangeFeed(page.Where(r => r.FindingId is not null).Select(r => new MycroftChange(r.Kind, r.FindingId!.Value, DateTime.SpecifyKind(r.CreatedAtUtc, DateTimeKind.Utc))).ToList(), ChangeCursor.Encode(next), rows.Count > ChangePageSize);
    }

    public async Task<MycroftEvidenceList> EvidenceAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, CancellationToken ct)
    {
        await OwnAsync(user, permissions, id, ct);
        return new MycroftEvidenceList(await reader.EvidenceAsync(id, ct));
    }

    public async Task<MycroftAcknowledgement> AcknowledgeAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, Guid correlationId, CancellationToken ct)
    {
        await OwnAsync(user, permissions, id, ct);
        var result = await reader.AcknowledgeAsync(user.Id, id, clock.UtcNow, ct) ?? throw ApiException.NotFound("That finding was not found.");
        if (!result.Already)
            await audit.WriteAsync(user.ExternalSubject, "MYCROFT_FINDING_ACKNOWLEDGED", "MYCROFT_FINDING", id, AuditOutcome.Success, new { state = result.State, correlationId }, ct);
        return new MycroftAcknowledgement(id, result.State, DateTime.SpecifyKind(result.AtUtc, DateTimeKind.Utc), result.Already);
    }

    public async Task<MycroftAdminFindingList> AdminFindingsAsync(string scope, string? severity, string? ruleCode, int limit, CancellationToken ct)
    {
        var rows = await reader.AdminListAsync(scope, severity, ruleCode, limit, ct);
        return new MycroftAdminFindingList(rows.Select(r => new MycroftAdminFinding(r.ToSummary(), r.AudienceCount, r.DeliveredCount, r.AcknowledgedCount)).ToList(), limit);
    }

    public async Task<MycroftRuleList> RulesAsync(CancellationToken ct)
    {
        var rows = await reader.RulesAsync(ct);
        return new MycroftRuleList(rows.Select(r => new MycroftRuleSummary(r.RuleCode, r.RuleName, r.FamilyCode, r.SupportCode, r.StateCode, r.OwnerRoleCode, r.BuildPart, r.Limitation, r.VersionNumber,
            r.VersionState, r.ModeCode, r.TrustPolicy, r.EvaluatorCode is not null && r.VersionState == "ACTIVE" && r.StateCode == "ACTIVE" && evaluators.Find(r.EvaluatorCode) is not null,
            r.FindingsOpen, r.FindingsTotal, r.LastEvaluatedAtUtc is { } t ? DateTime.SpecifyKind(t, DateTimeKind.Utc) : null, r.LastOutcome)).ToList());
    }
}
