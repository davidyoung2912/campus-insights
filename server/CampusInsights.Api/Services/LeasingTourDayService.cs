using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.LeasingTourDayRules;

namespace CampusInsights.Api.Services;

public interface ILeasingTourDayService
{
    Task<TourDay> DayAsync(UserRecord user, DateOnly? date, CancellationToken ct);
    Task<TourDay> CheckInAsync(UserRecord user, Guid bookingId, TourCheckInRequest request, CancellationToken ct);
    Task<TourDay> WalkInAsync(UserRecord user, TourWalkInRequest request, CancellationToken ct);
    Task<TourDay> HostAsync(UserRecord user, Guid bookingId, TourHostRequest request, CancellationToken ct);
    Task<TourDay> OutcomeAsync(UserRecord user, Guid bookingId, TourOutcomeRequest request, CancellationToken ct);
    Task<TourDay> CredentialAsync(UserRecord user, Guid bookingId, TourCredentialRequest request, CancellationToken ct);
    Task<TourDay> ReadinessAsync(UserRecord user, TourReadinessRequest request, CancellationToken ct);
    Task<TourDay> MessageAsync(UserRecord user, Guid bookingId, TourMessageRequest request, CancellationToken ct);
    Task<TourDay> MoveAsync(UserRecord user, Guid bookingId, TourMoveRequest request, CancellationToken ct);
    Task<TourDay> ExceptionAsync(UserRecord user, Guid bookingId, TourExceptionRequest request, CancellationToken ct);
    Task<TourDay> CloseExceptionAsync(UserRecord user, Guid exceptionId, TourExceptionCloseRequest request, CancellationToken ct);
    Task<TourDay> CloseDayAsync(UserRecord user, TourCloseoutRequest request, CancellationToken ct);
    Task<SelfGuidedData> SelfGuidedAsync(UserRecord user, CancellationToken ct);
}

/// <summary>
/// LSG14. The tour coordinator's day over the public tour bookings at their assigned properties, and the prospect's own self-guided check (LE01-09). A booking outside their properties does not exist for
/// them. Audit entries carry codes and public ids only, never a name, an address or a note.
/// </summary>
public sealed class LeasingTourDayService(ILeasingTourDayStore store, ILeasingPublicStore publicStore, ILeasingPublicService publicPages, ILeasingProspectStore prospects, IAuditLog audit, IClock clock) : ILeasingTourDayService
{
    private const string Note = "Tours at your assigned properties, in property time. Messages are recorded and never sent; the access provider is simulated.";
    private const string Fallback = "Not eligible, or anything unclear: book a staffed tour, or ask a person at the property. Nobody is turned away for not using self-guided entry.";
    private const string SelfNote = "Self-guided tours are simulated in this demonstration. No code opens a door.";
    private static readonly string[] Steps =
    [
        "Verify your email address and book a tour at a property that offers self-guided visits.",
        "Staff check the property is ready and the server confirms every check before anything is issued.",
        "On the day, your masked credential shows here. Arrive at the meeting point within your time.",
        "Leave at the end of your time. Call the property team if a door does not work.",
    ];

    public async Task<TourDay> DayAsync(UserRecord user, DateOnly? date, CancellationToken ct)
    {
        var today = clock.Today;
        var day = date ?? today;
        if (day < today.AddDays(-R.DaysBack) || day > today.AddDays(R.DaysAhead)) throw Field("date", $"Choose a date within {R.DaysBack} days back and {R.DaysAhead} ahead.");
        return Build(await Load(user, ct), day, user);
    }

    public async Task<TourDay> CheckInAsync(UserRecord user, Guid bookingId, TourCheckInRequest r, CancellationToken ct)
    {
        var (_, b) = await Find(user, bookingId, ct);
        if (!R.CanCheckIn(b.Status, Day(b.SlotDate), clock.Today, b.ArrivedAtUtc is not null)) throw ApiException.Conflict("This tour cannot be checked in now.");
        var errors = new Dictionary<string, string[]>(LeasingDiscoveryRules.CheckParty(r.PartySize, null));
        if (r.Method is not ("CODE" or "CONTACT")) errors["method"] = ["Choose how you confirmed them."];
        else if (r.Method == "CODE" && !R.CodeMatches(b.Id, r.Value)) errors["value"] = ["That code does not match this booking."];
        else if (r.Method == "CONTACT" && LeasingLeadRules.NormalizeEmail(r.Value) != b.Email) errors["value"] = ["That address does not match this booking."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        if (!await store.CheckInAsync(user.Id, b.Key, r.Method!, r.PartySize ?? b.PartySize, false, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_TOUR_CHECK_IN", b.Id, new { method = r.Method }, ct);
        return await DayAsync(user, Day(b.SlotDate), ct);
    }

    public async Task<TourDay> WalkInAsync(UserRecord user, TourWalkInRequest r, CancellationToken ct)
    {
        var rows = await Load(user, ct);
        var property = rows.Properties.FirstOrDefault(p => p.PropertyId == r.PropertyId);
        var errors = new Dictionary<string, string[]>(LeasingLeadRules.Check(r.GivenName, r.Email, r.Phone, r.FollowUp, null, r.Consent, LeasingLeadRules.ConsentVersion));
        foreach (var (k, v) in LeasingDiscoveryRules.CheckParty(r.PartySize, null)) errors[k] = v;
        if (property is null) errors["propertyId"] = ["Choose one of your properties."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var now = clock.UtcNow;
        // A walk-in is an ordinary booking at the current half hour; it takes no offered place, so it goes past the slot check.
        var result = await publicStore.AddWalkInAsync(new NewTourBooking(property!.PropertyKey, clock.Today, TimeSpan.FromMinutes(Math.Floor(now.TimeOfDay.TotalMinutes / LeasingTourRules.SlotMinutes) * LeasingTourRules.SlotMinutes),
            r.GivenName!.Trim(), LeasingLeadRules.NormalizeEmail(r.Email), string.IsNullOrWhiteSpace(r.Phone) ? null : r.Phone.Trim(), r.FollowUp!, LeasingLeadRules.ConsentVersion, now, r.PartySize ?? 1, null), ct);
        var booking = (await Load(user, ct)).Bookings.First(x => x.Id == result);
        await store.CheckInAsync(user.Id, booking.Key, "WALK_IN", r.PartySize ?? 1, true, now, ct);
        await Audit(user, "LEASING_TOUR_WALK_IN", result, new { followUp = r.FollowUp }, ct);
        return await DayAsync(user, clock.Today, ct);
    }

    public async Task<TourDay> HostAsync(UserRecord user, Guid bookingId, TourHostRequest r, CancellationToken ct)
    {
        var (rows, b) = await Find(user, bookingId, ct);
        if (r.HostName is null || !Hosts(rows, b.PropertyKey).Contains(r.HostName)) throw Field("hostName", "Choose a host for this property.");
        if (!await store.SetHostAsync(user.Id, b.Key, r.HostName, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_TOUR_HOST", b.Id, new { }, ct);
        return await DayAsync(user, Day(b.SlotDate), ct);
    }

    public async Task<TourDay> OutcomeAsync(UserRecord user, Guid bookingId, TourOutcomeRequest r, CancellationToken ct)
    {
        var (_, b) = await Find(user, bookingId, ct);
        if (!R.CanRecord(b.Status, Day(b.SlotDate), clock.Today)) throw ApiException.Conflict("An outcome cannot be recorded for this tour.");
        var errors = new Dictionary<string, string[]>();
        if (r.Attended is null) errors["attended"] = ["Say whether they came."];
        if (r.Interest is not null && !R.Interests.ContainsKey(r.Interest)) errors["interest"] = ["Choose a listed answer."];
        if (r.Attended == false && (r.Reason is null || !R.NoShowReasons.ContainsKey(r.Reason))) errors["reason"] = ["Choose a reason."];
        foreach (var (field, text) in new[] { ("shown", r.Shown), ("questions", r.Questions), ("impression", r.Impression) })
            if (!R.TextFits(text)) errors[field] = [$"Keep it within {R.NoteMaxLength} characters."];
        if (r.FollowUpRequested && b.FollowUp == "NONE") errors["followUpRequested"] = ["They asked for no follow-up."];
        if (r.Attended == false && b.ArrivedAtUtc is not null) errors["attended"] = ["They were checked in, so the tour took place."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var attended = r.Attended!.Value;
        var outcome = new NewTourOutcome(b.Key, attended, attended ? Trimmed(r.Shown) : null, attended ? Trimmed(r.Questions) : null, attended ? r.Interest : null, attended ? null : r.Reason,
            r.FollowUpRequested, Trimmed(r.Impression));
        if (!await store.RecordOutcomeAsync(user.Id, outcome, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_TOUR_OUTCOME", b.Id, new { attended, interest = outcome.Interest, reason = outcome.Reason }, ct);
        return await DayAsync(user, Day(b.SlotDate), ct);
    }

    public async Task<TourDay> CredentialAsync(UserRecord user, Guid bookingId, TourCredentialRequest r, CancellationToken ct)
    {
        var (rows, b) = await Find(user, bookingId, ct);
        const string resource = "Lobby door (simulated)";
        if (r.Action == "ISSUE")
        {
            var failed = R.Eligibility(Facts(rows, b), clock.Today).Where(c => !c.Passed).ToList();
            if (failed.Count > 0) throw ApiException.Conflict("Not eligible: " + string.Join("; ", failed.Select(c => c.Label.ToLowerInvariant())) + ". Offer a staffed tour.");
            var digits = System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 10_000).ToString("D4");
            if (!await store.IssueAsync(user.Id, b.Key, digits, resource, clock.UtcNow, ct)) throw ApiException.Conflict("This tour already has a credential.");
        }
        else if (r.Action == "REVOKE")
        {
            if (!await store.RevokeAsync(user.Id, b.Key, resource, clock.UtcNow, ct)) throw ApiException.Conflict("There is no credential to cancel.");
        }
        else throw Field("action", "Choose to issue or cancel.");
        await Audit(user, "LEASING_TOUR_CREDENTIAL", b.Id, new { action = r.Action }, ct);
        return await DayAsync(user, Day(b.SlotDate), ct);
    }

    public async Task<TourDay> ReadinessAsync(UserRecord user, TourReadinessRequest r, CancellationToken ct)
    {
        var rows = await Load(user, ct);
        var property = rows.Properties.FirstOrDefault(p => p.PropertyId == r.PropertyId);
        var today = clock.Today;
        var errors = new Dictionary<string, string[]>();
        if (property is null) errors["propertyId"] = ["Choose one of your properties."];
        if (r.Date is null || r.Date < today || r.Date > today.AddDays(R.DaysAhead)) errors["date"] = ["Choose today or a day ahead."];
        var failed = (r.Failed ?? []).Distinct().ToList();
        if (failed.Any(f => !R.Readiness.ContainsKey(f))) errors["failed"] = ["Choose from the list."];
        var unit = Trimmed(r.SubstituteUnit);
        if (unit is not null && property is not null && !rows.Units.Any(u => u.PropertyKey == property.PropertyKey && u.Label == unit)) errors["substituteUnit"] = ["Choose a listed model unit."];
        if (!R.TextFits(r.Note)) errors["note"] = [$"Keep it within {R.NoteMaxLength} characters."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        await store.SaveReadinessAsync(user.Id, property!.PropertyKey, r.Date!.Value, string.Join(',', R.Readiness.Keys.Where(failed.Contains)), unit, Trimmed(r.Note), clock.UtcNow, ct);
        await Audit(user, "LEASING_TOUR_READINESS", property.PropertyId, new { date = r.Date, failed }, ct);
        return await DayAsync(user, r.Date, ct);
    }

    public async Task<TourDay> MessageAsync(UserRecord user, Guid bookingId, TourMessageRequest r, CancellationToken ct)
    {
        var (rows, b) = await Find(user, bookingId, ct);
        if (r.Kind is null || !Allowed(rows, b).Contains(r.Kind)) throw ApiException.Conflict("That message may not be recorded now: check their contact choice and what has already been recorded.");
        if (!await store.AddMessageAsync(user.Id, b.Key, r.Kind, b.FollowUp, clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_TOUR_MESSAGE", b.Id, new { kind = r.Kind }, ct);
        return await DayAsync(user, Day(b.SlotDate), ct);
    }

    public async Task<TourDay> MoveAsync(UserRecord user, Guid bookingId, TourMoveRequest r, CancellationToken ct)
    {
        var (_, b) = await Find(user, bookingId, ct);
        if (b.FollowUp == "NONE") throw ApiException.Conflict("This person asked for no follow-up.");
        var start = LeasingTourRules.ParseTime(r.StartTime);
        if (r.SlotDate is null || start is null) throw Field("slot", "Choose a tour time.");
        if (b.Status == "BOOKED")
            await publicPages.RescheduleTourAsync(b.Id, new RescheduleTourRequest(b.Email, r.SlotDate, r.StartTime), ct);
        else if (R.CanMove(b.Status))
        {
            var offer = await publicPages.TourSlotsAsync(b.PropertyId, ct);
            if (!offer.Slots.Any(s => s.Date == r.SlotDate && s.StartTime == r.StartTime)) throw Gone();
            var result = await publicStore.AddTourAsync(new NewTourBooking(b.PropertyKey, r.SlotDate.Value, start.Value, b.GivenName, b.Email, b.Phone, b.FollowUp, b.ConsentVersion, clock.UtcNow, b.PartySize, b.AccessNeed),
                LeasingTourRules.DailyBookingsPerEmail, ct);
            if (result.Capped) throw ApiException.RateLimited("This person has reached today's limit for tour bookings.");
            if (result.Unavailable) throw Gone();
        }
        else throw ApiException.Conflict("This tour took place, so there is nothing to move.");
        await Audit(user, "LEASING_TOUR_MOVED", b.Id, new { date = r.SlotDate, time = r.StartTime }, ct);
        return await DayAsync(user, null, ct);
    }

    public async Task<TourDay> ExceptionAsync(UserRecord user, Guid bookingId, TourExceptionRequest r, CancellationToken ct)
    {
        var (_, b) = await Find(user, bookingId, ct);
        var errors = new Dictionary<string, string[]>();
        if (r.Reason is null || !R.ExceptionReasons.ContainsKey(r.Reason)) errors["reason"] = ["Choose a reason."];
        if (!R.TextFits(r.Note)) errors["note"] = [$"Keep it within {R.NoteMaxLength} characters."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var id = await store.AddExceptionAsync(user.Id, b.Key, r.Reason!, Trimmed(r.Note), clock.UtcNow, ct) ?? throw Changed();
        await Audit(user, "LEASING_TOUR_EXCEPTION", id, new { reason = r.Reason }, ct);
        return await DayAsync(user, Day(b.SlotDate), ct);
    }

    public async Task<TourDay> CloseExceptionAsync(UserRecord user, Guid exceptionId, TourExceptionCloseRequest r, CancellationToken ct)
    {
        var rows = await Load(user, ct);
        var item = rows.Exceptions.FirstOrDefault(x => x.Id == exceptionId) ?? throw ApiException.NotFound("That exception was not found.");
        var resolution = Trimmed(r.Resolution);
        if (resolution is null || !R.TextFits(resolution)) throw Field("resolution", $"Say what was done, in {R.NoteMaxLength} characters or fewer.");
        if (!await store.CloseExceptionAsync(user.Id, exceptionId, resolution, clock.UtcNow, ct)) throw ApiException.Conflict("This exception is already closed.");
        await Audit(user, "LEASING_TOUR_EXCEPTION_CLOSED", exceptionId, new { }, ct);
        return await DayAsync(user, Day(rows.Bookings.First(b => b.Key == item.BookingKey).SlotDate), ct);
    }

    public async Task<TourDay> CloseDayAsync(UserRecord user, TourCloseoutRequest r, CancellationToken ct)
    {
        var rows = await Load(user, ct);
        var property = rows.Properties.FirstOrDefault(p => p.PropertyId == r.PropertyId) ?? throw Field("propertyId", "Choose one of your properties.");
        if (r.Date is null) throw Field("date", "Choose a date.");
        if (!R.TextFits(r.Note)) throw Field("note", $"Keep it within {R.NoteMaxLength} characters.");
        var closeout = Closeout(rows, property.PropertyKey, r.Date.Value);
        if (!closeout.CanClose) throw ApiException.Conflict("This day cannot be closed: every booked tour needs an outcome, and a day is closed once, on or after it.");
        if (!await store.CloseDayAsync(user.Id, property.PropertyKey, r.Date.Value, Trimmed(r.Note), clock.UtcNow, ct)) throw Changed();
        await Audit(user, "LEASING_TOUR_DAY_CLOSED", property.PropertyId, new { date = r.Date }, ct);
        return await DayAsync(user, r.Date, ct);
    }

    public async Task<SelfGuidedData> SelfGuidedAsync(UserRecord user, CancellationToken ct)
    {
        var profile = await prospects.ProfileAsync(user.Id, ct);
        if (profile?.EmailVerifiedAtUtc is null) return new SelfGuidedData([], Steps, Fallback, "Verify your email address to see your tours. " + SelfNote);
        var today = clock.Today;
        var rows = await store.ForVisitorAsync(LeasingLeadRules.NormalizeEmail(user.EmailAddress), today, ct);
        var tours = rows.Bookings.Select(b =>
        {
            var checks = R.Eligibility(Facts(rows, b), today);
            var credential = rows.Credentials.LastOrDefault(c => c.BookingKey == b.Key);
            var state = credential is null ? null : R.CredentialState(credential.RevokedAtUtc is not null, b.Status, Day(b.SlotDate), today);
            return new SelfGuidedTour(rows.Properties.First(p => p.PropertyKey == b.PropertyKey).Name, LeasingTourRules.DayLabel(Day(b.SlotDate)), LeasingTourRules.TimeLabel(b.Start),
                checks.Select(Check).ToList(), checks.All(c => c.Passed), credential is null ? null : Masked(credential.LastFour), state is null ? null : R.CredentialLabel(state));
        }).ToList();
        return new SelfGuidedData(tours, Steps, Fallback, SelfNote);
    }

    private Task<TourDayRows> Load(UserRecord user, CancellationToken ct) =>
        store.LoadAsync(user.Id, clock.UtcNow, clock.Today.AddDays(-R.DaysBack), clock.Today.AddDays(R.DaysAhead), ct);

    private async Task<(TourDayRows Rows, TourDayBookingRow Booking)> Find(UserRecord user, Guid bookingId, CancellationToken ct)
    {
        var rows = await Load(user, ct);
        return (rows, rows.Bookings.FirstOrDefault(b => b.Id == bookingId) ?? throw ApiException.NotFound("That booking was not found."));
    }

    private static DateOnly Day(DateTime d) => DateOnly.FromDateTime(d);
    private static List<string> Hosts(TourDayRows rows, long propertyKey) => rows.Windows.Where(w => w.PropertyKey == propertyKey && !string.IsNullOrEmpty(w.HostName)).Select(w => w.HostName!).Distinct().Order().ToList();

    private static TourDayReadinessRow? ReadinessOn(TourDayRows rows, long propertyKey, DateTime date) => rows.Readiness.FirstOrDefault(x => x.PropertyKey == propertyKey && x.CheckDate == date);

    private static SelfGuidedFacts Facts(TourDayRows rows, TourDayBookingRow b) => new(rows.Properties.First(p => p.PropertyKey == b.PropertyKey).SelfGuided, b.Status, Day(b.SlotDate), b.Start,
        b.EmailVerified, b.AccessNeed, b.PartySize, ReadinessOn(rows, b.PropertyKey, b.SlotDate) is { FailedItems.Length: 0 });

    private IReadOnlyList<string> Allowed(TourDayRows rows, TourDayBookingRow b)
    {
        var sent = rows.Messages.Where(m => m.BookingKey == b.Key).Select(m => (m.Kind, m.AtUtc)).ToList();
        var theirs = rows.Bookings.Where(x => x.PropertyKey == b.PropertyKey && x.Email == b.Email).Select(x => x.Key).ToHashSet();
        var offers = rows.Messages.Count(m => m.Kind == "RESCHEDULE_OFFER" && theirs.Contains(m.BookingKey));
        return R.AllowedMessages(b.Status, Day(b.SlotDate), clock.Today, b.FollowUp, sent, offers, clock.UtcNow);
    }

    private TourDayCloseout Closeout(TourDayRows rows, long propertyKey, DateOnly date)
    {
        var tours = rows.Bookings.Where(b => b.PropertyKey == propertyKey && Day(b.SlotDate) == date).ToList();
        var keys = tours.Select(b => b.Key).ToHashSet();
        var closed = rows.Closeouts.FirstOrDefault(x => x.PropertyKey == propertyKey && Day(x.CloseDate) == date);
        var unrecorded = tours.Count(b => b.Status == "BOOKED");
        return new TourDayCloseout(tours.Count(b => b.Status == "ATTENDED"), tours.Count(b => b.Status == "NO_SHOW"), tours.Count(b => b.Status == "CANCELLED"), tours.Count(b => b.Reschedules > 0), unrecorded,
            rows.Exceptions.Count(x => x.ClosedAtUtc is null && keys.Contains(x.BookingKey)), tours.Count(b => b.FollowUpRequested),
            tours.Count(b => rows.Credentials.Any(c => c.BookingKey == b.Key && c.RevokedAtUtc is null && R.CredentialState(false, b.Status, date, clock.Today) == "EXPIRED")),
            closed?.By, closed?.AtUtc, closed?.Note, R.CanClose(date, clock.Today, unrecorded, closed is not null));
    }

    private static TourDayCheck Check(EligibilityCheck c) => new(c.Code, c.Label, c.Passed, c.Detail);
    private static string Masked(string lastFour) => "••••" + lastFour;
    private static List<TourDayChoice> Choices(IReadOnlyDictionary<string, string> d) => d.Select(x => new TourDayChoice(x.Key, x.Value)).ToList();
    private static string Mask(string email) => email.IndexOf('@') is var at and > 0 ? $"{email[0]}***{email[at..]}" : "***";

    private TourDay Build(TourDayRows rows, DateOnly date, UserRecord user)
    {
        var today = clock.Today;
        var names = rows.Properties.ToDictionary(p => p.PropertyKey, p => p.Name);
        var facts = rows.Bookings.Select(b =>
        {
            var window = rows.Windows.FirstOrDefault(w => w.PropertyKey == b.PropertyKey && w.Weekday == LeasingTourRules.Weekday(Day(b.SlotDate)) && w.Start == b.Start);
            var atSlot = rows.Bookings.Count(x => x.PropertyKey == b.PropertyKey && x.SlotDate == b.SlotDate && x.Start == b.Start && x.Status != "CANCELLED" && !x.WalkIn);
            return new RosterFacts(b.Id, Day(b.SlotDate), b.Start, b.Status, b.HostName, window?.Capacity, b.WalkIn ? 0 : atSlot, b.Reschedules);
        }).ToList();
        var flags = R.Flags(facts);

        TourDayTour Tour(TourDayBookingRow b)
        {
            var d = Day(b.SlotDate);
            var status = LeasingTourRules.StatusOn(b.Status, d, today);
            var credential = rows.Credentials.LastOrDefault(c => c.BookingKey == b.Key);
            TourDayCredential? shown = null;
            if (credential is not null)
            {
                var state = R.CredentialState(credential.RevokedAtUtc is not null, b.Status, d, today);
                var events = rows.Events.Where(e => e.CredentialKey == credential.Key).Select(e => new TourDayEvent(e.Kind, e.Kind switch { "ISSUED" => "Issued", "USED" => "Used", "DENIED" => "Entry denied", _ => "Cancelled" }, e.Resource, e.AtUtc)).ToList();
                var summary = events.Any(e => e.Kind == "DENIED") ? "An entry was denied. Send the visitor to the property team." : events.Any(e => e.Kind == "USED") ? "The provider reports it was used." : R.EventNote;
                shown = new TourDayCredential(Masked(credential.LastFour), $"{LeasingTourRules.DayLabel(d)}, {LeasingTourRules.TimeLabel(b.Start)} for {LeasingTourRules.SlotMinutes} minutes", state, R.CredentialLabel(state), events, summary);
            }
            var checks = R.Eligibility(Facts(rows, b), today);
            var messages = rows.Messages.Where(m => m.BookingKey == b.Key).Select(m => new TourDayMessage(R.MessageKinds[m.Kind], m.Channel == "PHONE" ? "Phone" : "Email", m.AtUtc, "Recorded, not sent")).ToList();
            var outcome = b.Status is "ATTENDED" or "NO_SHOW"
                ? new TourDayOutcome(b.Status == "ATTENDED", b.Shown, b.Questions, b.Interest is null ? null : R.Interests[b.Interest], b.Reason is null ? null : R.NoShowReasons.GetValueOrDefault(b.Reason), b.FollowUpRequested, b.Impression)
                : null;
            return new TourDayTour(b.Id, b.PropertyId, names[b.PropertyKey], b.GivenName, b.FollowUp == "PHONE" && b.Phone is not null ? $"{Mask(b.Email)}, {b.Phone}" : Mask(b.Email), b.FollowUp, d,
                LeasingTourRules.DayLabel(d), LeasingTourRules.TimeLabel(b.Start), b.PartySize, b.AccessNeed, b.HostName,
                rows.Properties.First(p => p.PropertyKey == b.PropertyKey).MeetingPoint ?? "Ask at the front desk", status, LeasingTourRules.StatusLabel(status), flags[b.Id], b.ArrivedAtUtc, b.ArrivedParty, b.WalkIn,
                R.CanCheckIn(b.Status, d, today, b.ArrivedAtUtc is not null), R.CanRecord(b.Status, d, today), outcome, shown, checks.Select(Check).ToList(),
                checks.All(c => c.Passed) && (credential is null || credential.RevokedAtUtc is not null), messages, Allowed(rows, b), b.FollowUp != "NONE" && (b.Status == "BOOKED" ? LeasingTourRules.CanChange(b.Status, d, today) : R.CanMove(b.Status)));
        }

        var dates = Enumerable.Range(-R.DaysBack, R.DaysBack + R.DaysAhead + 1).Select(today.AddDays)
            .Select(d => (d, n: rows.Bookings.Count(b => Day(b.SlotDate) == d && b.Status != "CANCELLED")))
            .Where(x => x.n > 0 || x.d == today || x.d == date)
            .Select(x => new TourDayDate(x.d, x.d == today ? "Today" : LeasingTourRules.DayLabel(x.d), x.n)).ToList();
        var capacity = rows.Windows.Where(w => w.Weekday == LeasingTourRules.Weekday(date)).Select(w =>
        {
            var p = rows.Properties.First(x => x.PropertyKey == w.PropertyKey);
            var booked = rows.Bookings.Count(b => b.PropertyKey == w.PropertyKey && Day(b.SlotDate) == date && b.Start == w.Start && b.Status != "CANCELLED" && !b.WalkIn);
            return new TourDaySlot(p.PropertyId, p.Name, LeasingTourRules.TimeKey(w.Start), LeasingTourRules.TimeLabel(w.Start), w.Capacity, booked, w.HostName);
        }).ToList();
        // A tour moved or missed in the last days, unless the person already has another booked at the property.
        var missed = rows.Bookings.Where(b => R.CanMove(b.Status) && Day(b.SlotDate) <= today && Day(b.SlotDate) >= today.AddDays(-R.DaysBack)
            && !rows.Bookings.Any(x => x.PropertyKey == b.PropertyKey && x.Email == b.Email && x.Status == "BOOKED" && Day(x.SlotDate) >= today)).Select(Tour).ToList();
        var properties = rows.Properties.Select(p =>
        {
            var ready = ReadinessOn(rows, p.PropertyKey, date.ToDateTime(TimeOnly.MinValue));
            var failed = ready?.FailedItems.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(f => R.Readiness.GetValueOrDefault(f, f)).ToList();
            return new TourDayProperty(p.PropertyId, p.Name, p.MeetingPoint, p.AccessText, p.EmergencyText, p.RouteVersion, p.ReviewedOn is { } r ? Day(r) : null, p.SelfGuided,
                rows.Stops.Where(s => s.PropertyKey == p.PropertyKey).Select(s => new TourDayStop(s.Kind, s.Name, s.Points, s.NeedsLiveCheck, s.Closed, s.Alternative)).ToList(),
                rows.Units.Where(u => u.PropertyKey == p.PropertyKey).Select(u => u.Label).ToList(), Hosts(rows, p.PropertyKey),
                ready is null ? null : new TourDayReadiness(failed!.Count == 0, failed, ready.SubstituteUnit, ready.Note, ready.By, ready.AtUtc), Closeout(rows, p.PropertyKey, date));
        }).ToList();
        var exceptions = rows.Exceptions.Select(x =>
        {
            var b = rows.Bookings.First(t => t.Key == x.BookingKey);
            return new TourDayException(x.Id, b.Id, b.GivenName, names[b.PropertyKey], Day(b.SlotDate), R.ExceptionReasons[x.Reason], x.Note, x.Owner, x.OwnerKey == user.Id, x.ClosedAtUtc is null, x.Resolution, x.CreatedAtUtc);
        }).ToList();

        return new TourDay(date, LeasingTourRules.DayLabel(date), today, dates, rows.Bookings.Where(b => Day(b.SlotDate) == date).Select(Tour).ToList(), missed, capacity, properties, exceptions,
            Choices(R.Readiness), Choices(R.Interests), Choices(R.NoShowReasons), Choices(R.ExceptionReasons), Choices(R.MessageKinds), R.CredentialNote, Note);
    }

    private static string? Trimmed(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    private static ApiException Field(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static ApiException Changed() => ApiException.Conflict("Something changed. Reload and try again.");
    private static ApiException Gone() => ApiException.Conflict("That time is no longer open. Choose another.");
    private Task Audit(UserRecord user, string action, Guid id, object detail, CancellationToken ct) =>
        audit.WriteAsync(user.ExternalSubject, action, "LeasingTourDay", id, AuditOutcome.Success, detail, ct);
}
