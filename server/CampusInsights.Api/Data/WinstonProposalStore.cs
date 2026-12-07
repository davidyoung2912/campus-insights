using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>Counts of what happened to Winston's proposals (X7). One row per day, kind, outcome and page; no content, no person.</summary>
public interface IWinstonProposalStore
{
    Task CountAsync(DateOnly day, string kindCode, string outcomeCode, string pageCode, CancellationToken ct);
    Task<IReadOnlyList<ProposalCount>> CountsAsync(DateOnly since, CancellationToken ct);
}

public sealed class DapperWinstonProposalStore(IDbConnectionFactory db) : IWinstonProposalStore
{
    public async Task CountAsync(DateOnly day, string kindCode, string outcomeCode, string pageCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            MERGE ops.WinstonProposalCount WITH (HOLDLOCK) AS t
            USING (SELECT @day AS CountDate, @kindCode AS KindCode, @outcomeCode AS OutcomeCode, @pageCode AS PageCode) AS s
               ON t.CountDate = s.CountDate AND t.KindCode = s.KindCode AND t.OutcomeCode = s.OutcomeCode AND t.PageCode = s.PageCode
            WHEN MATCHED THEN UPDATE SET Total = t.Total + 1
            WHEN NOT MATCHED THEN INSERT (CountDate, KindCode, OutcomeCode, PageCode, Total) VALUES (s.CountDate, s.KindCode, s.OutcomeCode, s.PageCode, 1);
            """, new { day = day.ToDateTime(TimeOnly.MinValue), kindCode, outcomeCode, pageCode }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<ProposalCount>> CountsAsync(DateOnly since, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ProposalCount>(new CommandDefinition("""
            SELECT KindCode, OutcomeCode, CAST(SUM(Total) AS INT) AS Total
            FROM ops.WinstonProposalCount WHERE CountDate >= @since
            GROUP BY KindCode, OutcomeCode
            """, new { since = since.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct))).ToList();
    }
}
