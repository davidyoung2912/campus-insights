namespace CampusInsights.Api.Data;

// Licences and rules (E15): each property's licences as issued by the as-of date (the latest of each kind), training counts last taken by then and the register of rule changes.

public sealed class LicenceRow
{
    public string LicenceCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string TypeCode { get; set; } = "";
    public DateOnly ExpiryDate { get; set; }
}

public sealed class TrainingRow
{
    public string PropertyCode { get; set; } = "";
    public string CourseCode { get; set; } = "";
    public int RoleCount { get; set; }
    public int TrainedCount { get; set; }
}

/// <summary>A change that applies to a region; records about it are kept against one of the region's properties in scope.</summary>
public sealed class RuleChangeRow
{
    public string RuleCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string RegionName { get; set; } = "";
    public string AnchorPropertyCode { get; set; } = "";
    public DateOnly EffectiveDate { get; set; }
    public DateOnly? AssessedDate { get; set; }
}

public sealed record LicenceFacts(IReadOnlyList<LicenceRow> Licences, IReadOnlyList<TrainingRow> Training, IReadOnlyList<RuleChangeRow> Rules);

public sealed partial class DapperReviewStore
{
    public async Task<LicenceFacts> LicencesAsync(ReviewScope scope, CancellationToken ct)
    {
        var licences = await Query<LicenceRow>(Scoped + """
            SELECT l.LicenceCode, sp.PropertyCode, l.TypeCode, l.ExpiryDate
            FROM dw.FactLicence l JOIN sp ON sp.PropertyKey = l.PropertyKey
            WHERE l.IssuedDate = (SELECT MAX(x.IssuedDate) FROM dw.FactLicence x WHERE x.PropertyKey = l.PropertyKey AND x.TypeCode = l.TypeCode AND x.IssuedDate <= @AsOf)
            """, Args(scope), ct);
        var training = await Query<TrainingRow>(Scoped + """
            SELECT sp.PropertyCode, t.CourseCode, t.RoleCount, t.TrainedCount
            FROM dw.FactTrainingCoverage t JOIN sp ON sp.PropertyKey = t.PropertyKey
            WHERE t.AsOfDate = (SELECT MAX(x.AsOfDate) FROM dw.FactTrainingCoverage x WHERE x.PropertyKey = t.PropertyKey AND x.CourseCode = t.CourseCode AND x.AsOfDate <= @AsOf)
            """, Args(scope), ct);
        var rules = await Query<RuleChangeRow>(Scoped + """
            SELECT r.RuleCode, r.Title, g.RegionName, a.PropertyCode AS AnchorPropertyCode, r.EffectiveDate, CASE WHEN r.AssessedDate <= @AsOf THEN r.AssessedDate END AS AssessedDate
            FROM dw.FactRuleChange r JOIN dw.DimRegion g ON g.RegionKey = r.RegionKey
            CROSS APPLY(SELECT TOP 1 sp.PropertyCode FROM sp JOIN dw.DimProperty p ON p.PropertyKey = sp.PropertyKey WHERE p.RegionKey = r.RegionKey ORDER BY sp.PropertyCode) a
            WHERE r.PublishedDate <= @AsOf
            """, Args(scope), ct);
        return new LicenceFacts(licences, training, rules);
    }
}
