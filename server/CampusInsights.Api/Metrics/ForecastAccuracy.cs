using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using System.Text.Json;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>One published version scored against what happened. <see cref="Points"/> are the forecast points whose actual now exists; <see cref="TotalPoints"/> all of its forecast points.</summary>
public sealed record VersionAccuracy(Guid VersionId, string ModelCode, string SubjectCode, int VersionNumber, string StatusCode, int TotalPoints, BacktestSummary Summary)
{
    public int ComparedPoints => Summary.Count;

    /// <summary>The share of the version's forecast points that are already actualized (ratio of counts); no value without points.</summary>
    public decimal? ActualizedShare => TotalPoints == 0 ? null : (decimal)ComparedPoints / TotalPoints;
}

public sealed record ModelAccuracy(string ModelCode, int Versions, BacktestSummary Summary);

/// <summary>Pure scoring of stored forecasts against actuals (FCT-003 for published versions). Beds and rates are never mixed: each model is summarised on its own.</summary>
public static class ForecastAccuracyCalculator
{
    public static VersionAccuracy Score(ForecastVersionRow v, int totalPoints, IReadOnlyList<BacktestPoint> compared) =>
        new(v.VersionId, v.ModelCode, v.SubjectCode, v.VersionNumber, v.StatusCode, totalPoints, BacktestSummary.From(compared));

    public static IReadOnlyList<ModelAccuracy> ByModel(IReadOnlyList<VersionAccuracy> versions) =>
        versions.GroupBy(v => v.ModelCode).OrderBy(g => g.Key)
            .Select(g => new ModelAccuracy(g.Key, g.Count(), BacktestSummary.From(g.SelectMany(v => v.Summary.Points).ToList()))).ToList();

    /// <summary>Forecast points of a stored pace version: one (the term-start beds).</summary>
    public static (int Total, IReadOnlyList<(string Label, decimal Predicted, DateOnly Due)> Points) PacePoints(PaceForecastData d)
    {
        var pts = new List<(string Label, decimal Predicted, DateOnly Due)>();
        if (d.ForecastNetLeasedBeds is { } f && d.TermStartDate is { } due) pts.Add((d.AcademicYearCode ?? "term", f, due));
        return (pts.Count, pts);
    }

    /// <summary>Forecast points of a stored occupancy version: one per month that has a rate; a month is due once it has ended.</summary>
    public static (int Total, IReadOnlyList<(string Label, decimal Predicted, DateOnly Due)> Points) OccupancyPoints(OccupancyForecastData d)
    {
        var pts = d.Months.Where(m => m.Rate is not null).Select(m => (Label: m.Month.ToString("yyyy-MM"), Predicted: m.Rate!.Value, Due: m.Month.AddMonths(1).AddDays(-1))).ToList();
        return (pts.Count, pts);
    }
}

public sealed record AccuracyReport(DateOnly AsOf, IReadOnlyList<VersionAccuracy> Versions, IReadOnlyList<ModelAccuracy> Models, int NotYetDue, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IForecastAccuracyService
{
    Task<AccuracyReport> ReportAsync(long userKey, DateOnly asOf, CancellationToken ct);
}

/// <summary>Scores the published and superseded versions the caller may see, using actuals read inside the version's own property set (reduced to the caller's scope).</summary>
public sealed class ForecastAccuracyService(IForecastVersionStore versions, IForecastActualsStore actuals, IReferenceStore reference, IClock clock) : IForecastAccuracyService
{
    private const int MaxVersions = 100;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<AccuracyReport> ReportAsync(long userKey, DateOnly asOf, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var rows = await versions.PublishedAsync(userKey, now, MaxVersions, ct);
        var scored = new List<VersionAccuracy>();
        var notDue = 0;
        foreach (var v in rows)
        {
            if (v.ModelCode == ForecastLifecycle.LeasingPace)
            {
                var d = JsonSerializer.Deserialize<PaceForecastData>(v.ResultJson, Json);
                if (d is null) continue;
                var (total, points) = ForecastAccuracyCalculator.PacePoints(d);
                var compared = new List<BacktestPoint>();
                foreach (var p in points.Where(p => p.Due <= asOf))
                    if (await actuals.PaceActualAsync(userKey, now, v.VersionId, d.TermTypeCode, d.AcademicYearCode ?? "", asOf, ct) is { } actual)
                        compared.Add(new BacktestPoint(p.Label, p.Predicted, actual));
                notDue += total - compared.Count;
                scored.Add(ForecastAccuracyCalculator.Score(v, total, compared));
            }
            else
            {
                var d = JsonSerializer.Deserialize<OccupancyForecastData>(v.ResultJson, Json);
                if (d is null) continue;
                var (total, points) = ForecastAccuracyCalculator.OccupancyPoints(d);
                var due = points.Where(p => p.Due <= asOf).ToList();
                var compared = new List<BacktestPoint>();
                if (due.Count > 0)
                {
                    var months = await actuals.OccupancyActualsAsync(userKey, now, v.VersionId, d.Months.Min(m => m.Month), asOf, ct);
                    var rates = months.Where(m => m.Rentable > 0).GroupBy(m => OccupancyForecaster.MonthOf(m.Month)).ToDictionary(g => g.Key.ToString("yyyy-MM"), g => (decimal)g.Sum(m => m.Occupied) / g.Sum(m => m.Rentable));
                    compared.AddRange(due.Where(p => rates.ContainsKey(p.Label)).Select(p => new BacktestPoint(p.Label, p.Predicted, rates[p.Label])));
                }
                notDue += total - compared.Count;
                scored.Add(ForecastAccuracyCalculator.Score(v, total, compared));
            }
        }
        var freshness = await reference.FreshnessAsync("LEASING", ct);
        var warnings = new List<string>
        {
            "Each published version is scored once its target date has passed and actuals exist: pace in beds at term start, occupancy in the month's share of rentable beds. Error is a weighted absolute percentage error, bias is signed (positive means it forecast too high). Beds and rates are never added together.",
        };
        if (rows.Count == 0) warnings.Add("No version has been published in your scope yet, so there is nothing to score.");
        else if (scored.All(s => s.ComparedPoints == 0)) warnings.Add("None of the published versions has reached its target date, so nothing can be compared with actuals yet.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, rows.Count, scored.Count(s => s.ComparedPoints > 0), 0));
        return new AccuracyReport(asOf, scored, ForecastAccuracyCalculator.ByModel(scored), notDue, status, freshness, warnings);
    }
}

/// <summary>Actuals for a stored version, read only over the version's own properties that the caller may still see (<c>app.fnAllowedProperty</c>).</summary>
public interface IForecastActualsStore
{
    /// <summary>Net leased beds at term start for the term, summed over the version's properties in scope; null when no snapshot at term start exists on or before the as-of date.</summary>
    Task<decimal?> PaceActualAsync(long userKey, DateTime now, Guid versionId, string termTypeCode, string academicYearCode, DateOnly asOf, CancellationToken ct);

    Task<IReadOnlyList<OccupancyHistoryRow>> OccupancyActualsAsync(long userKey, DateTime now, Guid versionId, DateOnly from, DateOnly asOf, CancellationToken ct);
}

public sealed class DapperForecastActualsStore(IDbConnectionFactory db) : IForecastActualsStore
{
    public async Task<decimal?> PaceActualAsync(long userKey, DateTime now, Guid versionId, string termTypeCode, string academicYearCode, DateOnly asOf, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<decimal?>(new CommandDefinition("""
            SELECT CAST(SUM(pc.NetLeasedBeds) AS DECIMAL(19,4))
            FROM app.ForecastVersion v
            JOIN app.ForecastVersionProperty vp ON vp.ForecastVersionKey = v.ForecastVersionKey
            JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = vp.PropertyKey
            JOIN dw.DimAcademicYear ay ON ay.AcademicYearCode = @academicYearCode
            CROSS APPLY sem.fnLeasingPaceCurve(ay.AcademicYearKey, @termTypeCode) pc
            WHERE v.PublicId = @versionId AND pc.PropertyKey = vp.PropertyKey AND pc.DaysBeforeTermStart = 0 AND pc.SnapshotDate <= @asOf
            """, new { userKey, now, versionId, termTypeCode, academicYearCode, asOf }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<OccupancyHistoryRow>> OccupancyActualsAsync(long userKey, DateTime now, Guid versionId, DateOnly from, DateOnly asOf, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<OccupancyHistoryRow>(new CommandDefinition("""
            SELECT DATEFROMPARTS(YEAR(x.SnapshotDate), MONTH(x.SnapshotDate), 1) AS Month, CAST(SUM(x.PhysicalOccupiedBeds) AS INT) AS Occupied, CAST(SUM(x.RentableBeds) AS INT) AS Rentable
            FROM app.ForecastVersion v
            JOIN app.ForecastVersionProperty vp ON vp.ForecastVersionKey = v.ForecastVersionKey
            JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = vp.PropertyKey
            JOIN sem.fnOccupancyTrend(@from, @asOf) x ON x.PropertyKey = vp.PropertyKey
            WHERE v.PublicId = @versionId
            GROUP BY DATEFROMPARTS(YEAR(x.SnapshotDate), MONTH(x.SnapshotDate), 1)
            """, new { userKey, now, versionId, from, asOf }, cancellationToken: ct))).ToList();
    }
}
