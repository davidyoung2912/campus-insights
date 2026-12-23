using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using S = CampusInsights.Api.Domain.LeasingToolSpecs;

namespace CampusInsights.Api.Services;

public interface ILeasingToolService
{
    /// <summary>The code of the person's leasing relationship, the one their pages are drawn for.</summary>
    Task<string> RoleAsync(UserRecord user, CancellationToken ct);

    /// <summary>Runs one tool. The caller has already checked who gets it. <paramref name="user"/> is null for a visitor, who reaches only tools over public data. Null when there is no such tool.</summary>
    Task<ToolResultData?> RunAsync(UserRecord? user, string? role, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct);
}

/// <summary>
/// Reads for the Campus Leasing tools (docs/tool-expansion-plan.md, TA4). Every read is a page's own service: the public pages' for a plan or a tour time, and the signed-in person's own,
/// resolved from the token, for anything about them. A supporter reads only what is shared with them, and that read is recorded for the student as a page view is. Nothing is booked, saved or sent.
/// </summary>
public sealed class LeasingToolService(IConstituentService constituents, ILeasingPublicService publicPages, ILeasingProspectService prospects, ILeasingApplicationService applications,
    ILeasingPartyService parties, ILeasingSupportService support, IClock clock) : ILeasingToolService
{
    public async Task<string> RoleAsync(UserRecord user, CancellationToken ct) => (await constituents.MeAsync(user, "leasing", null, ct)).Relationship.Code;

    public async Task<ToolResultData?> RunAsync(UserRecord? user, string? role, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var today = clock.Today;
        string? Chosen(string key) => choices.TryGetValue(key, out var v) ? v : null;
        decimal? Number(string key) => inputs.TryGetValue(key, out var v) ? v : null;
        int? Whole(string key) => (int?)Number(key);

        switch (code)
        {
            case "lease-cost":
            {
                var (list, detail) = await PickedAsync(Chosen("property") ?? PropertyOf(Chosen("plan")), ct);
                return ToolCalculators.LsgCost(list, detail, Chosen("plan"), Whole(S.MonthsKey), Chosen("parking") == "YES", Chosen("pet") == "YES");
            }
            case "lease-plan-costs":
            {
                var details = await EveryAsync(ct);
                return ToolCalculators.LsgPlanCosts([.. details.Values.SelectMany(d => ToolCalculators.LsgPlans(d))], details, [Chosen("plan1"), Chosen("plan2"), Chosen("plan3")], Whole(S.MonthsKey));
            }
            case "lease-roommate-split":
            {
                var (list, detail) = await PickedAsync(Chosen("property"), ct);
                return ToolCalculators.LsgRoommateSplit(list, detail, Chosen("plan"), Whole(S.PeopleKey), Number(S.BillsKey));
            }
            case "lease-budget": return ToolCalculators.LsgBudget([.. (await EveryAsync(ct)).Values.SelectMany(d => ToolCalculators.LsgPlans(d))], Number(S.BudgetKey));
            case "lease-term-compare":
            {
                var (list, detail) = await PickedAsync(Chosen("property"), ct);
                return ToolCalculators.LsgTermCompare(list, detail, Chosen("plan"));
            }
            case "lease-walk": return ToolCalculators.LsgWalk([.. (await EveryAsync(ct)).Values], Chosen("kind"));
            case "lease-must-haves": return ToolCalculators.LsgMustHaves(await publicPages.ListAsync(ct), [Chosen("must1"), Chosen("must2"), Chosen("must3")]);
            case "lease-figure-dates":
            {
                var (list, detail) = await PickedAsync(Chosen("property"), ct);
                return ToolCalculators.LsgFigureDates(list, detail, today);
            }
            case "lease-question-sheet":
            {
                var (list, detail) = await PickedAsync(Chosen("property"), ct);
                return ToolCalculators.LsgQuestionSheet(list, detail);
            }
            case "lease-slot-finder":
            {
                var list = (await publicPages.ListAsync(ct)).Properties;
                var id = Picked(list, Chosen("property"));
                return ToolCalculators.LsgSlotFinder(list, id, id is { } p ? await publicPages.TourSlotsAsync(p, ct) : null, Chosen("day"), Chosen("half"));
            }
        }

        // Everything below is about the signed-in person.
        if (user is null) return null;
        switch (code)
        {
            case "lease-share-preview": return ToolCalculators.LsgSharePreview(await prospects.GetAsync(user, ct), await support.SharesAsync(user, ct));
            case "lease-tour-day":
            {
                var tours = await prospects.ToursAsync(user, ct);
                var next = tours.Tours.Where(t => t.Status == "BOOKED" && t.SlotDate >= today).OrderBy(t => t.SlotDate).ThenBy(t => t.StartTime, StringComparer.Ordinal).FirstOrDefault();
                return ToolCalculators.LsgTourDay(today, tours, next, next is null ? null : (await support.PropertyAsync(next.PropertyId, ct)).MoveIn);
            }
            case "lease-next-step":
            {
                if (role != S.Verified) return ToolCalculators.LsgNextStep(await PartAsync(user, role, ct));
                // A verified prospect may have handed off; their application page then holds the steps.
                var me = await prospects.GetAsync(user, ct);
                var application = await applications.GetAsync(user, ct);
                return application.HasApplication && application.Open ? ToolCalculators.LsgNextStep(LeasingPart.From(application)) : ToolCalculators.LsgNextBefore(me);
            }
            case "lease-document-gaps": return ToolCalculators.LsgDocumentGaps(await PartAsync(user, role, ct));
            case "lease-waiting-on": return ToolCalculators.LsgWaitingOn(await PartAsync(user, role, ct));
            case "lease-movein-money":
            {
                var w = await applications.GetAsync(user, ct);
                var plans = w.PropertyId is { } p ? ToolCalculators.LsgPlans(await publicPages.DetailAsync(p, ct)) : [];
                return ToolCalculators.LsgMoveInMoney(w, plans);
            }
            case "lease-party-progress": return ToolCalculators.LsgPartyProgress(await applications.GetAsync(user, ct));
            case "lease-terms": return ToolCalculators.LsgTerms(await PartAsync(user, role, ct), Chosen("term"));
            case "lease-status-summary": return ToolCalculators.LsgStatusSummary(today, await PartAsync(user, role, ct));

            case "lease-family-split":
            {
                var (places, place, _) = await SharedAsync(user, Chosen("place"), ct);
                return ToolCalculators.LsgFamilySplit(places, place, Number(S.FamilyKey), Whole(S.MonthsKey));
            }
            case "lease-once-monthly":
            {
                var (places, place, _) = await SharedAsync(user, Chosen("place"), ct);
                return ToolCalculators.LsgOnceMonthly(places, place, place is null ? null : await support.PropertyAsync(place.PropertyId, ct));
            }
            case "lease-trip":
            {
                var share = (await support.HomeAsync(user, ct)).Shares.Where(s => s.Tour is not null && s.Tour.Date >= today).OrderBy(s => s.Tour!.Date).FirstOrDefault();
                return ToolCalculators.LsgTrip(today, share, share?.Tour is { } t ? (await support.PropertyAsync(t.PropertyId, ct)).MoveIn : null);
            }
            case "lease-callback-draft":
            {
                var (places, place, _) = await SharedAsync(user, Chosen("place"), ct);
                return ToolCalculators.LsgCallbackDraft(places, place, Chosen("topic"), Chosen("question"));
            }
            default: return null;
        }
    }

    /// <summary>The property a plan choice belongs to.</summary>
    private static string? PropertyOf(string? plan) => plan?.Split(':')[0];

    /// <summary>The published property asked for, else the first. Only a listed one is ever read.</summary>
    private static Guid? Picked(IReadOnlyList<PublicPropertySummary> list, string? wanted) =>
        list.FirstOrDefault(p => p.Id.ToString("N") == wanted)?.Id ?? (list.Count > 0 ? list[0].Id : null);

    private async Task<(IReadOnlyList<PublicPropertySummary> List, LeasingPropertyDetail? Detail)> PickedAsync(string? wanted, CancellationToken ct)
    {
        var list = (await publicPages.ListAsync(ct)).Properties;
        return (list, Picked(list, wanted) is { } id ? await publicPages.DetailAsync(id, ct) : null);
    }

    /// <summary>Every published property's page, one at a time, for the tools that compare them all.</summary>
    private async Task<IReadOnlyDictionary<Guid, LeasingPropertyDetail>> EveryAsync(CancellationToken ct)
    {
        var all = new Dictionary<Guid, LeasingPropertyDetail>();
        foreach (var p in (await publicPages.ListAsync(ct)).Properties) all[p.Id] = await publicPages.DetailAsync(p.Id, ct);
        return all;
    }

    private async Task<LeasingPart> PartAsync(UserRecord user, string? role, CancellationToken ct) =>
        role is S.CoApplicant or S.Guarantor ? LeasingPart.From(await parties.GetAsync(user, ct)) : LeasingPart.From(await applications.GetAsync(user, ct));

    private async Task<(IReadOnlyList<SharedPlaceData> Places, SharedPlaceData? Place, SupporterHomeData Home)> SharedAsync(UserRecord user, string? wanted, CancellationToken ct)
    {
        var home = await support.HomeAsync(user, ct);
        var places = home.Shares.SelectMany(s => s.Places).DistinctBy(p => p.PropertyId).ToList();
        return (places, places.FirstOrDefault(p => p.PropertyId.ToString("N") == wanted) ?? places.FirstOrDefault(), home);
    }
}
