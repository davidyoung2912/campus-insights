using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.LeasingSupportRules;

namespace CampusInsights.Api.Services;

public interface ILeasingSupportService
{
    Task<ProspectShareList> SharesAsync(UserRecord user, CancellationToken ct);
    Task<ProspectShareList> CreateShareAsync(UserRecord user, CreateShareRequest request, CancellationToken ct);
    Task<ProspectShareList> NotesAsync(UserRecord user, Guid shareId, ShareNotesRequest request, CancellationToken ct);
    Task<ProspectShareList> RevokeAsync(UserRecord user, Guid shareId, CancellationToken ct);
    Task<ProspectShareList> RevokeAllAsync(UserRecord user, CancellationToken ct);
    Task<ProspectShareList> ConfirmFamilyAsync(UserRecord user, Guid shareId, FamilyConfirmRequest request, CancellationToken ct);
    Task<SupporterHomeData> HomeAsync(UserRecord user, CancellationToken ct);
    Task<SupporterHomeData> PartyAsync(UserRecord user, Guid shareId, SupporterPartyRequest request, CancellationToken ct);
    Task<SupporterHomeData> CallbackAsync(UserRecord user, CallbackRequest request, CancellationToken ct);
    Task<SupporterHomeData> PreferencesAsync(UserRecord user, SupporterPreferencesRequest request, CancellationToken ct);
    Task<SupportPropertyData> PropertyAsync(Guid propertyId, CancellationToken ct);
    Task<CostEstimateData> CostsAsync(Guid propertyId, string? planCode, int? months, bool parking, bool pet, CancellationToken ct);
}

/// <summary>
/// LSG12. A prospect creates, reads and stops their own shares; a family supporter reads only what is shared with their account's email address, while it is neither stopped nor expired, and each day they
/// open it is recorded for the prospect. A share is never a relationship: it shows chosen public places, the person's own notes and one tour, and nothing about an application, a lease or a payment.
/// Every change is audited with codes only, never an address or a note.
/// </summary>
public sealed class LeasingSupportService(ILeasingSupportStore store, ILeasingProspectStore prospects, ILeasingPublicStore publicStore, ILeasingPublicService publicPages, IAuditLog audit, IClock clock) : ILeasingSupportService
{
    private const string OwnerNote = "You choose what a family supporter sees and for how long, and you can stop it at any time. A share shows public property information, your own notes and a tour; never your application, lease, payments or contact details. The person sees it after signing in with a supporter account at the address you give.";
    private const string SupporterNote = "You see only what was shared with you, marked with who shared it. Nothing here is the student's application or lease.";
    private const string CostNote = "An estimate from published values, not a quote and not a judgement about what anyone can afford. The leasing process confirms any final amount.";

    public async Task<ProspectShareList> SharesAsync(UserRecord user, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var rows = (await store.OwnedAsync(user.Id, ct)).Take(10).ToList();
        var keys = rows.Select(r => r.ShareKey).ToList();
        var places = await store.PlacesAsync(keys, ct);
        var opened = await store.AccessAsync(keys, ct);
        var shares = rows.Select(r =>
        {
            var status = R.Status(r.ExpiresAtUtc, r.RevokedAtUtc, now);
            var mine = places.Where(p => p.ShareKey == r.ShareKey).Select(p => p.PropertyName).ToList();
            return new OwnerShareData(r.PublicId, r.SupporterEmail, status, R.StatusLabel(status), r.CreatedAtUtc, r.ExpiresAtUtc, Scope(r, mine.Count), mine, TourLabel(r), r.TourNotes,
                opened.Where(a => a.ShareKey == r.ShareKey).Select(a => DateOnly.FromDateTime(a.AccessedOn)).Take(10).ToList(), Family(r));
        }).ToList();

        var saved = await prospects.SavedAsync(user.Id, ct);
        var verified = (await prospects.ProfileAsync(user.Id, ct))?.EmailVerifiedAtUtc is not null;
        var tours = verified ? await publicPages.ToursForVerifiedEmailAsync(user.EmailAddress, ct) : [];
        var callbacks = await store.CallbacksForOwnerAsync(user.Id, ct);
        return new ProspectShareList(shares,
            saved.Select(s => new ShareOptionData(s.PropertyId, s.PropertyName)).ToList(),
            tours.Where(t => t.Status != "CANCELLED").Select(t => new ShareOptionData(t.Reference, $"{t.PropertyName}, {t.DayLabel} {t.TimeLabel}")).ToList(),
            callbacks.Select(Callback).ToList(), R.MaxActiveShares, R.DefaultShareDays, R.MaxShareDays, OwnerNote);
    }

    public async Task<ProspectShareList> CreateShareAsync(UserRecord user, CreateShareRequest request, CancellationToken ct)
    {
        var places = (request.PropertyIds ?? []).Distinct().ToList();
        var errors = R.CheckShare(request.SupporterEmail, request.Days, places.Count, request.TourReference is not null, request.TourNotes);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var email = LeasingLeadRules.NormalizeEmail(request.SupporterEmail);
        var own = LeasingLeadRules.NormalizeEmail(user.EmailAddress);
        if (email == own) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["supporterEmail"] = ["Enter someone else's address."] });
        var now = clock.UtcNow;
        var id = Guid.NewGuid();
        var outcome = await store.AddAsync(new NewShare(user.Id, id, email, now, now.AddDays(request.Days ?? R.DefaultShareDays), request.IncludeNotes, request.IncludePlanLinks,
            request.AllowCallbackLink, request.TourReference, own, Trimmed(request.TourNotes), places), R.MaxActiveShares, ct);
        if (outcome == ShareInsert.TooMany) throw ApiException.Conflict($"You already have {R.MaxActiveShares} shares. Stop one first.");
        if (outcome == ShareInsert.NotFound) throw ApiException.NotFound("Choose places you have saved and tours booked with your own address.");
        await audit.WriteAsync(user.ExternalSubject, "LEASING_SHARE_CREATED", "LeasingShare", id, AuditOutcome.Success, new { places = places.Count, tour = request.TourReference is not null }, ct);
        return await SharesAsync(user, ct);
    }

    public async Task<ProspectShareList> NotesAsync(UserRecord user, Guid shareId, ShareNotesRequest request, CancellationToken ct)
    {
        if (R.CheckNotes(request.TourNotes) is { } problem) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["tourNotes"] = [problem] });
        if (!await store.SetNotesAsync(user.Id, shareId, Trimmed(request.TourNotes), ct)) throw Missing();
        await audit.WriteAsync(user.ExternalSubject, "LEASING_SHARE_NOTES", "LeasingShare", shareId, AuditOutcome.Success, new { }, ct);
        return await SharesAsync(user, ct);
    }

    public async Task<ProspectShareList> RevokeAsync(UserRecord user, Guid shareId, CancellationToken ct)
    {
        if (!await store.RevokeAsync(user.Id, shareId, clock.UtcNow, ct)) throw Missing();
        await audit.WriteAsync(user.ExternalSubject, "LEASING_SHARE_REVOKED", "LeasingShare", shareId, AuditOutcome.Success, new { }, ct);
        return await SharesAsync(user, ct);
    }

    public async Task<ProspectShareList> RevokeAllAsync(UserRecord user, CancellationToken ct)
    {
        await store.RevokeAllAsync(user.Id, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "LEASING_SHARES_REVOKED_ALL", "LeasingShare", user.PublicId, AuditOutcome.Success, new { }, ct);
        return await SharesAsync(user, ct);
    }

    public async Task<ProspectShareList> ConfirmFamilyAsync(UserRecord user, Guid shareId, FamilyConfirmRequest request, CancellationToken ct)
    {
        if (!request.Confirm) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["confirm"] = ["Confirm that this person is your family."] });
        if (!await store.ConfirmFamilyAsync(user.Id, shareId, clock.UtcNow, ct)) throw Missing();
        await audit.WriteAsync(user.ExternalSubject, "LEASING_FAMILY_CONFIRMED", "LeasingShare", shareId, AuditOutcome.Success, new { }, ct);
        return await SharesAsync(user, ct);
    }

    public async Task<SupporterHomeData> HomeAsync(UserRecord user, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var rows = await store.ReceivedAsync(LeasingLeadRules.NormalizeEmail(user.EmailAddress), now, ct);
        var keys = rows.Select(r => r.ShareKey).ToList();
        var places = await store.PlacesAsync(keys, ct);
        var cards = places.Count == 0 ? [] : (await publicPages.ListAsync(ct)).Properties;
        var shares = new List<SupporterShareData>();
        foreach (var r in rows)
        {
            var shared = new List<SharedPlaceData>();
            foreach (var p in places.Where(x => x.ShareKey == r.ShareKey))
            {
                if (cards.FirstOrDefault(c => c.Id == p.PropertyId) is not { } card) continue;
                IReadOnlyList<string> plans = r.IncludePlanLinks ? (await publicPages.DetailAsync(p.PropertyId, ct)).FloorPlans.Select(f => f.Name).ToList() : [];
                shared.Add(new SharedPlaceData(card.Id, card.Name, card.Headline, card.CampusName, card.FromMonthlyRate, r.IncludeNotes ? p.LabelText : null, r.IncludeNotes ? p.NoteText : null, plans));
            }
            var tour = r is { TourPropertyId: { } tourProperty, TourDate: { } date, TourStart: { } start }
                ? new SharedTourData(tourProperty, r.TourPropertyName!, DateOnly.FromDateTime(date), LeasingTourRules.DayLabel(DateOnly.FromDateTime(date)), LeasingTourRules.TimeLabel(start), r.TourHost, r.TourStatus!,
                    "Meet your host at the property. The property's facts say how to reach the team.", r.TourParty ?? 1)
                : null;
            var party = r.Attendees is { } n ? new SupporterPartyData(n, r.ArrivalCode, r.AccessNeedCode) : null;
            shares.Add(new SupporterShareData(r.PublicId, r.OwnerName, r.ExpiresAtUtc, Scope(r, shared.Count), shared, tour, r.TourNotes, r.AllowCallbackLink, party, Family(r)));
        }
        await store.RecordAccessAsync(keys, clock.Today.ToDateTime(TimeOnly.MinValue), ct);

        var history = (await store.PreferencesAsync(user.Id, ct)).Select(h => new PreferenceChangeData(Split(h.CategoriesText), h.ChannelCode, h.ChangedAtUtc)).ToList();
        var categories = history.Count > 0 ? history[0].Categories : R.DefaultCategories;
        var channel = history.Count > 0 ? history[0].Channel : "EMAIL";
        var callbacks = (await store.CallbacksByRequesterAsync(user.Id, ct)).Select(Callback).ToList();
        return new SupporterHomeData(shares, callbacks, new SupporterPreferencesData(categories, channel, history), Notices(shares, rows, categories, channel), Choices(), SupporterNote);
    }

    public async Task<SupporterHomeData> PartyAsync(UserRecord user, Guid shareId, SupporterPartyRequest request, CancellationToken ct)
    {
        var errors = R.CheckParty(request.Attendees, request.Arrival, request.AccessNeed);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        if (!await store.SavePartyAsync(LeasingLeadRules.NormalizeEmail(user.EmailAddress), shareId, request.Attendees!.Value, Trimmed(request.Arrival), Trimmed(request.AccessNeed), clock.UtcNow, ct))
            throw ApiException.NotFound("No tour is shared with you here.");
        await audit.WriteAsync(user.ExternalSubject, "LEASING_SUPPORTER_PARTY", "LeasingShare", shareId, AuditOutcome.Success, new { request.Attendees }, ct);
        return await HomeAsync(user, ct);
    }

    public async Task<SupporterHomeData> CallbackAsync(UserRecord user, CallbackRequest request, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>(R.CheckCallback(request.Topic, request.Note, request.Preference, request.Phone));
        if (request.PropertyId is null) errors["propertyId"] = ["Choose a property."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var property = await publicStore.FindPropertyAsync(request.PropertyId!.Value, ct) ?? throw ApiException.NotFound("That property was not found.");
        var id = Guid.NewGuid();
        if (!await store.AddCallbackAsync(user.Id, LeasingLeadRules.NormalizeEmail(user.EmailAddress), id, property.Key, request.Topic!, Trimmed(request.Note), request.Preference!,
                request.Preference == "PHONE" ? Trimmed(request.Phone) : null, request.LinkShareId, clock.UtcNow, R.CallbacksPerDay, ct))
            throw ApiException.RateLimited("You have asked enough for today. Try again tomorrow.");
        await audit.WriteAsync(user.ExternalSubject, "LEASING_CALLBACK_ASKED", "LeasingCallback", id, AuditOutcome.Success, new { request.Topic, linked = request.LinkShareId is not null }, ct);
        return await HomeAsync(user, ct);
    }

    public async Task<SupporterHomeData> PreferencesAsync(UserRecord user, SupporterPreferencesRequest request, CancellationToken ct)
    {
        var errors = R.CheckPreferences(request.Categories, request.Channel);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        await store.SavePreferencesAsync(user.Id, string.Join(',', request.Categories!.Distinct()), request.Channel!, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "LEASING_SUPPORTER_PREFERENCES", "LeasingSupporter", user.PublicId, AuditOutcome.Success, new { request.Channel }, ct);
        return await HomeAsync(user, ct);
    }

    public async Task<SupportPropertyData> PropertyAsync(Guid propertyId, CancellationToken ct)
    {
        var detail = await publicPages.DetailAsync(propertyId, ct);
        var property = await publicStore.FindPropertyAsync(propertyId, ct) ?? throw ApiException.NotFound("That property was not found.");
        var guide = await store.MoveInGuideAsync(property.Key, ct);
        return new SupportPropertyData(propertyId, detail.Name, Plans(detail), detail.Facts,
            guide is null ? null : new MoveInGuideData(guide.ArrivalText, guide.ParkingText, guide.LoadingText, guide.ServicesText, DateOnly.FromDateTime(guide.ReviewedOn)), detail.Availability.RateBasis);
    }

    public async Task<CostEstimateData> CostsAsync(Guid propertyId, string? planCode, int? months, bool parking, bool pet, CancellationToken ct)
    {
        var detail = await publicPages.DetailAsync(propertyId, ct);
        var plan = Plans(detail).FirstOrDefault(p => p.Code == planCode) ?? throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["planCode"] = ["Choose a floor plan."] });
        if (months is null || !plan.LeaseMonths.Contains(months.Value)) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["months"] = ["Choose a lease length this plan offers."] });
        if (plan.MonthlyRatePerBed is not { } rate) throw ApiException.Conflict("No published rent for this plan. Ask a person.");
        var oneTime = detail.Facts.Where(f => f.Topic == "FEE" && f.Period == "ONCE" && f.Amount is not null).Select(f => (f.Label, f.Amount!.Value)).ToList();
        var monthly = detail.Facts.Where(f => f.Amount is not null && f.Period == "MONTHLY" && ((parking && f.Code == "PARKING_PERMIT") || (pet && f.Code == "PETS_ALLOWED"))).Select(f => (f.Label, f.Amount!.Value)).ToList();
        var (lines, total) = R.Estimate(rate, months.Value, oneTime, monthly);
        var excluded = detail.Facts.Where(f => f.Topic == "UTILITY" && f.Detail.StartsWith("Billed", StringComparison.Ordinal)).Select(f => f.Label + ": " + f.Detail).ToList();
        return new CostEstimateData(detail.Name, plan.Name, months.Value, rate, plan.RateAsOf, lines.Select(l => new CostLineData(l.Label, l.Amount, l.Basis)).ToList(), total,
            detail.Facts.FirstOrDefault(f => f.Topic == "DEPOSIT")?.Amount, excluded, CostNote);
    }

    private static IReadOnlyList<SupportPlanData> Plans(LeasingPropertyDetail d) => d.FloorPlans.Select(f =>
    {
        var a = d.Availability.Plans.FirstOrDefault(p => p.FloorPlanCode == f.Code);
        return new SupportPlanData(f.Code, f.Name, f.LeaseMonths, a?.MonthlyRatePerBed, a?.RateAsOf);
    }).ToList();

    private static IReadOnlyList<string> Scope(ShareRow r, int places)
    {
        var scope = new List<string>();
        if (places > 0) scope.Add(places == 1 ? "1 property" : places + " properties");
        if (places > 0 && r.IncludeNotes) scope.Add("Their labels and notes");
        if (places > 0 && r.IncludePlanLinks) scope.Add("Floor plan names");
        if (r.TourDate is not null) scope.Add("One tour");
        if (!string.IsNullOrEmpty(r.TourNotes)) scope.Add("Their tour notes");
        return scope;
    }

    private static string? TourLabel(ShareRow r) => r is { TourDate: { } d, TourStart: { } s }
        ? $"{r.TourPropertyName}, {LeasingTourRules.DayLabel(DateOnly.FromDateTime(d))} {LeasingTourRules.TimeLabel(s)}" : null;

    private static FamilyHandoverData Family(ShareRow r)
    {
        var (status, label, note) = R.Family(r.FamilyConfirmedAtUtc is not null, r.LeaseSigned);
        return new FamilyHandoverData(status, label, note, status == R.Ready ? R.FamilyReference(r.PublicId) : null);
    }

    private IReadOnlyList<SupportNoticeData> Notices(IReadOnlyList<SupporterShareData> shares, IReadOnlyList<ShareRow> rows, IReadOnlyList<string> categories, string channel)
    {
        var list = new List<SupportNoticeData>();
        var channelLabel = R.Channels[channel];
        if (categories.Contains("SHARE_CHANGES"))
            list.AddRange(rows.Select(r => new SupportNoticeData(DateOnly.FromDateTime(r.CreatedAtUtc), "SHARE_CHANGES", $"{r.OwnerName} shared something with you.", channelLabel)));
        if (categories.Contains("TOUR_REMINDERS"))
            list.AddRange(shares.Where(s => s.Tour is { Status: "BOOKED" } t && t.Date.AddDays(-1) <= clock.Today && t.Date >= clock.Today)
                .Select(s => new SupportNoticeData(s.Tour!.Date.AddDays(-1), "TOUR_REMINDERS", $"Tour at {s.Tour.PropertyName} on {s.Tour.DayLabel} at {s.Tour.TimeLabel}.", channelLabel)));
        return list.OrderByDescending(n => n.Date).ToList();
    }

    private static SupportChoicesData Choices()
    {
        static IReadOnlyList<SupportChoice> From(IReadOnlyDictionary<string, string> d) => d.Select(x => new SupportChoice(x.Key, x.Value)).ToList();
        return new SupportChoicesData(From(R.Arrivals), From(LeasingDiscoveryRules.AccessNeeds), From(R.Topics), From(R.Categories), From(R.Channels), R.CallbackNoteMaxLength);
    }

    private static CallbackData Callback(CallbackRow c) => new(c.PublicId, c.PropertyName, R.Topics.TryGetValue(c.TopicCode, out var l) ? l : c.TopicCode, c.NoteText, c.PreferenceCode, c.Linked, c.CreatedAtUtc);
    private static IReadOnlyList<string> Split(string text) => text.Split(',', StringSplitOptions.RemoveEmptyEntries);
    private static string? Trimmed(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    private static ApiException Missing() => ApiException.NotFound("That share was not found.");
}
