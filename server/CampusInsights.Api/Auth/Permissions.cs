using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Auth;

/// <summary>Permission codes as seeded in <c>app.Permission</c>.</summary>
public static class PermissionCodes
{
    public const string PortfolioRead = "PORTFOLIO.READ";
    public const string FinanceRead = "FINANCE.READ";
    public const string LeasingRead = "LEASING.READ";
    /// <summary>Campus Leasing, the staff side (LSG6): mark a new lead contacted and record what happened at a tour. Held by employee roles only, never by a prospect.</summary>
    public const string LeasingManage = "LEASING.MANAGE";
    public const string OperationsRead = "OPERATIONS.READ";
    public const string ActionsWrite = "ACTIONS.WRITE";
    /// <summary>Keep the responsibility map (collaboration C0).</summary>
    public const string ResponsibilityManage = "RESPONSIBILITY.MANAGE";
    /// <summary>Declare and run an incident (collaboration C6).</summary>
    public const string IncidentManage = "INCIDENT.MANAGE";
    public const string ReportsExport = "REPORTS.EXPORT";
    public const string ReportsApprove = "REPORTS.APPROVE";
    public const string AdminData = "ADMIN.DATA";
    public const string SeasonRun = "SEASON.RUN";
    public const string SeasonPlay = "SEASON.PLAY";
    public const string AutomationManage = "AUTOMATION.MANAGE";
    public const string AdminAccess = "ADMIN.ACCESS";
    /// <summary>Press a button in the simulated Slack as another member (collaboration SL2, SIM-06). Demonstration only.</summary>
    public const string CommsSimulate = "COMMS.SIMULATE";
    /// <summary>Approving a Slack channel shared with another organisation (SL5).</summary>
    public const string CommsExternalApprove = "COMMS.EXTERNAL_APPROVE";
    public const string PartnerRead = "PARTNER.READ";
    public const string InvestorRead = "INVESTOR.READ";
    public const string LegalRead = "LEGAL.READ";
    public const string ForecastManage = "FORECAST.MANAGE";
    public const string ForecastPublish = "FORECAST.PUBLISH";
    public const string AiUse = "AI.USE";
    public const string PricingPropose = "PRICING.PROPOSE";
    public const string PricingApprove = "PRICING.APPROVE";
    public const string CollectionsWork = "COLLECTIONS.WORK";
    public const string CollectionsApprove = "COLLECTIONS.APPROVE";
    public const string TurnsWork = "TURNS.WORK";
    public const string ScreeningRead = "SCREENING.READ";
    public const string ScreeningWork = "SCREENING.WORK";
    public const string ScreeningApprove = "SCREENING.APPROVE";
    public const string DealsRead = "DEALS.READ";
    public const string DealsWork = "DEALS.WORK";
    public const string DealsApprove = "DEALS.APPROVE";
    public const string ConductRead = "CONDUCT.READ";
    public const string ConductWork = "CONDUCT.WORK";
    public const string AccommodationRead = "ACCOMMODATION.READ";
    public const string AccommodationWork = "ACCOMMODATION.WORK";
    public const string AccommodationDecide = "ACCOMMODATION.DECIDE";
    public const string ControlsRead = "CONTROLS.READ";
    public const string ControlsWork = "CONTROLS.WORK";
    public const string ControlsSign = "CONTROLS.SIGN";
    public const string SupplyWork = "SUPPLY.WORK";
    public const string SupplyApprove = "SUPPLY.APPROVE";
    public const string MarketWork = "MARKET.WORK";
    public const string MarketApprove = "MARKET.APPROVE";
    public const string PlanWork = "PLAN.WORK";
    public const string PlanReview = "PLAN.REVIEW";
    public const string PlanApprove = "PLAN.APPROVE";
    public const string WorkforceWork = "WORKFORCE.WORK";
    public const string WorkforceApprove = "WORKFORCE.APPROVE";
    public const string RiskRead = "RISK.READ";
    public const string RiskWork = "RISK.WORK";
    /// <summary>Campus Living: held only by the RESIDENT access domain.</summary>
    public const string LivingUse = "LIVING.USE";
    public const string LivingPrefix = "LIVING.";
    /// <summary>The Campus apps (CE4): one permission each, held only by that app's access domain. Never reuse one of these for a staff endpoint.</summary>
    public const string FamilyUse = "FAMILY.USE";
    public const string CrewUse = "CREW.USE";
    public const string LeasingUse = "LEASING.USE";
    public const string ConnectUse = "CONNECT.USE";
    /// <summary>Campus Leasing's own staff (LSG8). Held only by the LEASING_STAFF access domain; not the Insights LEASING.READ or LEASING.MANAGE.</summary>
    public const string LeasingTeamUse = "LEASINGTEAM.USE";
    public const string LeasingTeamLeads = "LEASINGTEAM.LEADS";
    /// <summary>LSG14. Run tour days at assigned properties. Held by the Campus Leasing tour coordinator role.</summary>
    public const string LeasingTeamTours = "LEASINGTEAM.TOURS";
    public const string LeasingTeamManage = "LEASINGTEAM.MANAGE";
    /// <summary>LSG16: listing words, campaigns and counts for the marketing role. Never lead contact details.</summary>
    public const string LeasingTeamMarketing = "LEASINGTEAM.MARKETING";
    /// <summary>A roommate's own shared-household pages (LVP1). Held only by the HOUSEHOLD access domain.</summary>
    public const string HouseholdUse = "HOUSEHOLD.USE";
    /// <summary>Campus Living's own staff (LVP1). Held only by the LIVING_STAFF access domain.</summary>
    public const string LivingTeamUse = "LIVINGTEAM.USE";
    /// <summary>The front desk's own pages (LVP4), held only by the front desk role.</summary>
    public const string LivingDeskUse = "LIVINGDESK.USE";
    /// <summary>The community assistant's own pages (LVP5), held only by that role.</summary>
    public const string LivingAssistantUse = "LIVINGASSIST.USE";
    /// <summary>The community manager's own pages (LVP6), held only by that role.</summary>
    public const string LivingManageUse = "LIVINGMANAGE.USE";
    /// <summary>Campus Living, the staff side (CL7): read how residents are being talked to, and send a templated notice or request. Held by employee roles only.</summary>
    public const string ResidentCommsRead = "RESIDENTCOMMS.READ";
    public const string ResidentCommsSend = "RESIDENTCOMMS.SEND";
    /// <summary>Mycroft (M2): findings addressed to you; administer what Mycroft watches (pause the simulated capture); apply a simulator change; reset the demonstration data. The last three are platform administrators only.</summary>
    public const string MycroftRead = "MYCROFT.READ";
    public const string MycroftAdmin = "MYCROFT.ADMIN";
    public const string MycroftSimulate = "MYCROFT.SIMULATE";
    public const string AdminDemo = "ADMIN.DEMO";
    /// <summary>DataScope (DS0): open it (each dataset still needs its own permission), and publish a starter analysis (DS8). Employee domain only.</summary>
    public const string DataScopeUse = "DATASCOPE.USE";
    public const string DataScopePublish = "DATASCOPE.PUBLISH";
}

/// <summary>Endpoint metadata: the permissions an endpoint needs (all of them). Empty means any signed-in user. A contract test requires every protected endpoint to carry this.</summary>
public sealed record PermissionMetadata(string[] Codes);

public interface IAccessService
{
    Task<IReadOnlySet<string>> PermissionsAsync(CancellationToken ct);
}

/// <summary>The caller's permissions, read from the database once per request (roles are never trusted from the token alone).</summary>
public sealed class AccessService(ICurrentUser current, IIdentityStore identity, IClock clock) : IAccessService
{
    private IReadOnlySet<string>? _cached;

    public async Task<IReadOnlySet<string>> PermissionsAsync(CancellationToken ct)
    {
        if (_cached is not null) return _cached;
        var user = await current.LoadAsync(ct);
        _cached = (await identity.PermissionsAsync(user.Id, clock.UtcNow, ct)).ToHashSet(StringComparer.Ordinal);
        return _cached;
    }
}

public sealed class PermissionFilter(string[] codes, bool anyAudience = false, bool anyOf = false) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var ct = context.HttpContext.RequestAborted;
        var domain = (await context.HttpContext.RequestServices.GetRequiredService<ICurrentUser>().LoadAsync(ct)).AccessDomainCode;
        // The products stay apart (Campus Living plan 4.4, Campus ecosystem plan CE4): a resident reaches only LIVING.* endpoints, a family, vendor, prospect or partner-portal account
        // only its own app's, and nobody else reaches any of them. An endpoint with no listed permission (any signed-in user) is for staff, so an outside account is refused there too.
        // The domain permission table says the same; this is the second lock.
        if (!anyAudience && !AccessRules.AudienceAllows(domain, codes)) throw ApiException.Forbidden();
        // A switched-off Campus app turns its own audience away with 503 (CE5). Staff are never affected, so an administrator can still see and undo the switch.
        if (RuntimeSettingRules.AppForDomain(domain) is { } app && !await context.HttpContext.RequestServices.GetRequiredService<IRuntimeSettings>().AppEnabledAsync(app, ct))
            throw new ApiException(ErrorCodes.Maintenance, RuntimeSettingRules.AppOffMessage, StatusCodes.Status503ServiceUnavailable);
        if (codes.Length > 0)
        {
            var have = await context.HttpContext.RequestServices.GetRequiredService<IAccessService>().PermissionsAsync(ct);
            if (!(anyOf ? codes.Any(have.Contains) : codes.All(have.Contains))) throw ApiException.Forbidden();
        }
        return await next(context);
    }
}

public static class PermissionExtensions
{
    /// <summary>Requires every listed permission. With none listed, any signed-in user may call it. Authorization is enforced here, on the server; client route guards are only UX.</summary>
    public static RouteHandlerBuilder RequirePermission(this RouteHandlerBuilder builder, params string[] codes)
        => builder.WithMetadata(new PermissionMetadata(codes)).AddEndpointFilter(new PermissionFilter(codes));

    /// <summary>Requires at least one of the listed permissions, for a read that two different jobs need.</summary>
    public static RouteHandlerBuilder RequireAnyPermission(this RouteHandlerBuilder builder, params string[] codes)
        => builder.WithMetadata(new PermissionMetadata(codes)).AddEndpointFilter(new PermissionFilter(codes, anyOf: true));

    /// <summary>
    /// Any signed-in person of any app, staff or not. Only for a route that returns the caller's own rows and nothing of any product (the live change cursor,
    /// collaboration C1d). A switched-off Campus app is still refused.
    /// </summary>
    public static RouteHandlerBuilder RequireAnyAudience(this RouteHandlerBuilder builder)
        => builder.WithMetadata(new PermissionMetadata([])).AddEndpointFilter(new PermissionFilter([], anyAudience: true));
}
