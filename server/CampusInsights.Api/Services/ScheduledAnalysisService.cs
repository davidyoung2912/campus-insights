using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Services;

/// <summary>A saved analysis ready to be made into a file, with what the file should say about which arrangement was run.</summary>
public sealed record ScheduledAnalysis(AnalysisSpec Spec, IReadOnlyList<string> Notes);

/// <summary>
/// The saved analysis behind a DataScope report (docs/datascope-pivot-gaps-plan.md, P6), as it stands and as the person the file is for may open it:
/// their own, one shared with a role they hold, or one shared by link. Checked when the report is saved and again on every run and download.
/// </summary>
public interface IScheduledAnalysisService
{
    Task<ScheduledAnalysis> ResolveAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, CancellationToken ct);
}

public sealed class ScheduledAnalysisService(IAnalysisStore store, IUserStore users, IClock clock) : IScheduledAnalysisService
{
    public const string FixedPeriodCode = "fixed_period";

    public async Task<ScheduledAnalysis> ResolveAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, CancellationToken ct)
    {
        if (!Guid.TryParse(spec.Filters.GetValueOrDefault(ExportCatalog.AnalysisKey), out var id)) throw ApiException.Invalid("Choose a saved analysis.");
        var row = await store.FindAsync(user.Id, await users.RolesAsync(user.Id, clock.UtcNow, ct), id, ct) ?? throw ApiException.NotFound();
        if (row.Kind != SavedKinds.Analysis || SavedRules.Read(row.Address) is not { } read || SavedRules.ToSpec(row.Address) is not { } analysis)
            throw ApiException.Invalid("Only a saved table can be scheduled, not a story or a method view.");
        if (!read.Dataset.OpenTo(permissions) || !read.Measures.All(m => m.Permission is null || permissions.Contains(m.Permission))) throw ApiException.Forbidden();

        // Chosen end dates do not move, so a repeat of them must have been meant.
        var fixedPeriod = analysis.Period?.To is not null;
        if (fixedPeriod && spec.Filters.GetValueOrDefault(ExportCatalog.FixedPeriodKey) != ExportCatalog.Confirmed)
            throw new ApiException(FixedPeriodCode, "This analysis has chosen dates, so every run would cover the same period. Confirm that, or save it without an end date.", StatusCodes.Status409Conflict);

        return new(analysis,
        [
            $"Saved analysis: {row.Name}. Last changed (UTC): {row.UpdatedAtUtc:yyyy-MM-dd HH:mm}.",
            fixedPeriod ? "The analysis has chosen dates, so each run covers the same period." : "The analysis has no chosen end date, so each run reads up to the current date.",
        ]);
    }
}
