namespace CampusInsights.Api.Domain;

/// <summary>
/// The kill switches for Winston's proposals and briefing (X7). <c>Winston:Enabled</c> false turns the whole of it off (questions, the briefing and every proposal); <c>Winston:DisabledKinds</c>
/// lists proposal kinds to switch off one by one. Both are configuration, so a change needs no deployment of code. The default is on.
/// </summary>
public sealed class WinstonOptions
{
    public const string Section = "Winston";
    public bool Enabled { get; set; } = true;
    public string[] DisabledKinds { get; set; } = [];

    /// <summary>The proposal kinds that are off: all of them when Winston is off, otherwise the listed ones that exist.</summary>
    public IReadOnlySet<string> DisabledSet() =>
        Enabled
            ? DisabledKinds.Where(k => WinstonProposalCatalogue.All.Any(x => x.Code == k)).ToHashSet(StringComparer.Ordinal)
            : WinstonProposalCatalogue.All.Select(k => k.Code).ToHashSet(StringComparer.Ordinal);
}

/// <summary>Counts of proposals by kind and outcome, as the use report shows them.</summary>
public sealed record ProposalCount(string KindCode, string OutcomeCode, int Total);

/// <summary>
/// The use report (X7): offered, confirmed and dismissed per kind, and a rough estimate of time saved. The minutes are starting values (UNTUNED), shown to administrators only and never to
/// an individual (decision 8), and they are an estimate of effort avoided, not a measurement.
/// </summary>
public static class WinstonUseReport
{
    /// <summary>Estimated minutes a confirmed step saves against doing it by hand. UNTUNED.</summary>
    public const int MinutesPerConfirmedStep = 3;
    public const int DefaultDays = 30;

    public sealed record KindRow(string KindCode, string Title, int Tier, int Offered, int Confirmed, int Dismissed, double? AcceptanceRate);

    public static IReadOnlyList<KindRow> ByKind(IReadOnlyList<ProposalCount> counts) =>
        WinstonProposalCatalogue.All.Select(k =>
        {
            int Sum(string outcome) => counts.Where(c => c.KindCode == k.Code && c.OutcomeCode == outcome).Sum(c => c.Total);
            var offered = Sum(ProposalOutcomes.Offered);
            var confirmed = Sum(ProposalOutcomes.Confirmed);
            return new KindRow(k.Code, k.Title, k.Tier, offered, confirmed, Sum(ProposalOutcomes.Dismissed), offered > 0 ? Math.Round((double)confirmed / offered, 3) : null);
        }).ToList();

    /// <summary>Only a step that changed something counts: navigation saves no entry work.</summary>
    public static int EstimatedMinutesSaved(IReadOnlyList<KindRow> rows) =>
        rows.Where(r => WinstonProposalCatalogue.TryGet(r.KindCode, out var k) && k!.Effect != ProposalEffects.Navigate).Sum(r => r.Confirmed) * MinutesPerConfirmedStep;
}
