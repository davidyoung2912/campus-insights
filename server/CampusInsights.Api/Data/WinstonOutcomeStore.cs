using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>What one person did with Winston's proposals (W5): resolved outcomes only, kind and day, no content. Read back so a declined or finished kind is not pressed again.</summary>
public interface IWinstonOutcomeStore
{
    Task RecordAsync(long userKey, string kindCode, string outcomeCode, DateOnly day, CancellationToken ct);
    /// <summary>The person's outcomes within the window, newest first.</summary>
    Task<IReadOnlyList<WinstonOutcome>> RecentAsync(long userKey, DateOnly today, CancellationToken ct);
}

public sealed class DapperWinstonOutcomeStore(IDbConnectionFactory db) : IWinstonOutcomeStore
{
    public async Task RecordAsync(long userKey, string kindCode, string outcomeCode, DateOnly day, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.WinstonOutcome(AppUserKey, KindCode, OutcomeCode, OutcomeDate) VALUES (@userKey, @kindCode, @outcomeCode, @day);
            DELETE FROM app.WinstonOutcome WHERE AppUserKey = @userKey AND OutcomeDate < @cutoff;
            """, new { userKey, kindCode, outcomeCode, day = day.ToDateTime(TimeOnly.MinValue), cutoff = day.AddDays(-WinstonOutcomeParameters.WindowDays).ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<WinstonOutcome>> RecentAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<(string KindCode, string OutcomeCode, DateTime OutcomeDate)>(new CommandDefinition("""
            SELECT KindCode, OutcomeCode, OutcomeDate FROM app.WinstonOutcome
            WHERE AppUserKey = @userKey AND OutcomeDate >= @from ORDER BY WinstonOutcomeKey DESC
            """, new { userKey, from = today.AddDays(-WinstonOutcomeParameters.WindowDays).ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return rows.Select(r => new WinstonOutcome(r.KindCode, r.OutcomeCode, DateOnly.FromDateTime(r.OutcomeDate))).ToList();
    }
}
