using System.Text.Json;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Baseline forecasts, forecast versions and (13b) scenarios and the accuracy report. Ids are public GUIDs; no property row or person is identified.

public sealed record BacktestPointData(string Label, decimal Predicted, decimal Actual);

public sealed record BacktestData(int Count, decimal? Wape, decimal? Bias, IReadOnlyList<BacktestPointData> Points);

public sealed record PaceForecastData(string MetricCode, string TermTypeCode, string? AcademicYearCode, DateOnly? TermStartDate, int? DaysBeforeTermStart, decimal? CurrentNetLeasedBeds, decimal? TargetBeds,
    decimal? CurrentRate, decimal? ForecastNetLeasedBeds, decimal? RangeLow, decimal? RangeHigh, decimal? ForecastRate, int EarlierTerms, string? UnavailableReason, string Method, string Label,
    BacktestData Backtest, int PropertiesInScope);

public sealed record OccupancyForecastMonthData(DateOnly Month, int Horizon, decimal? Rate, decimal? RangeLow, decimal? RangeHigh, string? UnavailableReason);

public sealed record OccupancyForecastData(string MetricCode, DateOnly? LatestMonth, decimal? LatestRate, int HorizonMonths, IReadOnlyList<OccupancyForecastMonthData> Months, BacktestData Backtest,
    string Method, string Label, int PropertiesInScope);

public sealed record ForecastVersionData(Guid VersionId, string ModelCode, string SubjectCode, int VersionNumber, string StatusCode, DateOnly AsOfDate, int? HorizonMonths, string? Note, bool IsAuthor,
    DateTime CreatedAtUtc, DateTime? ReviewedAtUtc, DateTime? PublishedAtUtc, DateTime? SupersededAtUtc, string Label);

public sealed record ForecastVersionDetailData(ForecastVersionData Version, JsonElement Result);

public sealed record ForecastVersionList(IReadOnlyList<ForecastVersionData> Items);

/// <summary>Creates a DRAFT: the baseline for the scope at the as-of date, stored as it was computed. The filters narrow the author's own scope.</summary>
public sealed record CreateForecastVersionRequest(string? ModelCode, string? TermType, int? HorizonMonths, string? Note, Guid? RegionId, Guid? MarketId, Guid? CampusId, Guid? PropertyId, DateOnly? AsOfDate);

public static class ForecastMapper
{
    public static BacktestData Map(BacktestSummary b) => new(b.Count, b.Wape, b.Bias, b.Points.Select(p => new BacktestPointData(p.Label, p.Predicted, p.Actual)).ToList());

    public static PaceForecastData Map(PaceForecastResult r) =>
        r.Forecast is not { } f
            ? new PaceForecastData(MetricRegistry.LeasingPaceForecastCode, r.TermTypeCode, null, null, null, null, null, null, null, null, null, null, 0, UnavailableReason.NoData.ToString(), ForecastParameters.PaceBasis,
                "BASELINE", Map(BacktestSummary.From([])), r.Properties.Count)
            : new PaceForecastData(MetricRegistry.LeasingPaceForecastCode, r.TermTypeCode, f.YearCode, f.TermStart, f.DaysBefore, f.CurrentNet, f.Target, f.CurrentRate, f.ForecastNet, f.Low, f.High, f.ForecastRate,
                f.HistoryTerms, f.Reason?.ToString(), ForecastParameters.PaceBasis, "BASELINE", Map(f.Backtest), r.Properties.Count);

    public static OccupancyForecastData Map(OccupancyForecastResult r) =>
        new(MetricRegistry.OccupancyForecastCode, r.Forecast.LatestMonth, r.Forecast.LatestRate, r.HorizonMonths,
            r.Forecast.Months.Select(m => new OccupancyForecastMonthData(m.Month, m.Horizon, m.Rate, m.Low, m.High, m.Reason?.ToString())).ToList(), Map(r.Forecast.Backtest),
            ForecastParameters.OccupancyBasis, "BASELINE", r.Properties.Count);

    public static string LabelOf(string status) => status switch
    {
        "PUBLISHED" => "PUBLISHED: certified forecast version",
        "SUPERSEDED" => "SUPERSEDED: replaced by a later published version",
        "REVIEWED" => "REVIEWED: waiting to be published",
        "DISCARDED" => "DISCARDED",
        _ => "DRAFT: not yet reviewed",
    };

    public static ForecastVersionData Map(Data.ForecastVersionRow r, long viewerKey) =>
        new(r.VersionId, r.ModelCode, r.SubjectCode, r.VersionNumber, r.StatusCode, r.AsOfDate, r.HorizonMonths, r.NoteText, r.AuthorKey == viewerKey, r.CreatedAtUtc, r.ReviewedAtUtc, r.PublishedAtUtc,
            r.SupersededAtUtc, LabelOf(r.StatusCode));
}
