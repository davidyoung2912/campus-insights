namespace CampusInsights.Api.Domain.DataScope;

/// <summary>
/// One thing worth a look: a member, the figure it holds, what it is read against and the analysis that opens it. <c>Other</c> is the middle of the group (gap), the same
/// time a year before (change) or the figure where the run began (run).
/// </summary>
public sealed record LookCard(string Kind, string Measure, string MeasureLabel, string Unit, string Key, string Label, decimal Value, decimal Other,
    string? Direction, int? Months, string? FromMonth, string? ToMonth, AnalysisSpec? Spec);

/// <summary>How "Where to look" chooses. Starting values, untuned.</summary>
public static class LookLimits
{
    /// <summary>A rate resting on fewer records than this never headlines.</summary>
    public const decimal MinimumSize = 5;
    public const int MinimumPeers = 3;
    public const int MinimumMoves = 3;
}

public static class LookKinds
{
    public const string Gap = "GAP";
    public const string Change = "CHANGE";
    public const string Run = "RUN";
}

/// <summary>The largest peer gap, the largest change and the longest run, by fixed rules. It says where to look, never why.</summary>
public static class Looks
{
    private static bool BigEnough(MeasureDef m, Cell c) => m.AddsUp || (c.Denominator ?? 0) >= LookLimits.MinimumSize;

    /// <summary>The member furthest from the middle of the group. Rows are one field deep.</summary>
    public static LookCard? Gap(MeasureDef measure, IReadOnlyList<ResultRow> rows)
    {
        var members = rows.Where(r => r.Depth == 1 && !r.IsOther && r.Total[0].Value is not null && BigEnough(measure, r.Total[0])).ToList();
        if (members.Count < LookLimits.MinimumPeers) return null;
        var sorted = members.Select(r => r.Total[0].Value!.Value).Order().ToList();
        var middle = (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2;
        var far = members.OrderByDescending(r => Math.Abs(r.Total[0].Value!.Value - middle)).ThenBy(r => r.Path[0].Key, StringComparer.Ordinal).First();
        var value = far.Total[0].Value!.Value;
        return value == middle ? null : Card(LookKinds.Gap, measure, far.Path[0], value, middle, value > middle);
    }

    /// <summary>The member holding the largest part of the change, scored as "Explain this number" scores it. Rows carry a comparison.</summary>
    public static LookCard? Change(MeasureDef measure, IReadOnlyList<ResultRow> rows)
    {
        var members = rows.Where(r => r.Depth == 1 && !r.IsOther && r.Total[0].Value is not null && r.Total[0].Compare is not null && BigEnough(measure, r.Total[0])).ToList();
        var parts = Explainer.Members(measure, members);
        if (parts is null || parts.Count < 2) return null;
        var top = parts.OrderByDescending(p => Math.Abs(p.Change)).ThenBy(p => p.Key, StringComparer.Ordinal).First();
        if (top.Value is not { } value || top.Compare is not { } before || value == before) return null;
        return Card(LookKinds.Change, measure, new Member(top.Key, top.Label), value, before, value > before);
    }

    /// <summary>The member that has moved the same way for the most months in a row. Rows are a member field over months.</summary>
    public static LookCard? Run(MeasureDef measure, IReadOnlyList<ResultRow> rows, string? leaveOut = null)
    {
        LookCard? best = null;
        var bestMove = 0m;
        foreach (var member in rows.Where(r => r.Depth == 2 && !r.IsOther && !r.Path[0].Key.Equals(ResultShaper.OtherKey, StringComparison.Ordinal)).GroupBy(r => r.Path[0].Key).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var months = member.Where(r => r.Path[1].Key != leaveOut && r.Total[0].Value is not null && BigEnough(measure, r.Total[0]))
                .OrderBy(r => r.Path[1].Key, StringComparer.Ordinal).ToList();
            var start = 0;
            var sign = 0;
            for (var i = 1; i < months.Count; i++)
            {
                var step = Next(months[i - 1].Path[1].Key, months[i].Path[1].Key) ? Math.Sign(months[i].Total[0].Value!.Value - months[i - 1].Total[0].Value!.Value) : 0;
                if (step == 0 || step != sign) start = i - 1;
                sign = step;
                var moves = step == 0 ? 0 : i - start;
                if (moves < LookLimits.MinimumMoves) continue;
                var (first, last) = (months[start].Total[0].Value!.Value, months[i].Total[0].Value!.Value);
                var move = first == 0 ? 0 : Math.Abs((last - first) / first);
                if (best is null || moves > best.Months || (moves == best.Months && move > bestMove))
                {
                    best = Card(LookKinds.Run, measure, months[i].Path[0], last, first, sign > 0) with { Months = moves, FromMonth = months[start].Path[1].Key, ToMonth = months[i].Path[1].Key };
                    bestMove = move;
                }
            }
        }
        return best;
    }

    private static bool Next(string month, string after) =>
        DateOnly.TryParse(month + "-01", System.Globalization.CultureInfo.InvariantCulture, out var d) && d.AddMonths(1).ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture) == after;

    private static LookCard Card(string kind, MeasureDef measure, Member member, decimal value, decimal other, bool up) =>
        new(kind, measure.Code, measure.Label, measure.Unit, member.Key, member.Label, value, other, up ? "UP" : "DOWN", null, null, null, null);
}
