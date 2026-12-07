using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Services.Ai;

/// <summary>One recorded request. No question or answer text: only who, how much, which route and how it ended.</summary>
public sealed record AiUsageEntry(long UserKey, string UseCaseCode, string Mode, int InputTokens, int OutputTokens, int ToolCalls, string Outcome);

/// <summary>Administrators' view of usage (AI-009): totals only, no per-person detail.</summary>
public sealed record AiUsageSummary(int Requests, int InputTokens, int OutputTokens, int Refused, int Fallbacks, int DistinctUsers);

public interface IAiUsageStore
{
    Task<AiUsageTotals> TotalsAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    Task RecordAsync(AiUsageEntry entry, CancellationToken ct);
    Task<AiUsageSummary> SummaryAsync(DateTime sinceUtc, CancellationToken ct);
}

public sealed class DapperAiUsageStore(IDbConnectionFactory db) : IAiUsageStore
{
    public async Task<AiUsageTotals> TotalsAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var dayStart = nowUtc.Date;
        var row = await c.QuerySingleAsync<(int UserTokens, int UserRequests, int SystemTokens)>(new CommandDefinition("""
            SELECT
              CAST(COALESCE(SUM(CASE WHEN AppUserKey = @userKey THEN InputTokens + OutputTokens END), 0) AS INT) AS UserTokens,
              CAST(COALESCE(SUM(CASE WHEN AppUserKey = @userKey AND CreatedAtUtc >= @hourStart THEN 1 END), 0) AS INT) AS UserRequests,
              CAST(COALESCE(SUM(InputTokens + OutputTokens), 0) AS INT) AS SystemTokens
            FROM ops.AiUsage WHERE CreatedAtUtc >= @dayStart
            """, new { userKey, dayStart, hourStart = nowUtc.AddHours(-1) }, cancellationToken: ct));
        return new AiUsageTotals(row.UserTokens, row.UserRequests, row.SystemTokens);
    }

    public async Task RecordAsync(AiUsageEntry e, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO ops.AiUsage(AppUserKey, UseCaseCode, ModeCode, InputTokens, OutputTokens, ToolCalls, OutcomeCode)
            VALUES(@UserKey, @UseCaseCode, @Mode, @InputTokens, @OutputTokens, @ToolCalls, @Outcome)
            """, e, cancellationToken: ct));
    }

    public async Task<AiUsageSummary> SummaryAsync(DateTime sinceUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<AiUsageSummary>(new CommandDefinition("""
            SELECT CAST(COUNT(*) AS INT) AS Requests,
                   CAST(COALESCE(SUM(InputTokens), 0) AS INT) AS InputTokens,
                   CAST(COALESCE(SUM(OutputTokens), 0) AS INT) AS OutputTokens,
                   CAST(COALESCE(SUM(CASE WHEN OutcomeCode = 'REFUSED' THEN 1 END), 0) AS INT) AS Refused,
                   CAST(COALESCE(SUM(CASE WHEN OutcomeCode = 'FALLBACK' THEN 1 END), 0) AS INT) AS Fallbacks,
                   CAST(COUNT(DISTINCT AppUserKey) AS INT) AS DistinctUsers
            FROM ops.AiUsage WHERE CreatedAtUtc >= @sinceUtc
            """, new { sinceUtc }, cancellationToken: ct));
    }
}
