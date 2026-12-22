namespace CampusInsights.Api.Domain;

/// <summary>
/// Pure rules for access (Phase 16 part D): the four access domains (IAM-005), temporary delegation (IAM-004) and periodic access review (IAM-006). Every limit is a starting value.
/// </summary>
public static class AccessRules
{
    public const string Employee = "EMPLOYEE";
    public const string Investor = "INVESTOR";
    public const string UniversityPartner = "UNIVERSITY_PARTNER";
    public const string PlatformAdmin = "PLATFORM_ADMIN";
    /// <summary>Campus Living residents (CL2): one permission family, LIVING.*, and nothing else.</summary>
    public const string Resident = "RESIDENT";
    /// <summary>The Campus apps (CE4): each outside audience is its own domain with one permission and nothing else. VENDOR is Campus Crew; CONNECT is the Campus Connect partner portal (separate from UNIVERSITY_PARTNER, which uses the Insights Partnerships screens).</summary>
    public const string Family = "FAMILY";
    public const string Vendor = "VENDOR";
    public const string Prospect = "PROSPECT";
    public const string Connect = "CONNECT";
    /// <summary>Staff who work in Campus Leasing (LSG8): their own domain and permissions, scoped to assigned properties, with no reach into Campus Insights.</summary>
    public const string LeasingStaff = "LEASING_STAFF";

    /// <summary>A roommate who is not a leaseholder (LVP1): their own domain, so no resident endpoint (balance, repairs, renewal) can be reached.</summary>
    public const string Household = "HOUSEHOLD";
    /// <summary>Staff who work in Campus Living (LVP1): assistants, community managers and front desk, scoped to assigned properties, with no reach into Campus Insights.</summary>
    public const string LivingStaff = "LIVING_STAFF";

    public static readonly IReadOnlyList<string> Domains = [Employee, Investor, UniversityPartner, PlatformAdmin, Resident, Family, Vendor, Prospect, Connect, LeasingStaff, Household, LivingStaff];

    /// <summary>
    /// The audience an endpoint belongs to, from the permissions it requires: Campus Living (any <c>LIVING.*</c>) or one of the four Campus apps (their one <c>USE</c> permission, matched exactly
    /// because <c>LEASING.READ</c> is an ordinary staff permission). Null for a staff endpoint, including one that lists no permission and one that mixes audiences.
    /// </summary>
    public static string? AudienceOf(IReadOnlyCollection<string> codes)
    {
        if (codes.Count == 0) return null;
        var first = AudienceOfCode(codes.First());
        return first is not null && codes.All(c => AudienceOfCode(c) == first) ? first : null;
    }

    private static string? AudienceOfCode(string code) => code switch
    {
        "FAMILY.USE" => "FAMILY",
        "CREW.USE" => "CREW",
        "LEASING.USE" => "LEASING",
        "LEASINGTEAM.USE" or "LEASINGTEAM.LEADS" or "LEASINGTEAM.TOURS" or "LEASINGTEAM.MANAGE" or "LEASINGTEAM.MARKETING" => "LEASING_TEAM",
        "CONNECT.USE" => "CONNECT",
        "HOUSEHOLD.USE" => "HOUSEHOLD",
        "LIVINGTEAM.USE" or "LIVINGDESK.USE" or "LIVINGASSIST.USE" or "LIVINGMANAGE.USE" => "LIVING_TEAM",
        _ => code.StartsWith("LIVING.", StringComparison.Ordinal) ? "LIVING" : null,
    };

    /// <summary>The audience an access domain belongs to, or null for the staff domains.</summary>
    public static string? AudienceForDomain(string domain) => domain switch
    {
        Resident => "LIVING", Family => "FAMILY", Vendor => "CREW", Prospect => "LEASING", Connect => "CONNECT", LeasingStaff => "LEASING_TEAM",
        Household => "HOUSEHOLD", LivingStaff => "LIVING_TEAM", _ => null,
    };

    /// <summary>The products stay apart: a person of an audience reaches only that audience's endpoints, and staff reach none of them.</summary>
    public static bool AudienceAllows(string domain, IReadOnlyCollection<string> codes) => string.Equals(AudienceForDomain(domain), AudienceOf(codes), StringComparison.Ordinal);

    /// <summary>The longest a delegation may last, in days, and the shortest reason that explains one.</summary>
    public const int MaxDelegationDays = 30;
    public const int MinReasonLength = 10;
    public const int MaxReasonLength = 500;

    /// <summary>A grant is flagged when its user has not signed in for this many days, when it was last reviewed (or granted, if never reviewed) longer ago than the cycle, or when it ends within the warning window.</summary>
    public const int InactiveUserDays = 90;
    public const int ReviewCycleDays = 180;
    public const int ExpiringSoonDays = 14;

    public const string Requested = "REQUESTED";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public const string Revoked = "REVOKED";
    public const string Cancelled = "CANCELLED";
    public const string Expired = "EXPIRED";

    public static readonly IReadOnlySet<string> DelegationScopes = new HashSet<string>(StringComparer.Ordinal) { "REGION", "PROPERTY" };
    public static readonly IReadOnlySet<string> ReviewDecisions = new HashSet<string>(StringComparer.Ordinal) { "CERTIFIED", "REVOKED" };

    public static bool IsDomain(string? code) => code is not null && Domains.Contains(code, StringComparer.Ordinal);

    /// <summary>A user may hold a role only when both are in the same domain.</summary>
    public static bool RoleAllowed(string userDomain, string roleDomain) => string.Equals(userDomain, roleDomain, StringComparison.Ordinal);

    /// <summary>The permissions a user really has: those their roles grant that their domain also allows.</summary>
    public static IReadOnlyList<string> EffectivePermissions(IEnumerable<string> fromRoles, IReadOnlySet<string> domainAllows) =>
        fromRoles.Where(domainAllows.Contains).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

    /// <summary>Why a delegation request cannot be made, by field, or an empty map.</summary>
    public static IReadOnlyDictionary<string, string> DelegationProblems(string? scopeType, string? reason, DateTime? expiresAtUtc, DateTime nowUtc)
    {
        var errors = new Dictionary<string, string>();
        if (scopeType is null || !DelegationScopes.Contains(scopeType)) errors["scopeType"] = "Use REGION or PROPERTY.";
        var r = reason?.Trim() ?? "";
        if (r.Length < MinReasonLength || r.Length > MaxReasonLength) errors["reason"] = $"Give a reason of {MinReasonLength} to {MaxReasonLength} characters.";
        if (expiresAtUtc is not { } e) errors["expiresAtUtc"] = "An expiry is required.";
        else if (e.ToUniversalTime() <= nowUtc) errors["expiresAtUtc"] = "The expiry must be in the future.";
        else if (e.ToUniversalTime() > nowUtc.AddDays(MaxDelegationDays)) errors["expiresAtUtc"] = $"Temporary access lasts at most {MaxDelegationDays} days.";
        return errors;
    }

    /// <summary>The status to show: a requested or approved delegation past its expiry reads EXPIRED.</summary>
    public static string EffectiveStatus(string status, DateTime expiresAtUtc, DateTime nowUtc) =>
        status is Requested or Approved && expiresAtUtc <= nowUtc ? Expired : status;

    /// <summary>Someone other than the person asking for access or receiving it decides on it.</summary>
    public static bool MayDecide(bool isAdmin, long deciderKey, long requesterKey, long delegateKey) => isAdmin && deciderKey != requesterKey && deciderKey != delegateKey;

    /// <summary>A delegation can be ended while it is approved and has not expired.</summary>
    public static bool CanRevoke(string effectiveStatus) => effectiveStatus == Approved;

    /// <summary>Why a grant needs a look, as codes. A reviewer is never the user whose grant it is (checked by the caller).</summary>
    public static IReadOnlyList<string> ReviewFlags(DateTime grantStartUtc, DateTime? grantEndUtc, DateTime? lastLoginUtc, DateTime? lastReviewedUtc, DateTime nowUtc)
    {
        var flags = new List<string>();
        if (lastLoginUtc is null) flags.Add("NEVER_SIGNED_IN");
        else if ((nowUtc - lastLoginUtc.Value).TotalDays > InactiveUserDays) flags.Add("USER_INACTIVE");
        var basis = lastReviewedUtc ?? grantStartUtc;
        if ((nowUtc - basis).TotalDays > ReviewCycleDays) flags.Add("REVIEW_OVERDUE");
        if (grantEndUtc is { } end && end > nowUtc && (end - nowUtc).TotalDays <= ExpiringSoonDays) flags.Add("EXPIRING_SOON");
        return flags;
    }
}
