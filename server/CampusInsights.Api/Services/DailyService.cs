using System.Security.Cryptography;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IDailyService
{
    Task<BalanceData> BalanceAsync(UserRecord user, CancellationToken ct);
    Task<RequestsData> RequestsAsync(UserRecord user, CancellationToken ct);
    Task<RequestsData> AddRequestAsync(UserRecord user, NewRequestRequest request, CancellationToken ct);
    Task<RequestsData> AdvanceRequestAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<RequestsData> RateRequestAsync(UserRecord user, Guid id, RateRequestRequest request, CancellationToken ct);
    Task<PackagesData> PackagesAsync(UserRecord user, CancellationToken ct);
    Task<PackagesData> CollectPackageAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<GuestsData> GuestsAsync(UserRecord user, CancellationToken ct);
    Task<GuestsData> AddGuestAsync(UserRecord user, NewGuestRequest request, CancellationToken ct);
    Task<GuestsData> CancelGuestAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<AmenitiesData> AmenitiesAsync(UserRecord user, CancellationToken ct);
    Task<AmenitiesData> BookAmenityAsync(UserRecord user, AmenityBookRequest request, CancellationToken ct);
    Task<AmenitiesData> CancelBookingAsync(UserRecord user, Guid id, CancellationToken ct);
}

/// <summary>
/// The daily routine for the signed-in resident (plan CL9): balance, problems and repairs, parcels, guest passes and amenity booking. The store resolves "me" from the token, so no
/// resident id is accepted. The rules are pure (<see cref="RequestRules"/>, <see cref="GuestRules"/>, <see cref="PackageRules"/>, <see cref="AmenityRules"/>, <see cref="BalanceRules"/>);
/// this service reads, applies a rule, writes and audits with codes only (never a description, a note or a guest's name). Nothing here moves money.
/// </summary>
public sealed class DailyService(IDailyStore store, ILivingStore living, LivingOptions options, IClock clock, IAuditLog audit) : IDailyService
{
    public const string PayNote = "Paying happens in the property's payment portal. This demonstration shows what you owe but never takes a payment, and it does not link to a real portal.";
    public const string RequestNote = "Photos are samples picked from a short list in this demonstration. Nothing you pick is uploaded. The window is an estimate, not a promise.";
    public const string PackageNote = "Show your pickup code at the front desk. Collecting here stands in for the desk scan in this demonstration.";
    public const string GuestNote = "A guest pass is a code for the front desk with your guest's first name. It is not a key. Nothing is sent to your guest.";
    public const string AmenityNote = "A booking not checked in within " + "15 minutes of its start is released for someone else. Check-in at the desk is not built in this demonstration.";

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static ApiException NotResident() => ApiException.Forbidden("This account is not a Campus Living resident.");

    // ---- Balance ------------------------------------------------------------------------------------------------

    public async Task<BalanceData> BalanceAsync(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var rows = await store.ChargesAsync(user.Id, today, ct) ?? throw NotResident();
        var lines = rows.Select(r =>
        {
            var open = BalanceRules.Open(r.Amount, r.Paid, r.WrittenOff);
            var status = BalanceRules.Status(r.Due, open, today);
            return new ChargeLineData(r.Type, BalanceRules.TypeLabel(r.Type), r.Due, r.Amount, r.Paid, open, status, BalanceRules.Explain(r.Type, r.Due, r.Amount, r.Paid, r.WrittenOff, status));
        }).ToList();
        var overdue = lines.Where(l => l.Status == "OVERDUE").Sum(l => l.Open);
        var due = overdue + lines.Where(l => l.Status == "DUE").Sum(l => l.Open);
        var upcoming = lines.Where(l => l.Status == "UPCOMING").Sum(l => l.Open);
        return new BalanceData(today, due, overdue, upcoming, lines, PayNote);
    }

    // ---- Requests -----------------------------------------------------------------------------------------------

    public async Task<RequestsData> RequestsAsync(UserRecord user, CancellationToken ct) => await BuildRequests(user, ct);

    public async Task<RequestsData> AddRequestAsync(UserRecord user, NewRequestRequest request, CancellationToken ct)
    {
        var problem = RequestRules.Check(request.Category, request.Description, request.PhotoCode);
        if (problem is { } p) throw Bad(p.Field, p.Message);
        if (!await store.AddRequestAsync(user.Id, request.Category, request.Description.Trim(), request.PermissionToEnter, request.HasPets, request.PhotoCode, clock.Today, ct)) throw NotResident();
        await audit.WriteAsync(user.ExternalSubject, "LIVING_REQUEST_ADD", "LIVING", null, AuditOutcome.Success, new { category = request.Category }, ct);
        return await BuildRequests(user, ct);
    }

    /// <summary>Demonstration only: moves a request one step along, standing in for the property team's work. Off unless the demonstration controls are on and the resident is a demonstration resident.</summary>
    public async Task<RequestsData> AdvanceRequestAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        if (!options.DemoControls) throw ApiException.NotFound();
        var self = await living.SelfAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        if (!self.IsDemo) throw ApiException.Forbidden("Only a demonstration resident can move a request along.");
        var read = await store.RequestsAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        var row = read.Items.FirstOrDefault(r => r.Id == id) ?? throw ApiException.NotFound();
        var next = RequestStages.Next(row.Status) ?? throw ApiException.Conflict("This request is already done.");
        if (!await store.SetRequestStatusAsync(user.Id, id, row.Status, next, ct)) throw ApiException.Conflict("This request changed. Reload and try again.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_REQUEST_ADVANCE", "LIVING", null, AuditOutcome.Success, new { to = next }, ct);
        return await BuildRequests(user, ct);
    }

    public async Task<RequestsData> RateRequestAsync(UserRecord user, Guid id, RateRequestRequest request, CancellationToken ct)
    {
        var problem = RequestRules.CheckRating(request.Rating, request.Note);
        if (problem is { } p) throw Bad(p.Field, p.Message);
        var read = await store.RequestsAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        var row = read.Items.FirstOrDefault(r => r.Id == id) ?? throw ApiException.NotFound();
        if (!RequestRules.CanRate(row.Status, row.Rating)) throw ApiException.Conflict(row.Rating is not null ? "You already rated this repair." : "You can rate a repair once it is done.");
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (!await store.RateRequestAsync(user.Id, id, request.Rating, note, RequestRules.WantsFollowUp(request.Rating), ct)) throw ApiException.Conflict("This request changed. Reload and try again.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_REQUEST_RATE", "LIVING", null, AuditOutcome.Success, new { rating = request.Rating }, ct);
        return await BuildRequests(user, ct);
    }

    private async Task<RequestsData> BuildRequests(UserRecord user, CancellationToken ct)
    {
        var read = await store.RequestsAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        var demo = options.DemoControls && (await living.SelfAsync(user.Id, clock.Today, ct))?.IsDemo == true;
        var items = read.Items.Select(r =>
        {
            var cat = RequestRules.Find(r.Category);
            var (from, to) = RequestRules.Window(r.Created, r.Category);
            var reached = RequestStages.Order.Select((o, i) => (o, i)).ToList();
            var at = RequestStages.Order.Select(o => o.Code).ToList().IndexOf(r.Status);
            var steps = reached.Select(x => new RequestStepData(x.o.Code, x.o.Label, x.i <= at)).ToList();
            return new RequestData(r.Id, r.Category, cat?.Label ?? "Something else", r.Description, r.Status, r.Created, from, to, r.Enter, r.Pets, r.Photo, r.Rating, r.FollowUp,
                RequestRules.CanRate(r.Status, r.Rating), demo && RequestStages.Next(r.Status) is not null, steps);
        }).ToList();
        var already = read.Items.Select(r => r.Description).ToHashSet();
        var suggestions = read.Defects
            .Where(d => !already.Contains(d.Note))
            .Select(d => new RequestSuggestionData(d.Area, InspectionCatalog.Areas.FirstOrDefault(a => a.Code == d.Area).Label ?? d.Area, RequestRules.CategoryForArea(d.Area), d.Note, d.Photo)).ToList();
        return new RequestsData(items, RequestRules.Categories.Select(c => new RequestCategoryData(c.Code, c.Label)).ToList(),
            InspectionCatalog.SamplePhotos.Select(p => new InspectionPhotoData(p.Code, p.Label)).ToList(), suggestions, DailyParameters.MaxDescription, RequestNote);
    }

    // ---- Packages -----------------------------------------------------------------------------------------------

    public async Task<PackagesData> PackagesAsync(UserRecord user, CancellationToken ct) => await BuildPackages(user, ct);

    public async Task<PackagesData> CollectPackageAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        _ = await store.PackagesAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        if (!await store.CollectPackageAsync(user.Id, id, clock.Today, ct)) throw ApiException.NotFound("That parcel is not waiting for you.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_PACKAGE_COLLECT", "LIVING", null, AuditOutcome.Success, new { }, ct);
        return await BuildPackages(user, ct);
    }

    private async Task<PackagesData> BuildPackages(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var rows = await store.PackagesAsync(user.Id, today, ct) ?? throw NotResident();
        var items = rows.Select(p =>
        {
            var waiting = p.PickedUp is null;
            return new PackageData(p.Id, p.Carrier, p.Received, waiting ? "WAITING" : "COLLECTED", waiting ? p.PickupCode : null, waiting ? p.Shelf : null,
                waiting ? PackageRules.DaysWaiting(p.Received, today) : 0, PackageRules.CollectSoon(p.Received, p.PickedUp, today), p.PickedUp);
        }).ToList();
        return new PackagesData(items, items.Count(i => i.Status == "WAITING"), PackageNote);
    }

    // ---- Guests -------------------------------------------------------------------------------------------------

    public async Task<GuestsData> GuestsAsync(UserRecord user, CancellationToken ct) => await BuildGuests(user, ct);

    public async Task<GuestsData> AddGuestAsync(UserRecord user, NewGuestRequest request, CancellationToken ct)
    {
        var today = clock.Today;
        var problem = GuestRules.Check(request.GuestName, request.VisitDate, request.Nights, today);
        if (problem is { } p) throw Bad(p.Field, p.Message);
        _ = await store.GuestsAsync(user.Id, today, ct) ?? throw NotResident();
        var outcome = await store.AddGuestAsync(user.Id, request.GuestName.Trim(), request.VisitDate, request.Nights, GuestRules.PassCode(RandomNumberGenerator.GetBytes(8)), DailyParameters.MaxActiveGuestPasses, today, ct);
        if (outcome == GuestOutcome.TooMany) throw ApiException.Conflict($"You can have {DailyParameters.MaxActiveGuestPasses} active guest passes. Cancel one to make another.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_GUEST_ADD", "LIVING", null, AuditOutcome.Success, new { nights = request.Nights }, ct);
        return await BuildGuests(user, ct);
    }

    public async Task<GuestsData> CancelGuestAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        _ = await store.GuestsAsync(user.Id, clock.Today, ct) ?? throw NotResident();
        if (!await store.CancelGuestAsync(user.Id, id, ct)) throw ApiException.NotFound("That guest pass is not active.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_GUEST_CANCEL", "LIVING", null, AuditOutcome.Success, new { }, ct);
        return await BuildGuests(user, ct);
    }

    private async Task<GuestsData> BuildGuests(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var rows = await store.GuestsAsync(user.Id, today, ct) ?? throw NotResident();
        var items = rows.Select(g => new GuestPassData(g.Id, g.Name, g.Visit, g.Nights, g.Code, GuestRules.Status(g.Visit, g.Nights, g.Cancelled, today))).ToList();
        return new GuestsData(today, items, items.Count(i => i.Status == "ACTIVE"), DailyParameters.MaxActiveGuestPasses, DailyParameters.MaxGuestNights, DailyParameters.GuestAdvanceDays, GuestNote);
    }

    // ---- Amenities ----------------------------------------------------------------------------------------------

    public async Task<AmenitiesData> AmenitiesAsync(UserRecord user, CancellationToken ct) => await BuildAmenities(user, ct);

    public async Task<AmenitiesData> BookAmenityAsync(UserRecord user, AmenityBookRequest request, CancellationToken ct)
    {
        var today = clock.Today;
        if (request.Date < today || request.Date > today.AddDays(DailyParameters.AmenityAdvanceDays)) throw Bad("date", $"Book from today up to {DailyParameters.AmenityAdvanceDays} days ahead.");
        if (request.Date == today && NowMinute() > request.StartMinute + DailyParameters.NoShowReleaseMinutes) throw ApiException.Conflict("That time has passed.");
        _ = await store.AmenitiesAsync(user.Id, today, today, today, ct) ?? throw NotResident();
        var outcome = await store.BookAmenityAsync(user.Id, request.AmenityId, request.Date, request.StartMinute, DailyParameters.MaxUpcomingBookings, today, ct);
        switch (outcome)
        {
            case AmenityOutcome.NoSuchAmenity: throw ApiException.NotFound("That amenity time is not available.");
            case AmenityOutcome.Full: throw ApiException.Conflict("That time is full. Pick another.");
            case AmenityOutcome.AlreadyBooked: throw ApiException.Conflict("You already have this amenity that day.");
            case AmenityOutcome.TooMany: throw ApiException.Conflict($"You can hold {DailyParameters.MaxUpcomingBookings} upcoming bookings. Cancel one to book another.");
        }
        await audit.WriteAsync(user.ExternalSubject, "LIVING_AMENITY_BOOK", "LIVING", null, AuditOutcome.Success, new { date = request.Date, startMinute = request.StartMinute }, ct);
        return await BuildAmenities(user, ct);
    }

    public async Task<AmenitiesData> CancelBookingAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        _ = await store.AmenitiesAsync(user.Id, clock.Today, clock.Today, clock.Today, ct) ?? throw NotResident();
        if (!await store.CancelBookingAsync(user.Id, id, ct)) throw ApiException.NotFound("That booking is not active.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_AMENITY_CANCEL", "LIVING", null, AuditOutcome.Success, new { }, ct);
        return await BuildAmenities(user, ct);
    }

    private int NowMinute() { var n = clock.UtcNow; return n.Hour * 60 + n.Minute; }

    private async Task<AmenitiesData> BuildAmenities(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var nowMinute = NowMinute();
        var last = today.AddDays(DailyParameters.AmenityAdvanceDays);
        var read = await store.AmenitiesAsync(user.Id, today, last, today, ct) ?? throw NotResident();
        var amenities = read.Amenities.Select(a => new AmenityData(a.Id, a.Code, a.Label, a.Capacity,
            Enumerable.Range(0, DailyParameters.AmenityAdvanceDays + 1).Select(d => today.AddDays(d)).Select(date =>
                new AmenityDayData(date, AmenityRules.SlotStarts(a.Open, a.Close, a.SlotMinutes).Select(start =>
                {
                    var t = read.Taken.FirstOrDefault(x => x.AmenityId == a.Id && x.Date == date && x.Start == start);
                    var remaining = AmenityRules.Remaining(a.Capacity, t?.Taken ?? 0);
                    return new AmenitySlotData(start, start + a.SlotMinutes, remaining, t?.Mine ?? false, remaining == 0 && !(t?.Mine ?? false),
                        date == today && nowMinute > start + DailyParameters.NoShowReleaseMinutes);
                }).ToList())).ToList())).ToList();
        var labels = read.Amenities.ToDictionary(a => a.Id, a => (a.Label, a.SlotMinutes));
        var bookings = read.Mine.Where(b => labels.ContainsKey(b.AmenityId))
            .Select(b => new AmenityBookingData(b.Id, b.AmenityId, labels[b.AmenityId].Label, b.Date, b.Start, b.Start + labels[b.AmenityId].SlotMinutes,
                AmenityRules.Status(b.Cancelled, b.CheckedIn, b.Date, b.Start, today, nowMinute))).ToList();
        return new AmenitiesData(today, amenities, bookings, DailyParameters.MaxUpcomingBookings, DailyParameters.NoShowReleaseMinutes, AmenityNote);
    }
}
