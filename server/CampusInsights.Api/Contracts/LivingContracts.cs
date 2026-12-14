namespace CampusInsights.Api.Contracts;

/// <summary>A page under a tab. Availability is LIVE (works end to end), PREVIEW (a read-only preview) or PLANNED (not built yet; the client lists it only under All sections).</summary>
public sealed record LivingPageData(string Key, string Label, string Route, string Availability);

public sealed record LivingTabData(string Key, string Label, string Route, string Area, IReadOnlyList<LivingPageData> Pages);

public sealed record LivingStageData(string Code, string Label, string Summary, string? NextStageCode);

/// <summary>The resident's own lease summary: given name, home (business codes) and the three lease dates. No resident, account or lease identifier.</summary>
public sealed record LivingProfileData(string FirstName, string PropertyName, string PropertyCode, string UnitCode, DateOnly LeaseStart, DateOnly LeaseEnd, DateOnly MoveInDate, int DaysToMoveIn, int DaysToLeaseEnd);

/// <summary>Everything the Living shell needs after sign-in: who, which lease phase, the navigation for it, and whether the phase changed since the resident last saw it.</summary>
public sealed record LivingMeData(
    LivingProfileData Profile,
    LivingStageData Stage,
    IReadOnlyList<LivingTabData> Tabs,
    bool PhaseChanged,
    bool IsDemo,
    bool DemoControls,
    int CatalogVersion,
    DateOnly Today);
