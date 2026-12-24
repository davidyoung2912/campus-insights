using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>Who answers for a figure, whether it is certified, from when its definition applies and what it cannot be used for.</summary>
public sealed record FigureGovernance(string OwnerRoleCode, string Certification, string? DefinitionVersion, DateOnly EffectiveFrom, IReadOnlyList<string> Limitations);

public static class FigureCertifications
{
    public const string Certified = "CERTIFIED";
    public const string Illustrative = "ILLUSTRATIVE";
    public const string NotCertified = "NOT_CERTIFIED";
}

/// <summary>
/// A figure that names a certified metric takes that metric's owner, certification and version. Any other is DataScope's own: owned by its dataset's role and
/// not certified. The limitations follow from how the dataset and figure are defined, so they cannot drift from them.
/// </summary>
public static class FigureRules
{
    /// <summary>A starting value, untuned: the date the DataScope definitions took effect.</summary>
    public static readonly DateOnly EffectiveFrom = new(2026, 12, 1);

    /// <summary>By dataset code: the role that answers for figures with no metric behind them. Starting choices, untuned.</summary>
    public static readonly IReadOnlyDictionary<string, string> Owners = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["WORK"] = "FACILITIES", ["RESULTS"] = "FINANCE", ["FUNNEL"] = "LEASING_MANAGER", ["RENEWALS"] = "LEASING_MANAGER", ["SERVICE"] = "PROPERTY_MANAGER",
        ["FEEDBACK"] = "PROPERTY_MANAGER", ["BEDS"] = "PROPERTY_MANAGER", ["EVENTS"] = "PROPERTY_MANAGER", ["AMENITY"] = "PROPERTY_MANAGER", ["CREW_JOBS"] = "FACILITIES",
        ["CONNECT_PACKAGES"] = "LEGAL_RISK", ["CONNECT_OBLIGATIONS"] = "LEGAL_RISK", ["TURNS"] = "FACILITIES", ["OCCUPANCY"] = "PROPERTY_MANAGER", ["LEASES"] = "LEASING_MANAGER", ["CANCELLATIONS"] = "LEASING_MANAGER",
        ["RECEIVABLES"] = "FINANCE", ["MARKETING"] = "MARKETING", ["PROJECTS"] = "DEVELOPMENT", ["MILESTONES"] = "DEVELOPMENT", ["STAFFING"] = "COO",
        ["INCIDENTS"] = "LEGAL_RISK", ["INSPECTIONS"] = "FACILITIES",
    };

    public static FigureGovernance Describe(DatasetDef dataset, MeasureDef measure, MetricDefinition? stored)
    {
        MetricDefinitionEntry? registered = null;
        if (measure.MetricCode is { } code) MetricRegistry.TryGet(code, out registered);
        var status = stored?.CertificationStatusCode ?? registered?.CertificationStatusCode;
        var certification = status is null ? FigureCertifications.NotCertified
            : MetricRegistry.IsCertified(status) ? FigureCertifications.Certified : FigureCertifications.Illustrative;

        var limits = new List<string>();
        if (dataset.Snapshot) limits.Add("A position at each property's latest monthly snapshot, never a sum over time.");
        if (dataset.MonthGrain) limits.Add("Whole complete months only.");
        if (!measure.Comparable) limits.Add("A position on the as-of date, so it is not compared with an earlier period.");
        else if (dataset.CompareNote is { } note) limits.Add(note);
        if (dataset.MinimumGroup is { } size) limits.Add($"Groups of fewer than {size} are not shown.");
        if (certification == FigureCertifications.NotCertified) limits.Add("Defined for DataScope only; not a certified metric.");

        return new(stored?.OwnerRoleCode ?? registered?.OwnerRoleCode ?? Owners.GetValueOrDefault(dataset.Code, "ANALYST"),
            certification, stored?.DefinitionVersion ?? registered?.Version, EffectiveFrom, limits);
    }
}
