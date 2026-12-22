using System.Data.Common;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>Where a card's record stands now. Only what a card may say, and the mark that changes with the owner.</summary>
internal sealed class SlackSubject
{
    public long? PropertyKey { get; set; }
    public string? SeverityCode { get; set; }
    public string StatusCode { get; set; } = "";
    public long OwnerMark { get; set; }
    public bool Acknowledged { get; set; }

    public string Stage(string category) => category == SlackCategories.Finding
        ? SlackStates.FindingStage(StatusCode, Acknowledged) : SlackStates.ExceptionStage(StatusCode, Acknowledged);
}

internal static class SlackStateSql
{
    public static Task<SlackSubject?> ReadAsync(DbConnection c, DbTransaction? t, string category, Guid? subjectId, CancellationToken ct)
    {
        var sql = category switch
        {
            SlackCategories.Exception => """
                SELECT e.PropertyKey, e.SeverityCode, e.StatusCode, COALESCE(a.ExceptionAssignmentKey, 0) AS OwnerMark,
                  CAST(CASE WHEN a.AcknowledgedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Acknowledged
                FROM app.Exception e LEFT JOIN app.ExceptionAssignment a ON a.ExceptionKey = e.ExceptionKey AND a.EndedAtUtc IS NULL
                WHERE e.PublicId = @subjectId
                """,
            SlackCategories.Finding => """
                SELECT f.PropertyKey, f.SeverityCode, f.StateCode AS StatusCode, CAST(0 AS BIGINT) AS OwnerMark,
                  CAST(CASE WHEN EXISTS(SELECT 1 FROM mycroft.FindingInteraction i WHERE i.FindingKey = f.FindingKey AND i.InteractionCode = N'ACKNOWLEDGED') THEN 1 ELSE 0 END AS BIT) AS Acknowledged
                FROM mycroft.Finding f WHERE f.PublicId = @subjectId
                """,
            _ => null,
        };
        return sql is null || subjectId is null ? Task.FromResult<SlackSubject?>(null)
            : c.QuerySingleOrDefaultAsync<SlackSubject?>(new CommandDefinition(sql, new { subjectId }, t, cancellationToken: ct));
    }
}
