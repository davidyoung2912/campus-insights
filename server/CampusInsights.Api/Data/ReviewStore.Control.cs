namespace CampusInsights.Api.Data;

// Controls and internal audit (E30): tests run and findings raised by the as-of date.

public sealed class ControlRow
{
    public string ControlCode { get; set; } = "";
    public string ControlName { get; set; } = "";
    public int RiskLevel { get; set; }
    public int LikelihoodLevel { get; set; }
}

public sealed class ControlTestRow
{
    public string ControlCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateOnly TestedDate { get; set; }
    public int SampleSize { get; set; }
    public int ExceptionCount { get; set; }
}

public sealed class ControlFindingRow
{
    public string FindingCode { get; set; } = "";
    public string ControlCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateOnly RaisedDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly? ClosedDate { get; set; }
}

public sealed record ControlFacts(IReadOnlyList<ControlRow> Controls, IReadOnlyList<ControlTestRow> Tests, IReadOnlyList<ControlFindingRow> Findings);

public sealed partial class DapperReviewStore
{
    public async Task<ControlFacts> ControlAsync(ReviewScope scope, CancellationToken ct)
    {
        var controls = await Query<ControlRow>("SELECT ControlCode, ControlName, RiskLevel, LikelihoodLevel FROM dw.FactControl", Args(scope), ct);
        var tests = await Query<ControlTestRow>(Scoped + """
            SELECT c.ControlCode, sp.PropertyCode, t.TestedDate, t.SampleSize, t.ExceptionCount
            FROM dw.FactControlTest t JOIN sp ON sp.PropertyKey = t.PropertyKey JOIN dw.FactControl c ON c.ControlKey = t.ControlKey
            WHERE t.TestedDate <= @AsOf AND t.TestedDate > @TwoYearsAgo
            """, Args(scope), ct);
        var findings = await Query<ControlFindingRow>(Scoped + """
            SELECT f.FindingCode, c.ControlCode, sp.PropertyCode, f.RaisedDate, f.DueDate, CASE WHEN f.ClosedDate <= @AsOf THEN f.ClosedDate END AS ClosedDate
            FROM dw.FactControlFinding f JOIN sp ON sp.PropertyKey = f.PropertyKey JOIN dw.FactControl c ON c.ControlKey = f.ControlKey
            WHERE f.RaisedDate <= @AsOf AND f.RaisedDate > @TwoYearsAgo
            """, Args(scope), ct);
        return new ControlFacts(controls, tests, findings);
    }
}
