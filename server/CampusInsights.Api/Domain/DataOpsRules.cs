using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>What a data administrator can do to a dataset feed in the demonstration (SCN-010): make it stale, partial or failed, then recover it.</summary>
public enum DataOpsAction { Stale, Partial, Failed, Recover }

/// <summary>The rows a change writes: one pipeline run, the dataset's new state, and a data quality result for each active rule on the dataset.</summary>
public sealed record DataOpsPlan(string RunStatus, long RowsRead, long RowsWritten, long RowsRejected, string? ErrorSummary, string DatasetStatus, bool TouchLastRefresh, DateTime NextExpectedAtUtc,
    string QualityStatus, long QualityFailed, string QualitySummary);

/// <summary>
/// Pure rules for dataset health and the SCN-010 stale or partial feed and its recovery. Nothing here reads or writes data; the store applies the plan inside one transaction.
/// The data is synthetic, so a "failure" is a demonstration the administrator starts: it changes the dataset's recorded status, and every dashboard that reads that dataset then
/// shows the same status through the existing freshness path.
/// </summary>
public static class DataOps
{
    public const string Current = "CURRENT";
    public const string Stale = "STALE";
    public const string Partial = "PARTIAL";
    public const string Uncertified = "UNCERTIFIED";
    public const string Unavailable = "UNAVAILABLE";

    /// <summary>How long a partial load keeps rows: the rest is recorded as rejected.</summary>
    public const int PartialKeepPercent = 60;

    public static readonly IReadOnlySet<string> Statuses = new HashSet<string>(StringComparer.Ordinal) { Current, Stale, Partial, Uncertified, Unavailable };
    public static readonly IReadOnlySet<string> QualityStatuses = new HashSet<string>(StringComparer.Ordinal) { "PASS", "WARN", "FAIL" };

    /// <summary>The order of seriousness: a bigger number is worse.</summary>
    public static int Rank(string status) => status switch { Unavailable => 4, Stale => 3, Partial => 2, Uncertified => 1, _ => 0 };

    /// <summary>The worst of the given statuses, or CURRENT when there are none.</summary>
    public static string Worst(IEnumerable<string> statuses) => statuses.OrderByDescending(Rank).FirstOrDefault() ?? Current;

    public static string Guidance(string status) => status switch
    {
        Current => "Refreshed and within its expected window.",
        Stale => "The source feed has not arrived. Dashboards show STALE and hold back current-period interpretation. Check the source, then reload.",
        Partial => "Part of the feed was rejected. Figures may be incomplete; dashboards say so. Fix the rejected rows, then reload.",
        Unavailable => "The last load failed and there is no usable data. Dashboards show no figures from this dataset until it is reloaded.",
        Uncertified => "The data loaded but has not been certified. Figures are shown as uncertified.",
        _ => "Status not recognised.",
    };

    public static bool TryParseAction(string? text, out DataOpsAction action)
    {
        action = text?.Trim().ToUpperInvariant() switch
        {
            "STALE" => DataOpsAction.Stale,
            "PARTIAL" => DataOpsAction.Partial,
            "FAILED" => DataOpsAction.Failed,
            "RECOVER" => DataOpsAction.Recover,
            _ => (DataOpsAction)(-1),
        };
        return Enum.IsDefined(action);
    }

    /// <summary>Why the action cannot run on a dataset in this status, or null. A fault is started only on a healthy feed and recovery only on an unhealthy one.</summary>
    public static string? Problem(DataOpsAction action, string currentStatus) => action switch
    {
        DataOpsAction.Recover => currentStatus == Current ? "This dataset is already current. There is nothing to recover." : null,
        _ => currentStatus == Current ? null : $"This dataset is already {currentStatus}. Recover it first.",
    };

    /// <summary>What to write for an action. <paramref name="rowsLoaded"/> is the dataset's recorded row count, which no action changes.</summary>
    public static DataOpsPlan Plan(DataOpsAction action, DateTime nowUtc, long rowsLoaded)
    {
        var next = nowUtc.AddDays(1);
        switch (action)
        {
            case DataOpsAction.Stale:
                return new DataOpsPlan("FAILED", 0, 0, 0, "Simulation: the source feed missed its scheduled refresh.", Stale, false, nowUtc.AddHours(-26), "FAIL", 1, "The expected feed did not arrive.");
            case DataOpsAction.Partial:
                var written = rowsLoaded * PartialKeepPercent / 100;
                return new DataOpsPlan("PARTIAL", rowsLoaded, written, rowsLoaded - written, "Simulation: part of the feed was rejected.", Partial, true, next, "FAIL", rowsLoaded - written,
                    $"{(rowsLoaded - written).ToString("N0", CultureInfo.InvariantCulture)} of {rowsLoaded.ToString("N0", CultureInfo.InvariantCulture)} rows were rejected.");
            case DataOpsAction.Failed:
                return new DataOpsPlan("FAILED", 0, 0, 0, "Simulation: the load failed.", Unavailable, false, nowUtc.AddHours(-2), "FAIL", 1, "The load failed before any rows were written.");
            default:
                return new DataOpsPlan("SUCCEEDED", rowsLoaded, rowsLoaded, 0, null, Current, true, next, "PASS", 0, "Recovered: the reload passed validation.");
        }
    }

    /// <summary>The pipeline code recorded for an action, so the history says what happened.</summary>
    public static string PipelineCode(DataOpsAction action, string datasetCode) => (action == DataOpsAction.Recover ? "RECOVERY-" : "SIMULATION-") + datasetCode;

    public static bool IsDatasetCode(string? code) => !string.IsNullOrEmpty(code) && code.Length <= 80 && code.All(ch => ch is (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '_');
}
