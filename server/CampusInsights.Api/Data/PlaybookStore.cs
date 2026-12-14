using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public interface IPlaybookStore
{
    /// <summary>The active playbooks of one condition kind, in order. Configuration: not scoped to a person.</summary>
    Task<IReadOnlyList<PlaybookDef>> ActiveAsync(string conditionKind, CancellationToken ct);
}

public sealed class DapperPlaybookStore(IDbConnectionFactory db) : IPlaybookStore
{
    public async Task<IReadOnlyList<PlaybookDef>> ActiveAsync(string conditionKind, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<PlaybookDef>(new CommandDefinition("""
            SELECT PlaybookCode, ConditionKind, TriggerCode, Title, StepText, OwnerRoleCode, ExpectedMetricCode, ReviewDays, HypothesisText, SortOrder
              FROM app.Playbook
             WHERE IsActive = 1 AND ConditionKind = @conditionKind
             ORDER BY SortOrder, PlaybookCode
            """, new { conditionKind }, cancellationToken: ct));
        return rows.ToList();
    }
}
