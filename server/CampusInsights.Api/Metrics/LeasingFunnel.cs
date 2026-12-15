namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the Campus Leasing funnel measures (LSG6). All are UNTUNED and listed in docs/kpi-fixtures.md section 60.</summary>
public static class LeasingFunnelParameters
{
    /// <summary>Leads made, and tours held, within this many days before today are measured.</summary>
    public const int WindowDays = 90;
    /// <summary>A lead is answered in time when a person marked it contacted within this many hours of its arrival.</summary>
    public const int ResponseHours = 24;
    /// <summary>A property with fewer leads than this is shown with a small-sample note, never compared.</summary>
    public const int SmallSample = 10;
}

/// <summary>One lead (a person's interest in one property, repeats merged) and what followed it. Counts only: no name, address or contact detail is read into a measure.</summary>
public sealed record FunnelLeadFact(Guid PropertyId, string PropertyCode, string PropertyName, DateTime CreatedAtUtc, DateTime? ContactedAtUtc, int RepeatCount, bool HasTour, bool HasApplication);

/// <summary>One staffed tour whose day has come. Status is BOOKED (no outcome recorded yet), ATTENDED or NO_SHOW.</summary>
public sealed record FunnelTourFact(Guid PropertyId, string PropertyCode, string PropertyName, string StatusCode, bool HasApplication);

/// <summary>A published property and whether its latest availability count is recent.</summary>
public sealed record FunnelListingFact(Guid PropertyId, string PropertyCode, string PropertyName, bool RecentCount);

/// <summary>One question a prospect sent about a property (LSG3) and when a person answered it (null until then). No note, name or address is read into a measure.</summary>
public sealed record FunnelQuestionFact(Guid PropertyId, string PropertyCode, string PropertyName, DateTime CreatedAtUtc, DateTime? AnsweredAtUtc);

public sealed record FunnelMeasure(string Code, string Title, string Unit, decimal? Value, int Numerator, int Denominator, string Status, string Basis);

/// <summary>
/// Campus Leasing funnel measures (LPF-001..008), pure. Every figure is a ratio of sums over the facts given, so a scope total is never an average of property ratios, and a measure with nothing to
/// divide is UNAVAILABLE, never 0. These describe what was recorded: none says why, none is a target, and none calls a figure good or bad. They have no registry metric code (they read the prospect
/// side's own records, not the data warehouse), so the codes are this feature's own.
/// </summary>
public static class LeasingFunnel
{
    public const string Available = "AVAILABLE";
    public const string Unavailable = "UNAVAILABLE";

    /// <summary>Answered in time over leads whose time is up or that were answered. A lead still inside its first hours is left out until it is answered or the time passes.</summary>
    public static FunnelMeasure LeadResponse(IReadOnlyCollection<FunnelLeadFact> leads, DateTime nowUtc)
    {
        var limit = TimeSpan.FromHours(LeasingFunnelParameters.ResponseHours);
        var due = leads.Where(l => l.ContactedAtUtc is not null || nowUtc - l.CreatedAtUtc >= limit).ToList();
        return Ratio("LPF-001", "Lead response", due.Count(l => l.ContactedAtUtc is { } c && c - l.CreatedAtUtc <= limit), due.Count,
            $"Leads a person marked contacted within {LeasingFunnelParameters.ResponseHours} hours, over leads that were answered or whose {LeasingFunnelParameters.ResponseHours} hours are up.");
    }

    public static FunnelMeasure LeadToTour(IReadOnlyCollection<FunnelLeadFact> leads) =>
        Ratio("LPF-002", "Lead to tour", leads.Count(l => l.HasTour), leads.Count, "Leads with a staffed tour booked (not cancelled) at the same property after the lead arrived, over leads.");

    public static FunnelMeasure LeadToApplication(IReadOnlyCollection<FunnelLeadFact> leads) =>
        Ratio("LPF-003", "Lead to application", leads.Count(l => l.HasApplication), leads.Count, "Leads whose verified email later handed an application off at the same property, over leads. The application system is simulated.");

    public static FunnelMeasure TourToApplication(IReadOnlyCollection<FunnelTourFact> tours)
    {
        var attended = tours.Where(t => t.StatusCode == "ATTENDED").ToList();
        return Ratio("LPF-004", "Tour to application", attended.Count(t => t.HasApplication), attended.Count, "Attended tours followed by an application hand-off for the same email and property, over attended tours.");
    }

    public static FunnelMeasure NoShow(IReadOnlyCollection<FunnelTourFact> tours)
    {
        var recorded = tours.Where(t => t.StatusCode is "ATTENDED" or "NO_SHOW").ToList();
        return Ratio("LPF-005", "Tour no-show", recorded.Count(t => t.StatusCode == "NO_SHOW"), recorded.Count, "Tours recorded as a no-show, over tours with an outcome recorded. Tours with no outcome yet are not counted.");
    }

    /// <summary>Repeat submissions merged into a lead, over all submissions (leads plus repeats).</summary>
    public static FunnelMeasure Duplicates(IReadOnlyCollection<FunnelLeadFact> leads)
    {
        var repeats = leads.Sum(l => l.RepeatCount);
        return Ratio("LPF-006", "Duplicate rate", repeats, leads.Count + repeats, "Repeat submissions of the same email and property within 90 days (kept as one lead), over every submission.");
    }

    /// <summary>Availability accuracy cannot be checked: no record says how many beds were truly open. What can be said is how fresh the count behind the figure is.</summary>
    public static FunnelMeasure AvailabilityFreshness(IReadOnlyCollection<FunnelListingFact> listings) =>
        Ratio("LPF-007", "Availability freshness", listings.Count(l => l.RecentCount), listings.Count,
            "Published properties whose latest property count is recent enough to show open beds, over published properties. This is freshness, not accuracy: nothing records how many beds were truly open.");

    /// <summary>Same rule as lead response, for questions: answered within the response time, over questions that were answered or whose time is up.</summary>
    public static FunnelMeasure QuestionResponse(IReadOnlyCollection<FunnelQuestionFact> questions, DateTime nowUtc)
    {
        var limit = TimeSpan.FromHours(LeasingFunnelParameters.ResponseHours);
        var due = questions.Where(q => q.AnsweredAtUtc is not null || nowUtc - q.CreatedAtUtc >= limit).ToList();
        return Ratio("LPF-008", "Question response", due.Count(q => q.AnsweredAtUtc is { } a && a - q.CreatedAtUtc <= limit), due.Count,
            $"Questions a person marked answered within {LeasingFunnelParameters.ResponseHours} hours, over questions that were answered or whose {LeasingFunnelParameters.ResponseHours} hours are up. A question is not a lead, so it is not in the lead measures.");
    }

    public static IReadOnlyList<FunnelMeasure> All(IReadOnlyCollection<FunnelLeadFact> leads, IReadOnlyCollection<FunnelTourFact> tours, IReadOnlyCollection<FunnelListingFact> listings, IReadOnlyCollection<FunnelQuestionFact> questions, DateTime nowUtc) =>
        [LeadResponse(leads, nowUtc), LeadToTour(leads), LeadToApplication(leads), TourToApplication(tours), NoShow(tours), Duplicates(leads), AvailabilityFreshness(listings), QuestionResponse(questions, nowUtc)];

    public static bool IsSmallSample(int leads) => leads < LeasingFunnelParameters.SmallSample;

    private static FunnelMeasure Ratio(string code, string title, int numerator, int denominator, string basis) =>
        denominator == 0
            ? new(code, title, "percent", null, numerator, 0, Unavailable, basis)
            : new(code, title, "percent", Math.Round(100m * numerator / denominator, 1), numerator, denominator, Available, basis);
}
