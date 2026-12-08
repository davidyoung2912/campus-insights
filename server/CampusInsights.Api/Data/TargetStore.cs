using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>An approved annual target of one property. <c>TargetValue</c> is in the measure's own unit; percentages are 0 to 100.</summary>
public sealed record ApprovedTargetRow(Guid PropertyId, string MetricCode, decimal TargetValue);

public interface ITargetStore
{
    Task<IReadOnlyList<ApprovedTargetRow>> ApprovedAsync(long userKey, DateTime now, string academicYearCode, CancellationToken ct);
}

/// <summary>Reads only, and only for the caller's allowed properties.</summary>
public sealed class DapperTargetStore(IDbConnectionFactory db) : ITargetStore
{
    public async Task<IReadOnlyList<ApprovedTargetRow>> ApprovedAsync(long userKey, DateTime now, string academicYearCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<ApprovedTargetRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, t.MetricCode, t.TargetValue
              FROM dw.PropertyAnnualTarget t
              JOIN dw.DimProperty p ON p.PropertyKey = t.PropertyKey
              JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey
              JOIN dw.DimAcademicYear ay ON ay.AcademicYearKey = t.AcademicYearKey
             WHERE t.StatusCode = N'APPROVED' AND ay.AcademicYearCode = @academicYearCode
            """, new { userKey, now, academicYearCode }, cancellationToken: ct));
        return rows.ToList();
    }
}
