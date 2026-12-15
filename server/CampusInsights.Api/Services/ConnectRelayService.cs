using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IConnectRelayService
{
    Task<ConnectRelayShownData> ForResidentAsync(UserRecord user, CancellationToken ct);
    Task<ConnectRelayShownData> ForFamilyAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task<ConnectRelayStaffData> StaffAsync(UserRecord user, CancellationToken ct);
    Task<ConnectRelayStaffData> CreateLinkAsync(UserRecord user, CreateConnectLinkRequest? request, CancellationToken ct);
    Task<ConnectRelayStaffData> DecideLinkAsync(UserRecord user, Guid linkId, bool approve, CancellationToken ct);
    Task<ConnectRelayStaffData> RelayNoticeAsync(UserRecord user, RelayConnectNoticeRequest? request, CancellationToken ct);
    Task<ConnectRelayStaffData> ClearNoticeAsync(UserRecord user, Guid noticeId, CancellationToken ct);
}

/// <summary>
/// CON5. A resident or family member sees, for the property they live at, the approved links and the active relayed emergency notices of every partner agreement that is in force and
/// permits those products; nothing from a suspended, ended or overdue agreement, and nothing about the partner. Campus staff add and withdraw links (a second person approves) and relay
/// or clear notices through the agreement grant. A relayed notice is the source's own wording and times; this product only carries it and says how fresh the relay is. Every change is
/// audited with codes only.
/// </summary>
public sealed class ConnectRelayService(IConnectRelayStore store, IConnectStore connect, IAuditLog audit, IClock clock) : IConnectRelayService
{
    private const string LinksNote = "These links were added by the property team and checked by a second person. They open other sites; Campus does not control what is on them.";
    private const string NoticesNote = "An emergency notice here is passed on from the system named on it, and that system stays the source. It is not a service notice from the property. Check the source for the latest.";
    private const string StaffNote = "A link reaches residents and families only after a second person approves it. A relayed notice keeps its source, issue time and end time, and the words are the source's own.";

    private static DateOnly Day(DateTime d) => DateOnly.FromDateTime(d);
    private static DateOnly? Day(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    private static string StateOf(ConnectAgreementRow a, DateOnly today) =>
        ConnectRules.State(a.StatusCode, Day(a.EntitlementEndDate), Day(a.AgreementEndDate), DateOnly.FromDateTime(a.NextReviewDate), today);

    public static ConnectRelayShownData Shown(ConnectOwnPlace place, DateTime nowUtc, DateOnly today, bool showLinks)
    {
        var links = new List<ConnectLinkShownData>();
        var notices = new List<ConnectNoticeShownData>();
        foreach (var x in place.Agreements)
        {
            var state = StateOf(x.Agreement, today);
            if (showLinks && ConnectRules.Permits(state, x.Agreement.Entitlements, ConnectRules.ResourceLinks, ConnectRules.View))
                links.AddRange(x.Bundle.Links.Where(l => ConnectRelayRules.LinkShown(l.Status)).Select(l =>
                    new ConnectLinkShownData(l.Id, l.Kind, ConnectRelayRules.KindTitle(l.Kind), l.Title, l.Url, ConnectRelayRules.HostOf(l.Url), x.Agreement.UniversityName)));
            if (ConnectRules.Permits(state, x.Agreement.Entitlements, ConnectRules.EmergencyRelay, ConnectRules.View))
                notices.AddRange(x.Bundle.Notices.Where(n => ConnectRelayRules.NoticeShown(n.Status, n.IssuedAtUtc, n.EndsAtUtc, nowUtc)).Select(n =>
                {
                    var f = ConnectRelayRules.Freshness(n.RelayedAtUtc, nowUtc);
                    return new ConnectNoticeShownData(n.Id, n.Category, ConnectRelayRules.CategoryTitle(n.Category), n.Note, n.Source, ConnectRelayRules.SourceTitle(n.Source),
                        n.IssuedAtUtc, n.RelayedAtUtc, n.EndsAtUtc, f, ConnectRelayRules.FreshnessLabel(f));
                }));
        }
        return new ConnectRelayShownData(nowUtc, place.PropertyName, notices.OrderByDescending(n => n.IssuedAtUtc).ToList(),
            links.OrderBy(l => l.Kind, StringComparer.Ordinal).ThenBy(l => l.Title, StringComparer.Ordinal).ToList(), LinksNote, NoticesNote);
    }

    private static ConnectRelayShownData Empty(DateTime now) => new(now, null, [], [], LinksNote, NoticesNote);

    public async Task<ConnectRelayShownData> ForResidentAsync(UserRecord user, CancellationToken ct) =>
        await store.ForResidentAsync(user.Id, clock.UtcNow, ct) is { } p ? Shown(p, clock.UtcNow, clock.Today, true) : Empty(clock.UtcNow);

    public async Task<ConnectRelayShownData> ForFamilyAsync(UserRecord user, Guid? relationshipId, CancellationToken ct) =>
        await store.ForFamilyAsync(user.Id, relationshipId, clock.UtcNow, ct) is { } p
            ? Shown(p, clock.UtcNow, clock.Today, p.RelationshipCode is null || ConnectRelayRules.FamilyLinksShown(p.RelationshipCode))
            : Empty(clock.UtcNow);

    public async Task<ConnectRelayStaffData> StaffAsync(UserRecord user, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var today = clock.Today;
        var agreements = await connect.ListScopedAsync(user.Id, now, ct);
        var bundles = await store.LoadAsync(agreements.Select(a => a.PublicId).ToList(), ct);
        var data = agreements.Select(a =>
        {
            var state = StateOf(a, today);
            string? Problem(string product) => !ConnectRules.InForce(state) ? ConnectRules.Reason(state) ?? "Access under this agreement is not in force."
                : ConnectRules.Permits(state, a.Entitlements, product, ConnectRules.View) ? null : $"This agreement does not permit {ConnectRules.ProductTitle(product).ToLowerInvariant()}.";
            var linkProblem = Problem(ConnectRules.ResourceLinks);
            var relayProblem = Problem(ConnectRules.EmergencyRelay);
            var b = bundles[a.PublicId];
            var links = b.Links.Select(l =>
            {
                var block = l.Status == ConnectRelayRules.Draft ? ConnectRelayRules.ApprovalProblem(l.Status, l.CreatedByKey, user.Id) : "Only a link waiting for approval can be approved.";
                return new ConnectLinkStaffData(l.Id, l.Kind, ConnectRelayRules.KindTitle(l.Kind), l.Title, l.Url, ConnectRelayRules.HostOf(l.Url), l.Status, ConnectRelayRules.StatusTitle(l.Status),
                    Day(l.CreatedAtUtc), Day(l.ApprovedAtUtc), block is null, l.Status == ConnectRelayRules.Draft ? block : null);
            }).ToList();
            var notices = b.Notices.Select(n =>
            {
                var f = ConnectRelayRules.Freshness(n.RelayedAtUtc, now);
                return new ConnectNoticeStaffData(n.Id, n.Category, ConnectRelayRules.CategoryTitle(n.Category), n.Note, n.Source, ConnectRelayRules.SourceTitle(n.Source), n.IssuedAtUtc, n.RelayedAtUtc,
                    n.EndsAtUtc, n.Status, ConnectRelayRules.NoticeShown(n.Status, n.IssuedAtUtc, n.EndsAtUtc, now), f, ConnectRelayRules.FreshnessLabel(f));
            }).ToList();
            return new ConnectRelayAgreementData(a.PublicId, a.OrganizationName, a.AgreementCode, a.PropertyName, state, ConnectRules.StateLabel(state),
                linkProblem is null, linkProblem, relayProblem is null, relayProblem, links, notices);
        }).ToList();
        return new ConnectRelayStaffData(now, data, StaffNote);
    }

    private async Task<ConnectAgreementRow> ScopedAsync(UserRecord user, Guid? agreementId, string product, CancellationToken ct)
    {
        if (agreementId is not { } id) throw Bad("agreementId", "Choose an agreement.");
        var a = (await connect.ListScopedAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(x => x.PublicId == id) ?? throw ApiException.NotFound();
        var state = StateOf(a, clock.Today);
        if (!ConnectRules.InForce(state)) throw ApiException.Conflict(ConnectRules.Reason(state) ?? "Access under this agreement is not in force.");
        if (!ConnectRules.Permits(state, a.Entitlements, product, ConnectRules.View)) throw ApiException.Conflict($"This agreement does not permit {ConnectRules.ProductTitle(product).ToLowerInvariant()}.");
        return a;
    }

    public async Task<ConnectRelayStaffData> CreateLinkAsync(UserRecord user, CreateConnectLinkRequest? request, CancellationToken ct)
    {
        if (ConnectRelayRules.KindProblem(request?.Kind) is { } kp) throw Bad("kind", kp);
        if (ConnectRelayRules.TitleProblem(request?.Title) is { } tp) throw Bad("title", tp);
        if (ConnectRelayRules.UrlProblem(request?.Url) is { } up) throw Bad("url", up);
        await ScopedAsync(user, request!.AgreementId, ConnectRules.ResourceLinks, ct);
        var r = await store.AddLinkAsync(user.Id, clock.UtcNow, request.AgreementId!.Value, request.Kind!, request.Title!.Trim(), request.Url!.Trim(), ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict("That address is already on this agreement.");
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_LINK_ADDED", "ConnectAgreement", request.AgreementId.Value, AuditOutcome.Success, new { kind = request.Kind }, ct);
        return await StaffAsync(user, ct);
    }

    public async Task<ConnectRelayStaffData> DecideLinkAsync(UserRecord user, Guid linkId, bool approve, CancellationToken ct)
    {
        var r = await store.DecideLinkAsync(user.Id, clock.UtcNow, linkId, approve, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.SelfDecision) throw ApiException.Conflict("A link is approved by someone other than the person who added it.");
        if (r == PartnerResult.Conflict) throw ApiException.Conflict(approve ? "Only a link waiting for approval can be approved." : "This link is already withdrawn.");
        await audit.WriteAsync(user.ExternalSubject, approve ? "CONNECT_LINK_APPROVED" : "CONNECT_LINK_WITHDRAWN", "ConnectLink", linkId, AuditOutcome.Success, new { }, ct);
        return await StaffAsync(user, ct);
    }

    public async Task<ConnectRelayStaffData> RelayNoticeAsync(UserRecord user, RelayConnectNoticeRequest? request, CancellationToken ct)
    {
        var now = clock.UtcNow;
        if (ConnectRelayRules.CategoryProblem(request?.Category) is { } cp) throw Bad("category", cp);
        if (ConnectRelayRules.SourceProblem(request?.Source) is { } sp) throw Bad("source", sp);
        if (ConnectRelayRules.NoteProblem(request?.Note) is { } np) throw Bad("note", np);
        if (request?.IssuedAtUtc is not { } issued) throw Bad("issuedAtUtc", "Give the time the source issued the notice.");
        var issuedUtc = issued.ToUniversalTime();
        var endsUtc = request.EndsAtUtc?.ToUniversalTime();
        if (ConnectRelayRules.IssuedProblem(issuedUtc, now) is { } ip) throw Bad("issuedAtUtc", ip);
        if (ConnectRelayRules.EndsProblem(issuedUtc, endsUtc) is { } ep) throw Bad("endsAtUtc", ep);
        await ScopedAsync(user, request.AgreementId, ConnectRules.EmergencyRelay, ct);
        var r = await store.AddNoticeAsync(user.Id, now, request.AgreementId!.Value, request.Category!, request.Source!, request.Note!.Trim(), issuedUtc, endsUtc, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_NOTICE_RELAYED", "ConnectAgreement", request.AgreementId.Value, AuditOutcome.Success, new { category = request.Category, source = request.Source }, ct);
        return await StaffAsync(user, ct);
    }

    public async Task<ConnectRelayStaffData> ClearNoticeAsync(UserRecord user, Guid noticeId, CancellationToken ct)
    {
        var r = await store.ClearNoticeAsync(user.Id, clock.UtcNow, noticeId, ct);
        if (r == PartnerResult.NotFound) throw ApiException.NotFound();
        if (r == PartnerResult.Conflict) throw ApiException.Conflict("This notice is already cleared.");
        await audit.WriteAsync(user.ExternalSubject, "CONNECT_NOTICE_CLEARED", "ConnectEmergencyNotice", noticeId, AuditOutcome.Success, new { }, ct);
        return await StaffAsync(user, ct);
    }
}
