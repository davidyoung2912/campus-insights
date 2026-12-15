namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the Campus Crew measures (CRW6). All are UNTUNED and listed in docs/kpi-fixtures.md section 54f.</summary>
public static class CrewPerformanceParameters
{
    /// <summary>Jobs offered within this many days before today are measured.</summary>
    public const int WindowDays = 90;
    /// <summary>A document that ends within this many days counts as expiring.</summary>
    public const int ExpiryWarnDays = 30;
    /// <summary>A company with fewer jobs than this is shown with a small-sample note, never ranked.</summary>
    public const int SmallSample = 5;
}

/// <summary>One offered job and what happened to it. Dates are UTC; counts are of records, never names.</summary>
public sealed record CrewJobFact(
    Guid CompanyId, string CompanyName, string StatusCode, DateTime OfferedAtUtc, DateTime? DecidedAtUtc, DateTime WindowDate,
    string? VisitStatusCode, DateTime? CompletedAtUtc, int ChecklistDone, int BeforePictures, int AfterPictures, int ReworkRounds, string? LastDecision);

/// <summary>One compliance document of a company: its code and the day it ends.</summary>
public sealed record CrewDocumentFact(Guid CompanyId, string DocumentCode, DateTime ExpiryDate);

/// <summary>One measure: a ratio of sums (or an average of hours over a count). A measure with nothing to divide is UNAVAILABLE, never 0.</summary>
public sealed record CrewMeasure(string Code, string Title, string Unit, decimal? Value, int Numerator, int Denominator, string Status, string Basis);

/// <summary>Crew measures, in one place and pure. Every ratio is a ratio of sums over the jobs given, so a scope total is never an average of company ratios.</summary>
public static class CrewPerformance
{
    public const string Available = "AVAILABLE";
    public const string Unavailable = "UNAVAILABLE";

    public static CrewMeasure Acceptance(IReadOnlyCollection<CrewJobFact> jobs)
    {
        var accepted = jobs.Where(j => j.StatusCode == "ACCEPTED" && j.DecidedAtUtc is not null).ToList();
        var hours = accepted.Sum(j => (j.DecidedAtUtc!.Value - j.OfferedAtUtc).TotalHours);
        return accepted.Count == 0
            ? Make("CRW-001", "Acceptance time", "hours", null, 0, 0, "Average hours from the offer to the company accepting it, over accepted jobs.")
            : Make("CRW-001", "Acceptance time", "hours", Math.Round((decimal)(hours / accepted.Count), 1), accepted.Count, accepted.Count, "Average hours from the offer to the company accepting it, over accepted jobs.");
    }

    public static CrewMeasure DeclineRate(IReadOnlyCollection<CrewJobFact> jobs)
    {
        var decided = jobs.Count(j => j.StatusCode is "ACCEPTED" or "DECLINED");
        return Ratio("CRW-002", "Decline rate", jobs.Count(j => j.StatusCode == "DECLINED"), decided, "Declined offers over offers the company answered.");
    }

    public static CrewMeasure FirstTimeFix(IReadOnlyCollection<CrewJobFact> jobs)
    {
        var closed = jobs.Where(j => j.LastDecision is "ACCEPTED" or "REJECTED").ToList();
        return Ratio("CRW-003", "First-time fix", closed.Count(j => j.LastDecision == "ACCEPTED" && j.ReworkRounds == 0), closed.Count,
            "Jobs the property accepted without sending any back, over jobs the property has closed (accepted or rejected).");
    }

    public static CrewMeasure ReworkRate(IReadOnlyCollection<CrewJobFact> jobs)
    {
        var reviewed = jobs.Where(j => j.LastDecision is not null).ToList();
        return Ratio("CRW-004", "Rework rate", reviewed.Count(j => j.ReworkRounds > 0), reviewed.Count, "Jobs sent back at least once, over jobs the property has reviewed.");
    }

    /// <summary>A visit that finished after the day of its window is a late finish. A visit sent back for rework has no finish yet and is left out until it is handed over again.</summary>
    public static CrewMeasure LateFinish(IReadOnlyCollection<CrewJobFact> jobs)
    {
        var done = jobs.Where(j => j.CompletedAtUtc is not null).ToList();
        return Ratio("CRW-005", "Late finish", done.Count(j => j.CompletedAtUtc!.Value.Date > j.WindowDate.Date), done.Count,
            "Visits finished after the day they were booked for, over visits handed over. This is the booked window, not a contract term.");
    }

    public static CrewMeasure EvidenceCompleteness(IReadOnlyCollection<CrewJobFact> jobs, int checklistTotal)
    {
        var done = jobs.Where(j => j.CompletedAtUtc is not null).ToList();
        return Ratio("CRW-006", "Evidence completeness", done.Count(j => j.ChecklistDone >= checklistTotal && j.BeforePictures > 0 && j.AfterPictures > 0), done.Count,
            "Handed-over visits with every checklist item ticked and a before and an after sample picture, over visits handed over.");
    }

    public static CrewMeasure ComplianceExpiry(IReadOnlyCollection<CrewDocumentFact> docs, DateOnly today)
    {
        var limit = today.AddDays(CrewPerformanceParameters.ExpiryWarnDays);
        return Ratio("CRW-007", "Compliance expiry", docs.Count(d => DateOnly.FromDateTime(d.ExpiryDate) <= limit), docs.Count,
            $"Documents that have ended or end within {CrewPerformanceParameters.ExpiryWarnDays} days, over documents on file.");
    }

    public static IReadOnlyList<CrewMeasure> All(IReadOnlyCollection<CrewJobFact> jobs, IReadOnlyCollection<CrewDocumentFact> docs, DateOnly today, int checklistTotal) =>
        [Acceptance(jobs), DeclineRate(jobs), FirstTimeFix(jobs), ReworkRate(jobs), LateFinish(jobs), EvidenceCompleteness(jobs, checklistTotal), ComplianceExpiry(docs, today)];

    public static bool IsSmallSample(int jobs) => jobs < CrewPerformanceParameters.SmallSample;

    private static CrewMeasure Ratio(string code, string title, int numerator, int denominator, string basis) =>
        denominator == 0
            ? Make(code, title, "percent", null, numerator, 0, basis)
            : Make(code, title, "percent", Math.Round(100m * numerator / denominator, 1), numerator, denominator, basis);

    private static CrewMeasure Make(string code, string title, string unit, decimal? value, int n, int d, string basis) =>
        new(code, title, unit, value, n, d, value is null ? Unavailable : Available, basis);
}
