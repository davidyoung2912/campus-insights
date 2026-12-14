namespace CampusInsights.Api.Metrics;

/// <summary>
/// What the store counts for one property and lease phase. Every field is a count or a sum, so the rates are worked out once, here, as ratios of sums
/// (docs/kpi-fixtures.md sections 42 and 43). <see cref="AnswerDays"/> is the sum of days from delivery to the resident's first answer over the <see cref="Answered"/> items.
/// </summary>
public sealed record CommsAggregate(Guid PropertyId, string PropertyName, string StageCode, int Issued, int Open, int Overdue, int Disputed, int AckIssued, int AckAcknowledged, int Answered, decimal AnswerDays);

/// <summary>A line of the page: a property and phase (or a total) with its counts and the two rates. A rate with nothing to divide by has no value, never 0.</summary>
public sealed record CommsLine(string? PropertyName, string? StageCode, int Issued, int Open, int Overdue, int Disputed, int AckIssued, int AckAcknowledged, decimal? AckRatePercent, int Answered, decimal? AnswerDays);

public static class ResidentCommsCalculator
{
    /// <summary>Acknowledged divided by acknowledgements issued, as a percentage with one decimal. No acknowledgements issued means no rate.</summary>
    public static decimal? AcknowledgementRate(int issued, int acknowledged) =>
        issued > 0 ? Math.Round(100m * acknowledged / issued, 1, MidpointRounding.AwayFromZero) : null;

    /// <summary>The sum of answer days divided by the number of items answered, with one decimal. Nothing answered means no value.</summary>
    public static decimal? AnswerTime(int answered, decimal answerDays) =>
        answered > 0 ? Math.Round(answerDays / answered, 1, MidpointRounding.AwayFromZero) : null;

    public static CommsLine Line(string? property, string? stage, IReadOnlyCollection<CommsAggregate> rows)
    {
        var issued = rows.Sum(r => r.Issued);
        var open = rows.Sum(r => r.Open);
        var overdue = rows.Sum(r => r.Overdue);
        var disputed = rows.Sum(r => r.Disputed);
        var ackIssued = rows.Sum(r => r.AckIssued);
        var ack = rows.Sum(r => r.AckAcknowledged);
        var answered = rows.Sum(r => r.Answered);
        var days = rows.Sum(r => r.AnswerDays);
        return new CommsLine(property, stage, issued, open, overdue, disputed, ackIssued, ack, AcknowledgementRate(ackIssued, ack), answered, AnswerTime(answered, days));
    }

    /// <summary>One line for each property and phase, then the per-property and overall lines are sums of the same rows (a ratio of sums, never an average of ratios).</summary>
    public static IReadOnlyList<CommsLine> ByPropertyAndPhase(IEnumerable<CommsAggregate> rows, IReadOnlyList<string> phaseOrder) =>
        rows.GroupBy(r => (r.PropertyName, r.StageCode))
            .OrderBy(g => g.Key.PropertyName, StringComparer.Ordinal).ThenBy(g => phaseOrder.ToList().IndexOf(g.Key.StageCode))
            .Select(g => Line(g.Key.PropertyName, g.Key.StageCode, g.ToList())).ToList();

    public static IReadOnlyList<CommsLine> ByProperty(IEnumerable<CommsAggregate> rows) =>
        rows.GroupBy(r => r.PropertyName).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => Line(g.Key, null, g.ToList())).ToList();

    public static CommsLine Total(IReadOnlyCollection<CommsAggregate> rows) => Line(null, null, rows);
}
