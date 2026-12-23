using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface ILivingToolService
{
    /// <summary>Runs one of the resident's tools. Null when there is no such tool.</summary>
    Task<ToolResultData?> RunAsync(UserRecord user, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct);
}

/// <summary>
/// Reads for the Campus Living resident's tools (docs/tool-expansion-plan.md, TA1) and hands them to the pure calculators. Every read is the resident's own page service, resolved from the
/// token, so a tool shows nothing a page would not. Nothing is written, sent or logged.
/// </summary>
public sealed class LivingToolService(ILivingService living, IDailyService daily, IMoveInService moveIn, IMoveOutService moveOut, ICommunityService community, ICommunityLifeService life,
    ILivingRenewalService renewal, ITouchpointService touchpoints, IFamilySharingService family, IClock clock) : ILivingToolService
{
    public async Task<ToolResultData?> RunAsync(UserRecord user, string code, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct)
    {
        var today = clock.Today;
        string? Chosen(string key) => choices.TryGetValue(key, out var v) ? v : null;
        DateOnly? Date(string key) => DateOnly.TryParseExact(Chosen(key), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        decimal? Number(string key) => inputs.TryGetValue(key, out var v) ? v : null;
        async Task<IReadOnlyList<TouchpointItemData>> Updates() => (await touchpoints.ListAsync(user, null, null, ct)).Items;
        async Task<LivingProfileData> Profile() => (await living.MeAsync(user, ct)).Profile;

        switch (code)
        {
            case "living-my-week":
                return ToolCalculators.LivingMyWeek(today, await daily.BalanceAsync(user, ct), await daily.AmenitiesAsync(user, ct), await life.EventsAsync(user, ct),
                    await daily.GuestsAsync(user, ct), await daily.PackagesAsync(user, ct));
            case "living-key-dates":
                return ToolCalculators.LivingKeyDates(today, await Profile(), await moveIn.ArrivalAsync(user, ct), await renewal.OfferAsync(user, ct), await moveOut.GetAsync(user, ct),
                    await daily.BalanceAsync(user, ct));
            case "living-do-first":
            {
                // The readiness checklist only asks for anything before move-in day.
                var readiness = (await Profile()).MoveInDate >= today ? await moveIn.ReadinessAsync(user, ct) : null;
                return ToolCalculators.LivingDoFirst(await daily.BalanceAsync(user, ct), await Updates(), readiness, await daily.PackagesAsync(user, ct));
            }
            case "living-copy-notice": return ToolCalculators.LivingCopyNotice(await Updates(), Chosen("notice"));
            case "living-ready-per-day": return ToolCalculators.LivingReadyPerDay(await moveIn.ReadinessAsync(user, ct), (await Profile()).DaysToMoveIn);
            case "living-leave-by":
                return ToolCalculators.LivingLeaveBy(await moveIn.ArrivalAsync(user, ct), (int?)Number(LivingToolSpecs.TravelMinutes),
                    (int?)Number(LivingToolSpecs.BufferMinutes) ?? LivingToolSpecs.DefaultBufferMinutes);
            case "living-arrival-sheet":
                return ToolCalculators.LivingArrivalSheet(await Profile(), await moveIn.ArrivalAsync(user, ct), await moveIn.ReadinessAsync(user, ct), await life.PackingAsync(user, ct));
            case "living-unclaimed-packing": return ToolCalculators.LivingUnclaimedPacking(await life.PackingAsync(user, ct));
            case "living-coverage-check": return ToolCalculators.LivingCoverageCheck(await moveIn.InspectionAsync(user, ct));
            case "living-due-by": return ToolCalculators.LivingDueBy(today, await daily.BalanceAsync(user, ct), Date("by"));
            case "living-explain-charge": return ToolCalculators.LivingExplainCharge(await daily.BalanceAsync(user, ct), Chosen("charge"));
            case "living-month-budget": return ToolCalculators.LivingMonthBudget(await daily.BalanceAsync(user, ct));

            case "living-suggest-category": return ToolCalculators.LivingSuggestCategory(Chosen("what"));
            case "living-visit-window": return ToolCalculators.LivingVisitWindow(today, await daily.RequestsAsync(user, ct), Chosen("request"));
            case "living-repair-summary": return ToolCalculators.LivingRepairSummary(await daily.RequestsAsync(user, ct));
            case "living-collect-by": return ToolCalculators.LivingCollectBy(today, await daily.PackagesAsync(user, ct));
            case "living-guest-allowance": return ToolCalculators.LivingGuestAllowance(await daily.GuestsAsync(user, ct), Date("visit"));
            case "living-free-amenity": return ToolCalculators.LivingFreeAmenity(await daily.AmenitiesAsync(user, ct), Date("day"), Chosen("amenity"));
            case "living-clash-check": return ToolCalculators.LivingClashCheck(await Timed(user, today, ct));
            case "living-calendar-file": return ToolCalculators.LivingCalendarFile(await Timed(user, today, ct), clock.UtcNow);
            case "living-agreement-gaps": return ToolCalculators.LivingAgreementGaps(await community.AgreementAsync(user, ct));
            case "living-my-chores": return ToolCalculators.LivingMyChores(await community.ChoresAsync(user, ct));
            case "living-split-preview": return ToolCalculators.LivingSplitPreview(await life.BillsAsync(user, ct), Number("amount"));
            case "living-settle-up": return ToolCalculators.LivingSettleUp(await life.BillsAsync(user, ct));
            case "living-post-check": return ToolCalculators.LivingPostCheck(await life.BoardAsync(user, ct), Chosen("category") ?? CommunityLifeRules.BoardCategories[0].Code, Chosen("title"), Chosen("body"));

            case "living-stay-or-go": return ToolCalculators.LivingStayOrGo(today, (await Profile()).LeaseEnd, await renewal.OfferAsync(user, ct));
            case "living-compare-options": return ToolCalculators.LivingCompareOptions(await renewal.OfferAsync(user, ct));
            case "living-who-answered": return ToolCalculators.LivingWhoAnswered(await renewal.GroupAsync(user, ct));
            case "living-deposit-risk": return ToolCalculators.LivingDepositRisk(await moveOut.GetAsync(user, ct));
            case "living-find-slot": return ToolCalculators.LivingFindSlot(await moveOut.GetAsync(user, ct));
            case "living-deduction-check": return ToolCalculators.LivingDeductionCheck(await moveOut.GetAsync(user, ct), Chosen("deduction"));
            case "living-wrap-up": return ToolCalculators.LivingWrapUp(await moveOut.GetAsync(user, ct));
            case "living-who-can-see": return ToolCalculators.LivingWhoCanSee(await family.ResidentViewAsync(user, ct));
            case "living-record-finder": return ToolCalculators.LivingRecordFinder(Chosen("find") is null ? [] : await Findable(user, ct), Chosen("find"));
            case "living-quiet-check": return ToolCalculators.LivingQuietCheck(await touchpoints.PrefsAsync(user, ct), (int?)Number("hour"));
            case "living-can-change": return ToolCalculators.LivingCanChange(await Changeable(user, today, ct), Chosen("item"));
            case "living-copy-page":
            {
                var (title, lines) = await Page(user, Chosen("page") ?? "balance", today, ct);
                return ToolCalculators.LivingCopyPage(title, lines);
            }
            case "living-which-page": return ToolCalculators.LivingWhichPage(Chosen("topic"));
            default: return null;
        }
    }

    private static string At(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>What the resident has ahead that takes place at a time.</summary>
    private async Task<IReadOnlyList<TimedLine>> Timed(UserRecord user, DateOnly today, CancellationToken ct)
    {
        var events = await life.EventsAsync(user, ct);
        var amenities = await daily.AmenitiesAsync(user, ct);
        var arrival = await moveIn.ArrivalAsync(user, ct);
        var leaving = await moveOut.GetAsync(user, ct);
        List<TimedLine> list =
        [
            .. events.Items.Where(e => e.Status == "GOING").Select(e => new TimedLine(e.Date, e.StartMinute, e.EndMinute, e.Title)),
            .. amenities.Bookings.Where(b => b.Status is "BOOKED" or "CHECKED_IN").Select(b => new TimedLine(b.Date, b.StartMinute, b.EndMinute, b.AmenityLabel)),
            // A move-out booking has a start only; half an hour is assumed, as for loading.
            .. leaving.Bookings.Select(b => new TimedLine(b.Date, b.StartMinute, b.StartMinute + MoveInParameters.LoadingMinutes, "Move-out booking")),
        ];
        if (arrival.Booking is { } a) list.Add(new TimedLine(a.Date, a.StartMinute, a.EndMinute, "Move-in time"));
        return list.Where(t => t.Date >= today).ToList();
    }

    private async Task<IReadOnlyList<FindableLine>> Findable(UserRecord user, CancellationToken ct)
    {
        var updates = (await touchpoints.ListAsync(user, null, null, ct)).Items;
        var requests = await daily.RequestsAsync(user, ct);
        var balance = await daily.BalanceAsync(user, ct);
        var events = await life.EventsAsync(user, ct);
        var amenities = await daily.AmenitiesAsync(user, ct);
        return
        [
            .. updates.Select(u => new FindableLine("Updates", u.IssuedOn, u.Title)),
            .. requests.Items.Select(r => new FindableLine("Requests", r.Created, $"{r.CategoryLabel}: {r.Description}")),
            .. balance.Lines.Select(l => new FindableLine("Balance", l.DueDate, l.Label)),
            .. events.Items.Select(e => new FindableLine("Events", e.Date, e.Title)),
            .. amenities.Bookings.Select(b => new FindableLine("Amenity bookings", b.Date, b.AmenityLabel)),
        ];
    }

    private async Task<IReadOnlyList<ChangeableItem>> Changeable(UserRecord user, DateOnly today, CancellationToken ct)
    {
        var events = await life.EventsAsync(user, ct);
        var amenities = await daily.AmenitiesAsync(user, ct);
        var guests = await daily.GuestsAsync(user, ct);
        var arrival = await moveIn.ArrivalAsync(user, ct);
        var leaving = await moveOut.GetAsync(user, ct);
        var bills = await life.BillsAsync(user, ct);
        List<ChangeableItem> list =
        [
            .. events.Items.Where(e => e.Status == "GOING").Select(e => new ChangeableItem($"event-{e.Id:N}", $"{e.Title}, {At(e.Date)}", "You can cancel your place on the Events page.", e.Date)),
            .. amenities.Bookings.Where(b => b.Status == "BOOKED" && b.Date >= today).Select(b => new ChangeableItem($"booking-{b.Id:N}", $"{b.AmenityLabel}, {At(b.Date)}",
                $"You can cancel it on the Amenity booking page. Not checked in within {DailyParameters.NoShowReleaseMinutes} minutes of the start, it is released.", b.Date)),
            .. guests.Items.Where(g => g.Status == "ACTIVE").Select(g => new ChangeableItem($"guest-{g.Id:N}", $"Guest pass, {At(g.VisitDate)}", "You can cancel it on the Guest passes page while it is active.", g.VisitDate)),
            .. leaving.KeysReturned ? [] : leaving.Bookings.Select(b => new ChangeableItem($"leave-{b.Kind}", $"Move-out booking, {At(b.Date)}",
                "You can pick another offered time on the Self-audit page until your keys are returned.", b.Date)),
            .. bills.Items.Where(b => b.Mine).Select(b => new ChangeableItem($"bill-{b.Id:N}", $"{b.KindLabel} bill, {At(b.Date)}", "You added it, so you can remove it on the Bill split page.", b.Date)),
        ];
        if (arrival.Booking is { } a && a.Date >= today)
            list.Add(new ChangeableItem("arrival", $"Move-in time, {At(a.Date)}", "You can cancel it and book another open time on the Move-in slot page.", a.Date));
        return list;
    }

    private async Task<(string Title, IReadOnlyList<string> Lines)> Page(UserRecord user, string page, DateOnly today, CancellationToken ct)
    {
        switch (page)
        {
            case "requests":
                return ("Repair requests", (await daily.RequestsAsync(user, ct)).Items.Select(r => $"{r.CategoryLabel}, reported {At(r.Created)}, {r.Steps.FirstOrDefault(s => s.Code == r.Status)?.Label ?? r.Status}").ToList());
            case "events":
                return ("Events", (await life.EventsAsync(user, ct)).Items.Where(e => e.Date >= today).Select(e => $"{e.Title}, {At(e.Date)}, {e.Place}").ToList());
            case "bookings":
                return ("Amenity bookings", (await daily.AmenitiesAsync(user, ct)).Bookings.Where(b => b.Date >= today).Select(b => $"{b.AmenityLabel}, {At(b.Date)}").ToList());
            case "updates":
                return ("Updates", (await touchpoints.ListAsync(user, null, null, ct)).Items.Select(u => $"{u.Title}, {At(u.IssuedOn)}").ToList());
            default:
                return ("Balance", (await daily.BalanceAsync(user, ct)).Lines.Where(l => l.Open > 0m)
                    .Select(l => string.Create(CultureInfo.InvariantCulture, $"{l.Label}, due {At(l.DueDate)}, ${l.Open:#,0.00}")).ToList());
        }
    }
}
