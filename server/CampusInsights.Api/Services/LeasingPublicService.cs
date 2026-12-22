using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ILeasingPublicService
{
    Task<LeasingPublicList> ListAsync(CancellationToken ct);
    Task<LeasingPropertyDetail> DetailAsync(Guid propertyId, CancellationToken ct);
    LeadChallengeData Challenge();
    Task<LeasingLeadReceipt> SubmitLeadAsync(CreateLeasingLeadRequest request, CancellationToken ct);
    LeasingAnswerList Answers();
    Task<LeasingQuestionReceipt> SubmitQuestionAsync(CreateLeasingQuestionRequest request, CancellationToken ct);
    Task<TourOffer> TourSlotsAsync(Guid propertyId, CancellationToken ct);
    Task<TourBookingData> BookTourAsync(CreateTourRequest request, CancellationToken ct);
    Task<TourBookingData> FindTourAsync(Guid reference, TourEmailRequest request, CancellationToken ct);
    Task<TourBookingData> RescheduleTourAsync(Guid reference, RescheduleTourRequest request, CancellationToken ct);
    Task<TourBookingData> CancelTourAsync(Guid reference, TourEmailRequest request, CancellationToken ct);
    /// <summary>LSG9. The tours booked with an address. Not a public route: the caller must have verified the address.</summary>
    Task<IReadOnlyList<TourBookingData>> ToursForVerifiedEmailAsync(string email, CancellationToken ct);
}

/// <summary>
/// LSG1 and LSG2. Public, anonymous property content, availability and lead capture for Campus Leasing. Availability and rent come only from <see cref="LeasingAvailabilityRules"/> with an "as of" and a
/// confidence label, and no revenue assumption is ever read. A prospect is not a resident: a lead is an expressed interest with the consent the person gave, nothing more. The audit record names the lead's public id and the property, never the
/// email, phone or name.
/// </summary>
public sealed class LeasingPublicService(ILeasingPublicStore store, LeadChallenge challenge, IAuditLog audit, IClock clock) : ILeasingPublicService
{
    private const string Note = "Open beds are estimates and rents are published rates, each with the date it rests on. Nothing here promises a bed, a price or a lease term. A person confirms everything before you apply.";
    private const string AvailabilityNote = "Open beds are an estimate from the latest property count and the leases signed so far. They change often and nothing here holds a bed. Leave your details and a person will confirm what is open and what it costs. Nothing here is an offer.";

    public async Task<LeasingPublicList> ListAsync(CancellationToken ct)
    {
        var (props, amenities, plans) = await store.ListAsync(null, ct);
        var avail = await store.AvailabilityAsync(null, clock.Today, ct);
        var extras = await store.ExtrasAsync(null, ct);
        var list = props.Select(p =>
        {
            var a = Build(avail, p.PropertyKey, plans);
            var offers = extras.Offers.Where(x => x.PropertyKey == p.PropertyKey).ToList();
            return new PublicPropertySummary(p.PublicId, p.Name, p.CampusName, p.UniversityName, p.MarketName, Words(p.PropertyType), p.Headline, p.WalkNote, p.OpenedDate?.Year,
                Amenity(amenities, p.PropertyKey), plans.Where(x => x.PropertyKey == p.PropertyKey).Select(x => x.Bedrooms).Distinct().Order().ToList(), a.Status,
                a.Plans.Min(x => x.MonthlyRatePerBed), offers.Select(x => x.RoomTypeCode).Distinct().Order(StringComparer.Ordinal).ToList(),
                offers.SelectMany(x => LeasingDiscoveryRules.LeaseMonths(x.Lease5, x.Lease10, x.Lease12)).Distinct().Order().ToList(),
                LeasingDiscoveryRules.Features.Where(code => extras.Facts.Any(f => f.PropertyKey == p.PropertyKey && f.FactCode == code)).ToList());
        }).ToList();
        var choices = LeasingContent.Amenities.Select(a => new LeasingAmenityData(a.Key, a.Value)).ToList();
        return new LeasingPublicList(list, choices, Terms(), Note);
    }

    public async Task<LeasingPropertyDetail> DetailAsync(Guid propertyId, CancellationToken ct)
    {
        var (props, amenities, plans) = await store.ListAsync(propertyId, ct);
        var p = props.SingleOrDefault() ?? throw ApiException.NotFound("That property was not found.");
        var avail = Build(await store.AvailabilityAsync(propertyId, clock.Today, ct), p.PropertyKey, plans);
        var extras = await store.ExtrasAsync(propertyId, ct);
        var offers = extras.Offers.Where(x => x.PropertyKey == p.PropertyKey).ToDictionary(x => x.Code, StringComparer.Ordinal);
        var facts = extras.Facts.Where(x => x.PropertyKey == p.PropertyKey)
            .Select(x => new LeasingFact(x.TopicCode, x.FactCode, x.LabelText, x.DetailText, x.Amount, x.PeriodCode, DateOnly.FromDateTime(x.ReviewedOn))).ToList();
        var reviewed = extras.Reviews.FirstOrDefault(x => x.PropertyKey == p.PropertyKey)?.ReviewedOn;
        return new LeasingPropertyDetail(p.PublicId, p.Name, p.CampusName, p.UniversityName, p.MarketName, Words(p.PropertyType), p.Headline, p.Summary, p.WalkNote, p.OpenedDate?.Year, Amenity(amenities, p.PropertyKey),
            plans.Where(x => x.PropertyKey == p.PropertyKey).Select(x =>
            {
                var o = offers.GetValueOrDefault(x.Code);
                return new LeasingFloorPlanData(x.Code, x.Name, x.Bedrooms, x.Bathrooms, x.Beds, o?.RoomTypeCode, o is null ? [] : LeasingDiscoveryRules.LeaseMonths(o.Lease5, o.Lease10, o.Lease12));
            }).ToList(), AvailabilityNote, avail,
            reviewed is { } r ? DateOnly.FromDateTime(r) : null,
            facts.Select(f => new LeasingFactData(f.Topic, LeasingDiscoveryRules.TopicLabel(f.Topic), f.Code, f.Label, f.Detail, f.Amount, f.Period, f.ReviewedOn)).ToList(),
            extras.Nearby.Where(x => x.PropertyKey == p.PropertyKey)
                .Select(x => new LeasingNearbyData(x.KindCode, x.PlaceName, x.WalkMinutes, x.TransitMinutes, x.SourceText, DateOnly.FromDateTime(x.ReviewedOn))).ToList(),
            LeasingDiscoveryRules.Answers(facts).Select(a => new LeasingPropertyAnswer(a.Topic, a.Question, a.Answer, a.ReviewedOn)).ToList());
    }

    /// <summary>One property's availability: each of its floor plans through the pure rules, the count date as the "as of", and a property status that never claims "none" while a plan has no answer.</summary>
    private LeasingAvailability Build(LeasingAvailabilityData d, long propertyKey, IReadOnlyList<LeasingFloorPlanRow> allPlans)
    {
        var today = clock.Today;
        var counted = d.Counts.FirstOrDefault(c => c.PropertyKey == propertyKey)?.SnapshotDate;
        var asOf = counted is null ? (DateOnly?)null : DateOnly.FromDateTime(counted.Value);
        var confidence = LeasingAvailabilityRules.Confidence(asOf, today);
        var rows = d.Plans.Where(x => x.PropertyKey == propertyKey).ToDictionary(x => x.Code, StringComparer.Ordinal);
        var plans = allPlans.Where(x => x.PropertyKey == propertyKey).Select(fp =>
        {
            rows.TryGetValue(fp.Code, out var r);
            var open = r is null ? null : LeasingAvailabilityRules.OpenBeds(r.RentableBeds, r.SignedBeds, confidence);
            var status = LeasingAvailabilityRules.Status(open);
            var from = r?.RateFrom is { } rf ? DateOnly.FromDateTime(rf) : (DateOnly?)null;
            var shown = LeasingAvailabilityRules.RateShown(r?.Rate, from, today);
            return new LeasingPlanAvailability(fp.Code, status, LeasingAvailabilityRules.StatusLabel(status), open, shown ? r!.Rate : null, shown ? from : null);
        }).ToList();
        var overall = LeasingAvailabilityRules.PropertyStatus(plans.Select(x => x.Status));
        var term = d.TermYear is { } y ? $"Fall {y}" : "The next Fall term";
        return new LeasingAvailability(term, asOf, confidence, LeasingAvailabilityRules.ConfidenceLabel(confidence), overall, LeasingAvailabilityRules.StatusLabel(overall), plans,
            LeasingAvailabilityRules.RateBasis, LeasingAvailabilityRules.Action(overall));
    }

    public LeadChallengeData Challenge() => new(challenge.Issue(clock.UtcNow), LeasingLeadRules.ConsentVersion, LeasingLeadRules.ConsentText, (int)LeasingLeadRules.MinimumFillTime.TotalSeconds);

    public async Task<LeasingLeadReceipt> SubmitLeadAsync(CreateLeasingLeadRequest r, CancellationToken ct)
    {
        if (challenge.Problem(r.Challenge, r.Website, clock.UtcNow) is { } botProblem)
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["challenge"] = [botProblem] });
        var errors = new Dictionary<string, string[]>(LeasingLeadRules.Check(r.GivenName, r.Email, r.Phone, r.FollowUp, r.MoveInTerm, r.Consent, r.ConsentVersion));
        if (r.PropertyId is null) errors["propertyId"] = ["Choose a property."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var property = await store.FindPropertyAsync(r.PropertyId!.Value, ct) ?? throw ApiException.NotFound("That property was not found.");
        var email = LeasingLeadRules.NormalizeEmail(r.Email);
        var phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();
        var result = await store.AddLeadAsync(new NewLeasingLead(property.Key, r.GivenName!.Trim(), email, phone, r.FollowUp!, r.MoveInTerm, LeasingLeadRules.ConsentVersion, clock.UtcNow,
                LeasingMarketingRules.NormalizeRawCode(r.CampaignCode), r.Variant is "A" or "B" ? r.Variant : null),
            LeasingLeadRules.DuplicateWindowDays, LeasingLeadRules.DailyLeadsPerEmail, ct);
        if (result.Capped) throw ApiException.RateLimited("This email address has reached today's limit for interest forms. Try again tomorrow, or ask a person.");
        await audit.WriteAsync("anonymous", result.Duplicate ? "LEASING_LEAD_REPEATED" : "LEASING_LEAD_CREATED", "LeasingLead", result.PublicId, AuditOutcome.Success, new { property = r.PropertyId, followUp = r.FollowUp }, ct);
        var how = r.FollowUp switch { "EMAIL" => "by email", "PHONE" => "by phone", _ => "only if you ask" };
        var message = $"Thank you. We have your interest in {property.Name}. A person may follow up {how}. This is a demonstration, so nothing was sent.";
        return new LeasingLeadReceipt(result.PublicId, property.Name, LeasingLeadRules.Mask(email), r.FollowUp!, message);
    }

    /// <summary>LSG3. The approved answers, fixed text. Nothing here reads data, so it cannot drift from what the pages show.</summary>
    public LeasingAnswerList Answers() => new(LeasingAnswerRules.Version,
        LeasingAnswerRules.Answers.Select(a => new LeasingAnswerData(a.Code, a.Topic, LeasingAnswerRules.TopicLabel(a.Topic), a.Question, a.Answer, a.NextPage)).ToList(),
        LeasingAnswerRules.Topics.Select(t => new LeasingTopicData(t.Key, t.Value)).ToList(), LeasingAnswerRules.NoteMaxLength, false, LeasingAnswerRules.AssistantSlot,
        "Not here? Ask a person. Choose a topic, say how to reach you and add a short note. No reply time is promised, and nothing is sent in this demonstration.");

    public async Task<LeasingQuestionReceipt> SubmitQuestionAsync(CreateLeasingQuestionRequest r, CancellationToken ct)
    {
        if (challenge.Problem(r.Challenge, r.Website, clock.UtcNow) is { } botProblem)
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["challenge"] = [botProblem] });
        var errors = LeasingAnswerRules.Check(r.Topic, r.Note, r.GivenName, r.Email, r.Phone, r.FollowUp, r.Consent, r.ConsentVersion);
        if (errors.Count > 0) throw ApiException.Invalid(errors: new Dictionary<string, string[]>(errors));
        LeasingPropertyRef? property = null;
        if (r.PropertyId is { } pid) property = await store.FindPropertyAsync(pid, ct) ?? throw ApiException.NotFound("That property was not found.");
        var email = LeasingLeadRules.NormalizeEmail(r.Email);
        var phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();
        var note = string.IsNullOrWhiteSpace(r.Note) ? null : r.Note.Trim();
        var result = await store.AddQuestionAsync(new NewLeasingQuestion(property?.Key, r.Topic!, note, r.GivenName!.Trim(), email, phone, r.FollowUp!, LeasingLeadRules.ConsentVersion, clock.UtcNow), LeasingAnswerRules.DailyQuestionsPerEmail, ct);
        if (result.Capped) throw ApiException.RateLimited("This email address has reached today's limit for questions. Try again tomorrow.");
        await audit.WriteAsync("anonymous", "LEASING_QUESTION_CREATED", "LeasingQuestion", result.PublicId, AuditOutcome.Success, new { property = r.PropertyId, topic = r.Topic, followUp = r.FollowUp }, ct);
        var how = r.FollowUp switch { "EMAIL" => "by email", "PHONE" => "by phone", _ => "only if you ask" };
        var about = property is null ? "" : $" about {property.Name}";
        return new LeasingQuestionReceipt(result.PublicId, LeasingAnswerRules.TopicLabel(r.Topic!), LeasingLeadRules.Mask(email), r.FollowUp!, $"Thank you. A person may reply{about} {how}. No reply time is promised, and this is a demonstration, so nothing was sent.");
    }

    /// <summary>LSG4. The bookable staffed tour times of one property, worked out from its weekly windows and the tours already booked, for the days ahead of the clock's date.</summary>
    public async Task<TourOffer> TourSlotsAsync(Guid propertyId, CancellationToken ct)
    {
        var property = await store.FindPropertyAsync(propertyId, ct) ?? throw ApiException.NotFound("That property was not found.");
        var slots = await SlotsAsync(property.Key, ct);
        return new TourOffer(propertyId, property.Name, slots.Select(s => new TourSlotData(s.Date, LeasingTourRules.DayLabel(s.Date), LeasingTourRules.TimeKey(s.Start), LeasingTourRules.TimeLabel(s.Start), s.PlacesLeft)).ToList(),
            LeasingTourRules.SlotMinutes, LeasingTourRules.Note, LeasingTourRules.FallbackNote);
    }

    private async Task<IReadOnlyList<TourSlot>> SlotsAsync(long propertyKey, CancellationToken ct)
    {
        var today = clock.Today;
        var windows = (await store.TourWindowsAsync(propertyKey, ct)).Select(w => new TourWindow(w.Weekday, w.Start, w.Capacity)).ToList();
        if (windows.Count == 0) return [];
        var taken = (await store.TourTakenAsync(propertyKey, today.AddDays(LeasingTourRules.EarliestDaysAhead), today.AddDays(LeasingTourRules.HorizonDays), ct))
            .Select(t => new TourTaken(DateOnly.FromDateTime(t.SlotDate), t.Start, t.Count)).ToList();
        return LeasingTourRules.Offer(windows, taken, today);
    }

    public async Task<TourBookingData> BookTourAsync(CreateTourRequest r, CancellationToken ct)
    {
        if (challenge.Problem(r.Challenge, r.Website, clock.UtcNow) is { } botProblem)
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["challenge"] = [botProblem] });
        var errors = new Dictionary<string, string[]>(LeasingTourRules.Check(r.SlotDate, r.StartTime, r.GivenName, r.Email, r.Phone, r.FollowUp, r.Consent, r.ConsentVersion));
        foreach (var (k, v) in LeasingDiscoveryRules.CheckParty(r.PartySize, r.AccessNeed)) errors[k] = v;
        if (r.PropertyId is null) errors["propertyId"] = ["Choose a property."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var property = await store.FindPropertyAsync(r.PropertyId!.Value, ct) ?? throw ApiException.NotFound("That property was not found.");
        var start = LeasingTourRules.ParseTime(r.StartTime)!.Value;
        var offer = await SlotsAsync(property.Key, ct);
        if (LeasingTourRules.Find(offer, r.SlotDate, start) is null) throw Gone();
        var email = LeasingLeadRules.NormalizeEmail(r.Email);
        var phone = string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim();
        var result = await store.AddTourAsync(new NewTourBooking(property.Key, r.SlotDate!.Value, start, r.GivenName!.Trim(), email, phone, r.FollowUp!, LeasingLeadRules.ConsentVersion, clock.UtcNow,
            r.PartySize ?? 1, string.IsNullOrEmpty(r.AccessNeed) ? null : r.AccessNeed), LeasingTourRules.DailyBookingsPerEmail, ct);
        if (result.Capped) throw ApiException.RateLimited("This email address has reached today's limit for tour bookings. Try again tomorrow, or ask a person.");
        if (result.Unavailable) throw Gone();
        await audit.WriteAsync("anonymous", "LEASING_TOUR_BOOKED", "LeasingTourBooking", result.PublicId, AuditOutcome.Success, new { property = r.PropertyId, date = r.SlotDate, time = r.StartTime, followUp = r.FollowUp }, ct);
        var row = await store.FindTourAsync(result.PublicId, email, ct) ?? throw ApiException.NotFound("That booking was not found.");
        return Booking(row, "Your tour is booked. Keep the reference: with the email address you used, it lets you change or cancel the booking. This is a demonstration, so nothing was sent.");
    }

    public async Task<TourBookingData> FindTourAsync(Guid reference, TourEmailRequest r, CancellationToken ct) =>
        Booking(await OwnTourAsync(reference, r.Email, ct), "");

    public async Task<TourBookingData> RescheduleTourAsync(Guid reference, RescheduleTourRequest r, CancellationToken ct)
    {
        var row = await OwnTourAsync(reference, r.Email, ct);
        if (!LeasingTourRules.CanChange(row.StatusCode, DateOnly.FromDateTime(row.SlotDate), clock.Today)) throw ApiException.Conflict("This tour can no longer be changed. Ask a person.");
        var errors = new Dictionary<string, string[]>();
        var start = LeasingTourRules.ParseTime(r.StartTime);
        if (r.SlotDate is null || start is null) errors["slot"] = ["Choose a tour time."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var property = await store.FindPropertyAsync(row.PropertyPublicId, ct) ?? throw ApiException.NotFound("That booking was not found.");
        if (LeasingTourRules.Find(await SlotsAsync(property.Key, ct), r.SlotDate, start) is null) throw Gone();
        var email = LeasingLeadRules.NormalizeEmail(r.Email);
        var change = await store.RescheduleTourAsync(reference, email, r.SlotDate!.Value, start!.Value, LeasingTourRules.MaxReschedules, clock.UtcNow, ct);
        switch (change)
        {
            case TourChange.NotFound: throw ApiException.NotFound("We could not find that booking.");
            case TourChange.TooMany: throw ApiException.Conflict($"A tour can be moved {LeasingTourRules.MaxReschedules} times. Cancel it and book again, or ask a person.");
            case TourChange.Unavailable: throw Gone();
        }
        await audit.WriteAsync("anonymous", "LEASING_TOUR_RESCHEDULED", "LeasingTourBooking", reference, AuditOutcome.Success, new { property = row.PropertyPublicId, date = r.SlotDate, time = r.StartTime }, ct);
        var moved = await store.FindTourAsync(reference, email, ct) ?? throw ApiException.NotFound("We could not find that booking.");
        return Booking(moved, "Your tour has moved. This is a demonstration, so nothing was sent.");
    }

    public async Task<TourBookingData> CancelTourAsync(Guid reference, TourEmailRequest r, CancellationToken ct)
    {
        var row = await OwnTourAsync(reference, r.Email, ct);
        if (row.StatusCode != "BOOKED") throw ApiException.Conflict("This tour can no longer be cancelled.");
        if (!await store.CancelTourAsync(reference, LeasingLeadRules.NormalizeEmail(r.Email), clock.UtcNow, ct)) throw ApiException.Conflict("This tour can no longer be cancelled.");
        await audit.WriteAsync("anonymous", "LEASING_TOUR_CANCELLED", "LeasingTourBooking", reference, AuditOutcome.Success, new { property = row.PropertyPublicId }, ct);
        return Booking(row with { StatusCode = "CANCELLED" }, "Your tour is cancelled and the place is free for someone else. You can book another time.");
    }

    public async Task<IReadOnlyList<TourBookingData>> ToursForVerifiedEmailAsync(string email, CancellationToken ct) =>
        (await store.ToursByEmailAsync(LeasingLeadRules.NormalizeEmail(email), ct)).Select(r => Booking(r, "")).ToList();

    /// <summary>The booking for a reference and email, or the same 404 whichever of the two is wrong, so a reference alone reveals nothing.</summary>
    private async Task<TourBookingRow> OwnTourAsync(Guid reference, string? email, CancellationToken ct)
    {
        if (!LeasingLeadRules.LooksLikeEmail(email)) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["email"] = ["Enter the email address the tour was booked with."] });
        return await store.FindTourAsync(reference, LeasingLeadRules.NormalizeEmail(email), ct) ?? throw ApiException.NotFound("We could not find a booking with that reference and email address.");
    }

    private static ApiException Gone() => ApiException.Conflict("That time is no longer open. Choose another.");

    private TourBookingData Booking(TourBookingRow row, string message)
    {
        var date = DateOnly.FromDateTime(row.SlotDate);
        var status = LeasingTourRules.StatusOn(row.StatusCode, date, clock.Today);
        var canChange = LeasingTourRules.CanChange(row.StatusCode, date, clock.Today);
        var reminders = canChange ? LeasingTourRules.Reminders(date, row.Start, row.FollowUpCode).Select(x => new TourReminderData(x.When, x.How)).ToList() : [];
        return new TourBookingData(row.PublicId, row.PropertyPublicId, row.PropertyName, date, LeasingTourRules.DayLabel(date), LeasingTourRules.TimeKey(row.Start), LeasingTourRules.TimeLabel(row.Start), LeasingTourRules.SlotMinutes,
            status, LeasingTourRules.StatusLabel(status), canChange, canChange ? LeasingTourRules.ReschedulesLeft(row.RescheduleCount) : 0, LeasingLeadRules.Mask(row.Email), row.FollowUpCode, reminders, LeasingTourRules.ReminderNote, message,
            row.PartySize, row.AccessNeedCode is { } need ? LeasingDiscoveryRules.AccessNeeds.GetValueOrDefault(need, need) : null, row.HostName);
    }

    private static List<LeasingAmenityData> Amenity(IReadOnlyList<LeasingAmenityRow> all, long key) =>
        all.Where(a => a.PropertyKey == key).Select(a => new LeasingAmenityData(a.AmenityCode, LeasingContent.Label(a.AmenityCode))).OrderBy(a => a.Label, StringComparer.Ordinal).ToList();

    /// <summary>The next three academic-year terms from the clock's year, plus flexible. Words, not availability.</summary>
    private List<string> Terms()
    {
        var y = clock.Today.Year;
        var list = new List<string>();
        for (var year = y; year <= y + 1; year++) { list.Add($"FALL_{year}"); list.Add($"SPRING_{year + 1}"); }
        list.Add("FLEXIBLE");
        return list;
    }

    private static string Words(string code) => string.Join(' ', code.Split('_').Select(w => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..].ToLowerInvariant()));
}
