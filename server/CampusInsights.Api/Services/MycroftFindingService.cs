using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Services;

public interface IMycroftFindingService
{
    Task<MycroftFindingList> MineAsync(UserRecord user, IReadOnlySet<string> permissions, string scope, string? severity, int limit, CancellationToken ct);
    Task<MycroftFindingDetail> DetailAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, CancellationToken ct);
    Task<MycroftEvidenceList> EvidenceAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, CancellationToken ct);
    Task<MycroftAcknowledgement> AcknowledgeAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, Guid correlationId, CancellationToken ct);
    Task<MycroftAdminFindingList> AdminFindingsAsync(string scope, string? severity, string? ruleCode, int limit, CancellationToken ct);
    Task<MycroftRuleList> RulesAsync(CancellationToken ct);
}

/// <summary>
/// What people and the data administrator can read of Mycroft's findings (M3). A finding reaches a person only through their audience row, with their scope checked in the query and the
/// permission the rule's evidence needs checked here, on every read (plan 6.4): a finding they may no longer see is a 404, never a partial answer.
/// </summary>
public sealed class MycroftFindingService(IMycroftFindingReader reader, EvaluatorRegistry evaluators, IClock clock, IAuditLog audit) : IMycroftFindingService
{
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

    public async Task<MycroftFindingDetail> DetailAsync(UserRecord user, IReadOnlySet<string> permissions, Guid id, CancellationToken ct)
    {
        var row = await OwnAsync(user, permissions, id, ct);
        return new MycroftFindingDetail(row.ToSummary(), await reader.EvidenceAsync(id, ct), await reader.HistoryAsync(id, ct));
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
