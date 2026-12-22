using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Add-on revenue (E6), short stays (E7) and move-in days (E8).</summary>
public static class ResidenceReviews
{
    /// <summary>Starting values, untuned.</summary>
    public const decimal UseTarget = 0.90m;
    public const int TurnStartsMonth = 8;

    private static readonly string[] Kinds = ["PARKING", "PET", "FURNITURE", "STORAGE"];

    public static int Nights(ShortStayRow s) => s.DepartureDate.DayNumber - s.ArrivalDate.DayNumber;
    public static decimal Value(ShortStayRow s) => s.Beds * Nights(s) * s.NightlyRate;
    /// <summary>A stay that has not left before the August turn begins.</summary>
    public static bool Conflicts(ShortStayRow s) => s.DepartureDate >= new DateOnly(s.ArrivalDate.Year, TurnStartsMonth, 1);

    public static BuiltReview AddOns(ReviewPage page, AddOnFacts f)
    {
        decimal Revenue(AddOnStockRow s) => s.Billed * s.MonthlyPrice;
        var capacity = f.Stock.Sum(s => s.Capacity);
        var beds = f.Rents.Sum(r => r.Beds);
        page.Figure("revenue", "Add-on revenue a month", "CURRENCY", f.Stock.Sum(Revenue), "Billed only");
        page.Figure("use", "Inventory in use", "PERCENT", GrowthReviews.Ratio(f.Stock.Sum(s => s.InUse), capacity, 4));
        page.Figure("unbilled", "In use and not billed", "CURRENCY", f.Stock.Sum(s => (s.InUse - s.Billed) * s.MonthlyPrice), "A month");
        page.Figure("waiting", "On a waiting list", "COUNT", f.Stock.Sum(s => s.Waiting));

        var properties = f.Stock.Select(s => s.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        var bedsAt = f.Rents.ToDictionary(r => r.PropertyCode, r => r.Beds);
        page.Chart("MARIMEKKO", "Add-on revenue a bed, by property", "Nothing is billed.",
            [.. properties.Count == 0 ? [] : Kinds.Select(k => ReviewPage.Series(k, ReviewCatalog.Words(k), "CURRENCY",
                properties.Select(p => (page.Name(p), GrowthReviews.Ratio(f.Stock.Where(s => s.PropertyCode == p && s.KindCode == k).Sum(Revenue), bedsAt.GetValueOrDefault(p), 2)))))]);
        page.Chart("TREEMAP", "Add-on revenue by kind", "Nothing is billed.", ReviewPage.Series("kinds", "A month", "CURRENCY",
            Kinds.Select(k => (ReviewCatalog.Words(k), (decimal?)f.Stock.Where(s => s.KindCode == k).Sum(Revenue))).Where(x => x.Item2 > 0)));
        var parking = f.Stock.Where(s => s.KindCode == "PARKING" && s.Capacity > 0).OrderBy(s => s.PropertyCode, StringComparer.Ordinal).ToList();
        page.Shape("BULLET", "Parking in use against target", "No parking.", "PERCENT",
            parking.Select(s => new ChartPoint(page.Name(s.PropertyCode), (double)GrowthReviews.Ratio(s.InUse, s.Capacity, 4)!.Value, Target: (double)UseTarget)));
        page.Shape("WATERFALL", "Rent to total monthly revenue a bed", "No leases.", "CURRENCY", beds == 0 ? [] : ReviewPage.Bridge(
            ("Rent", Math.Round(f.Rents.Sum(r => r.Rent) / beds, 2)),
            Kinds.Select(k => (ReviewCatalog.Words(k), Math.Round(f.Stock.Where(s => s.KindCode == k).Sum(Revenue) / beds, 2))), "Total"));
        page.Chart("SCATTER", "Parking price against take-up", "No parking.", "Monthly price", "Permits in use",
            new ChartSeries("parking", "Properties", "PERCENT", parking.Select(s => new ChartPoint((double)s.MonthlyPrice, (double)GrowthReviews.Ratio(s.InUse, s.Capacity, 4)!.Value, page.Name(s.PropertyCode))).ToList(), "CURRENCY"));

        var handled = page.Records.Where(r => r.SubjectCode is not null).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        var price = f.Stock.ToDictionary(s => (s.PropertyCode, s.KindCode), s => s.MonthlyPrice);
        var free = f.Stock.ToDictionary(s => (s.PropertyCode, s.KindCode), s => s.Capacity - s.InUse);
        void Leases(string key, string title, bool waiting, string action, string empty) => page.List(key, title, [("Lease", "TEXT"), ("Property", "TEXT"), ("What", "TEXT"), ("Since", "DATE"), ("A month", "CURRENCY")],
            f.Leases.Where(l => l.IsWaiting == waiting && !handled.Contains($"{l.LeaseCode}:{l.KindCode}")).OrderBy(l => l.StartDate).ThenBy(l => l.LeaseCode, StringComparer.Ordinal).Select(l =>
                new ReviewLine($"{l.LeaseCode}:{l.KindCode}", [l.LeaseCode, page.Name(l.PropertyCode), ReviewCatalog.Words(l.KindCode), l.StartDate, price.GetValueOrDefault((l.PropertyCode, l.KindCode))],
                    $"{ReviewCatalog.Words(l.KindCode)} for {l.LeaseCode}", Property(l.PropertyCode),
                    Actions: !waiting || free.GetValueOrDefault((l.PropertyCode, l.KindCode)) > 0 ? [action] : [], Amount: price.GetValueOrDefault((l.PropertyCode, l.KindCode)))), empty);
        Leases("unbilled", "In use and not billed", false, "bill-item", "Everything in use is billed.");
        Leases("waiting", "Waiting, longest first", true, "give-space", "Nobody is waiting.");
        page.RecordList("given", "Spaces given here", ["ADDON_ALLOCATION"], [], "None given.");
        page.RecordList("billing", "Items sent for billing", ["ADDON_BILL"], [("A month", "CURRENCY", r => r.Amount)], "None.");
        page.RecordList("prices", "Price proposals", ["ADDON_PRICE"], [("Price", "CURRENCY", r => r.Amount)], "None proposed.");
        page.Command("propose-addon-price");
        page.RecordList("asked", "Asked for by residents", ["ADDON_ASK"], [], "Nothing is waiting.");
        return page.Build("This fall's parking, pet places, furniture and storage: what there is, what is held, what is billed and who waits. Revenue counts billed items only. Nothing is charged from here.");
    }

    public static BuiltReview ShortStays(ReviewPage page, ShortStayFacts f)
    {
        var summer = page.AsOf.Month >= 9 ? page.AsOf.Year + 1 : page.AsOf.Year;
        // Each summer is read as it stood the same day of its own year.
        ShortStayRow[] Of(int year) => f.Stays.Where(s => s.ArrivalDate.Year == year && s.EnquiryDate <= page.AsOf.AddYears(year - summer)).ToArray();
        var now = Of(summer);
        var last = Of(summer - 1);
        bool Confirmed(ShortStayRow s, int year) => s.ConfirmedDate is { } d && d <= page.AsOf.AddYears(year - summer);
        bool Held(ShortStayRow s) => s.HeldDate <= page.AsOf;
        var confirmed = now.Where(s => Confirmed(s, summer)).ToList();

        page.Figure("enquiries", $"Enquiries, summer {summer}", "COUNT", now.Length);
        page.Figure("beds", "Beds confirmed", "BEDS", confirmed.Sum(s => s.Beds));
        page.Figure("value", "Confirmed value", "CURRENCY", confirmed.Sum(Value));
        page.Figure("pace", "Against the same day last year", "PERCENT", SupplyReviews.Change(confirmed.Sum(Value), last.Where(s => Confirmed(s, summer - 1)).Sum(Value)));
        page.Figure("conflicts", "Held blocks in the turn window", "COUNT", now.Count(s => Held(s) && Conflicts(s)));

        page.Chart("FUNNEL", "Enquiry to confirmed", "No enquiries yet.", ReviewPage.Series("pipeline", "Enquiries", "COUNT", now.Length == 0 ? [] :
        [
            ("Enquired", now.Length), ("Quoted", now.Count(s => s.QuotedDate <= page.AsOf)), ("Held", now.Count(Held)), ("Confirmed", confirmed.Count),
        ]));
        page.Shape("TIMELINE", "Held and confirmed blocks against the August turn", "Nothing is held.", "BEDS",
            now.Where(Held).OrderByDescending(s => s.DepartureDate).Take(25).Select(s => new ChartPoint($"{s.BookingCode}, {page.Name(s.PropertyCode)}", s.Beds,
                Low: ReviewPage.Day(s.ArrivalDate), High: ReviewPage.Day(s.DepartureDate))));
        static DateOnly Week(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
        var nights = now.Where(Held).SelectMany(s => Enumerable.Range(0, Nights(s)).Select(i => (Week: Week(s.ArrivalDate.AddDays(i)), s.Beds)))
            .GroupBy(x => x.Week).OrderBy(g => g.Key).ToList();
        page.Chart("AREA", "Bed nights by week, held and confirmed", "Nothing is held.",
            ReviewPage.Series("nights", "Bed nights", "COUNT", nights.Select(g => (g.Key.ToString("dd MMM", CultureInfo.InvariantCulture), (decimal?)g.Sum(x => x.Beds)))));
        page.Chart("DONUT", "Confirmed value by kind of stay", "Nothing is confirmed.", ReviewPage.Series("segments", "Value", "CURRENCY",
            confirmed.GroupBy(s => s.SegmentCode).OrderByDescending(g => g.Sum(Value)).Select(g => (ReviewCatalog.Words(g.Key), (decimal?)g.Sum(Value)))));
        var properties = now.Concat(last).Select(s => s.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("SLOPE", "Confirmed value, last summer to this", "Nothing is confirmed.",
            ReviewPage.Series("last", "Last year", "CURRENCY", properties.Select(p => (page.Name(p), (decimal?)last.Where(s => s.PropertyCode == p && Confirmed(s, summer - 1)).Sum(Value)))),
            ReviewPage.Series("this", "This year", "CURRENCY", properties.Select(p => (page.Name(p), (decimal?)confirmed.Where(s => s.PropertyCode == p).Sum(Value)))));

        var handled = page.Records.Where(r => r.SubjectCode is not null).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("open", "Open enquiries, soonest arrival first", [("Enquiry", "TEXT"), ("Property", "TEXT"), ("Kind", "TEXT"), ("Beds", "NUMBER"), ("Arrives", "DATE"), ("Leaves", "DATE"), ("Value", "CURRENCY")],
            now.Where(s => !Confirmed(s, summer) && s.ArrivalDate >= page.AsOf && !handled.Contains(s.BookingCode)).OrderBy(s => s.ArrivalDate).ThenBy(s => s.BookingCode, StringComparer.Ordinal).Select(s =>
                new ReviewLine(s.BookingCode, [s.BookingCode, page.Name(s.PropertyCode), ReviewCatalog.Words(s.SegmentCode), s.Beds, s.ArrivalDate, s.DepartureDate, Value(s)],
                    s.BookingCode, Property(s.PropertyCode), Actions: Held(s) ? ["request-block", "release-hold"] : ["quote-stay", "request-block"], Amount: Value(s))),
            "No enquiry is open.");
        page.List("conflicts", "Held into the turn window", [("Enquiry", "TEXT"), ("Property", "TEXT"), ("Beds", "NUMBER"), ("Leaves", "DATE")],
            now.Where(s => Held(s) && Conflicts(s) && !handled.Contains(s.BookingCode + ":turn")).OrderByDescending(s => s.DepartureDate).ThenBy(s => s.BookingCode, StringComparer.Ordinal).Select(s =>
                new ReviewLine(s.BookingCode + ":turn", [s.BookingCode, page.Name(s.PropertyCode), s.Beds, s.DepartureDate], $"Turn conflict with {s.BookingCode}", Property(s.PropertyCode),
                    Actions: ["flag-turn"])),
            "No held block runs into the turn.");
        page.RecordList("logged", "Enquiries logged here", ["STAY_ENQUIRY"], [("Beds", "NUMBER", r => r.Amount), ("Arrives", "DATE", r => r.TargetDate)], "None logged.");
        page.RecordList("blocks", "Group blocks", ["GROUP_BLOCK"], [("Value", "CURRENCY", r => r.Amount)], "None asked for.");
        page.RecordList("other", "Quotes, releases and turn flags", ["STAY_QUOTE", "HOLD_RELEASE", "TURN_CONFLICT"], [], "None.");
        page.Command("log-enquiry");
        return page.Build(string.Create(CultureInfo.InvariantCulture, $"Stays for summer {summer}, against summer {summer - 1} as it stood the same day of that year. The August turn is taken to start on 1 August. Quoting and holding are records only; nothing is sent or charged."));
    }

    public static BuiltReview MoveDays(ReviewPage page, MoveDayFacts f)
    {
        var from = page.AsOf.ToDateTime(TimeOnly.MinValue);
        var coming = f.Slots.Where(s => s.SlotStart >= from).ToList();
        var past = f.Arrivals.Where(a => a.SlotStart < from).ToList();
        var booked = f.Arrivals.Where(a => a.SlotStart >= from).ToList();
        var over = coming.Where(s => s.Booked > s.Capacity).ToList();
        var waits = past.Where(a => a.QueueMinutes is not null).ToList();

        page.Figure("booked", "Booked for the next move-in", "COUNT", booked.Count);
        page.Figure("over", "Slots over capacity", "COUNT", over.Count);
        page.Figure("unconfirmed", "Booked, not confirmed", "COUNT", booked.Count(a => !a.Confirmed));
        page.Figure("queue", "Average queue last move-in, minutes", "SCORE", GrowthReviews.Ratio(waits.Sum(a => a.QueueMinutes!.Value), waits.Count, 1));

        var shown = booked.Count > 0 ? booked : past;
        var days = shown.Select(a => DateOnly.FromDateTime(a.SlotStart)).Distinct().Order().ToList();
        var hours = shown.Select(a => a.SlotStart.Hour).Distinct().Order().ToList();
        page.Chart("PUNCHCARD", booked.Count > 0 ? "Arrivals booked, by day and hour" : "Arrivals last move-in, by day and hour", "No arrivals booked.",
            [.. days.TakeLast(8).Select(d => ReviewPage.Series(d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), d.ToString("ddd dd MMM", CultureInfo.InvariantCulture), "COUNT",
                hours.Select(h => ($"{h:00}:00", (decimal?)shown.Count(a => DateOnly.FromDateTime(a.SlotStart) == d && a.SlotStart.Hour == h)))))]);
        page.Chart("GRID", "Bookings for each member of staff, next move-in", "No slots are open.",
            [.. coming.GroupBy(s => s.PropertyCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => ReviewPage.Series(g.Key, page.Name(g.Key), "SCORE",
                g.Select(s => s.SlotStart.Hour).Distinct().Order().Select(h => ($"{h:00}:00", GrowthReviews.Ratio(g.Where(s => s.SlotStart.Hour == h).Sum(s => s.Booked), g.Where(s => s.SlotStart.Hour == h).Sum(s => s.StaffCount), 1)))))]);
        page.Chart("PARETO", "Faults found at the last move-in", "No faults recorded.", ReviewPage.Series("issues", "Arrivals", "COUNT",
            past.Where(a => a.IssueCode is not null).GroupBy(a => a.IssueCode!).OrderByDescending(g => g.Count()).Select(g => (ReviewCatalog.Words(g.Key), (decimal?)g.Count()))));
        var pastDays = past.Select(a => DateOnly.FromDateTime(a.SlotStart)).Distinct().Order().ToList();
        page.Chart("LINE", "Last move-in: arrived against booked, running total", "No past move-in.",
            [.. pastDays.Count == 0 ? [] : new[] { ("Booked", false), ("Arrived", true) }.Select(s => ReviewPage.Series(s.Item1, s.Item1, "COUNT",
                pastDays.Select(d => (d.ToString("dd MMM", CultureInfo.InvariantCulture), (decimal?)past.Count(a => DateOnly.FromDateTime(a.SlotStart) <= d && (!s.Item2 || a.ArrivedDate is not null))))))]);
        string[] checks = ["Slots within capacity", "Arrival confirmed", "Bed assigned"];
        page.Chart("STATUS", "Readiness for the next move-in, by property", "Nobody has booked.",
            [.. booked.GroupBy(a => a.PropertyCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
            {
                static int State(decimal share) => share >= 0.95m ? 2 : share >= 0.80m ? 1 : 0;
                var slots = coming.Where(s => s.PropertyCode == g.Key).ToList();
                decimal[] shares = [slots.Count == 0 ? 0 : (decimal)slots.Count(s => s.Booked <= s.Capacity) / slots.Count, (decimal)g.Count(a => a.Confirmed) / g.Count(), (decimal)g.Count(a => a.Assigned) / g.Count()];
                return new ChartSeries(g.Key, page.Name(g.Key), "COUNT", checks.Select((c, i) => new ChartPoint(c, State(shares[i]))).ToList());
            })]);

        var handled = page.Records.Where(r => r.SubjectCode is not null).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        var overSlots = over.Select(s => (s.PropertyCode, s.SlotStart)).ToHashSet();
        page.List("over", "Slots over capacity", [("Property", "TEXT"), ("Day", "DATE"), ("Hour", "TEXT"), ("Booked", "NUMBER"), ("Capacity", "NUMBER"), ("Staff", "NUMBER")],
            over.OrderByDescending(s => s.Booked - s.Capacity).ThenBy(s => s.SlotStart).Select(s => new ReviewLine($"{s.PropertyCode}:{s.SlotStart:yyyyMMddHH}",
                [page.Name(s.PropertyCode), DateOnly.FromDateTime(s.SlotStart), $"{s.SlotStart.Hour:00}:00", s.Booked, s.Capacity, s.StaffCount],
                $"Slot {s.SlotStart:dd MMM HH}:00 at {page.Name(s.PropertyCode)}", Property(s.PropertyCode))),
            "No slot is over capacity.");
        page.List("to-move", "Booked into a full slot, not confirmed", [("Lease", "TEXT"), ("Property", "TEXT"), ("Day", "DATE"), ("Hour", "TEXT")],
            booked.Where(a => !a.Confirmed && overSlots.Contains((a.PropertyCode, a.SlotStart)) && !handled.Contains(a.LeaseCode)).OrderBy(a => a.SlotStart).ThenBy(a => a.LeaseCode, StringComparer.Ordinal)
                .Select(a => new ReviewLine(a.LeaseCode, [a.LeaseCode, page.Name(a.PropertyCode), DateOnly.FromDateTime(a.SlotStart), $"{a.SlotStart.Hour:00}:00"], a.LeaseCode, Property(a.PropertyCode),
                    Actions: ["move-booking", "record-condition", "raise-issue"])),
            "Nobody needs moving.");
        page.List("faults", "Faults found at the last move-in", [("Lease", "TEXT"), ("Property", "TEXT"), ("Fault", "TEXT"), ("Arrived", "DATE")],
            past.Where(a => a.IssueCode is not null && !handled.Contains(a.LeaseCode)).OrderByDescending(a => a.ArrivedDate).ThenBy(a => a.LeaseCode, StringComparer.Ordinal).Select(a => new ReviewLine(a.LeaseCode,
                [a.LeaseCode, page.Name(a.PropertyCode), ReviewCatalog.Words(a.IssueCode!), a.ArrivedDate], a.LeaseCode, Property(a.PropertyCode), Actions: ["raise-issue"])),
            "No fault is waiting.");
        page.RecordList("plans", "Slots opened and staffing planned", ["ARRIVAL_SLOTS", "MOVE_STAFFING"], [("Number", "NUMBER", r => r.Amount), ("Day", "DATE", r => r.TargetDate)], "None yet.");
        page.RecordList("issues", "Issues raised", ["MOVE_ISSUE"], [], "None open.");
        page.RecordList("moves", "Bookings moved and checks recorded", ["BOOKING_MOVE", "CONDITION_CHECK"], [("To", "DATE", r => r.TargetDate)], "None.");
        page.Command("open-slots");
        page.Command("plan-staffing");
        return page.Build("Arrival slots and bookings as of the as-of date, with what happened at the last move-in. A slot is over capacity when more are booked than it holds. What is recorded here is kept beside the bookings.");
    }
}
