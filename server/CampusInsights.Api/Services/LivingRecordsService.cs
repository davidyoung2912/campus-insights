using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public sealed record LivingDataFile(byte[] Bytes, string FileName, int Rows);

public interface ILivingRecordsService
{
    Task<LivingDataFile> MyDataAsync(UserRecord user, CancellationToken ct);
}

/// <summary>
/// "Privacy and my data" (Campus Living CL13b): one CSV of the signed-in resident's own record, composed from the same services their pages use, so it can never show more than the
/// pages do. Nothing names another resident, no internal key is written, and pickup, fast-pass and guest pass codes are left out because they open things.
/// </summary>
public sealed class LivingRecordsService(ILivingService living, ITouchpointService touchpoints, IDailyService daily, IMoveInService moveIn, IMoveOutService moveOut,
    ILivingRenewalService renewal, ICommunityService community, ICommunityLifeService life, IClock clock) : ILivingRecordsService
{
    private static readonly string[] Headers = ["Section", "Item", "Date", "Status", "Detail"];

    public async Task<LivingDataFile> MyDataAsync(UserRecord user, CancellationToken ct)
    {
        var rows = new List<IReadOnlyList<object?>>();
        void Add(string section, string item, object? date, string? status, string? detail) => rows.Add([section, item, date, status, detail]);

        var me = await living.MeAsync(user, ct);
        var p = me.Profile;
        Add("Your details", "First name", null, null, p.FirstName);
        Add("Your details", "Home", null, null, $"{p.PropertyName}, unit {p.UnitCode}");
        Add("Your details", "Lease", p.LeaseStart, me.Stage.Label, $"Ends {p.LeaseEnd:yyyy-MM-dd}");
        Add("Your details", "Move-in", p.MoveInDate, null, null);

        await Section(async () =>
        {
            foreach (var i in (await touchpoints.ListAsync(user, null, "all", ct)).Items)
            {
                var d = await touchpoints.GetAsync(user, i.Id, ct);
                var answer = d.ResponseText is { } text ? $" Your reason: {text}" : d.Rating is { } r ? $" Your rating: {r}" : "";
                Add("Updates", i.Title, i.IssuedOn, i.Status, $"{i.Kind}. {i.Body}{(d.Ack is { } a ? $" Wording version {a.Version}." : "")}{answer}");
            }
        });
        await Section(async () =>
        {
            foreach (var c in (await daily.BalanceAsync(user, ct)).Lines) Add("Charges", c.Label, c.DueDate, c.Status, $"Amount {c.Amount}, paid {c.Paid}, open {c.Open}");
        });
        await Section(async () =>
        {
            foreach (var r in (await daily.RequestsAsync(user, ct)).Items) Add("Repairs", r.CategoryLabel, r.Created, r.Status, $"{r.Description}{(r.Rating is { } n ? $" (rated {n})" : "")}{string.Concat(r.Notes.Where(x => !x.FromTeam).Select(x => $" | You wrote: {x.Text}"))}{(r.Recovery is { } k ? $" | Not fixed: {k.Reason}" : "")}");
        });
        await Section(async () =>
        {
            foreach (var k in (await daily.PackagesAsync(user, ct)).Items) Add("Parcels", k.Carrier, k.Received, k.Status, k.Issue is null ? null : $"Problem reported: {k.Issue.Label}");
        });
        await Section(async () =>
        {
            foreach (var g in (await daily.GuestsAsync(user, ct)).Items) Add("Guest passes", g.GuestName, g.VisitDate, g.Status, $"{g.Nights} night(s)");
        });
        await Section(async () =>
        {
            foreach (var b in (await daily.AmenitiesAsync(user, ct)).Bookings) Add("Bookings", b.AmenityLabel, b.Date, b.Status, $"{Time(b.StartMinute)} to {Time(b.EndMinute)}");
        });
        await Section(async () =>
        {
            foreach (var i in (await moveIn.ReadinessAsync(user, ct)).Groups.SelectMany(g => g.Items)) Add("Move-in checklist", i.Label, null, i.Status, i.ReferenceCode);
        });
        await Section(async () =>
        {
            if ((await moveIn.ArrivalAsync(user, ct)).Booking is { } b) Add("Arrival", "Move-in time", b.Date, "BOOKED", Time(b.StartMinute));
        });
        await Section(async () =>
        {
            var i = await moveIn.InspectionAsync(user, ct);
            foreach (var a in i.Areas.Where(a => a.Condition is not null)) Add("Move-in inspection", a.Label, null, a.Condition, a.Note);
        });
        await Section(async () =>
        {
            var m = await moveOut.GetAsync(user, ct);
            foreach (var c in m.Audit.Items.Where(c => c.Done)) Add("Move-out", c.Label, null, "DONE", null);
            foreach (var b in m.Bookings) Add("Move-out", b.Kind, b.Date, "BOOKED", Time(b.StartMinute));
            foreach (var l in m.Deposit?.Lines ?? []) Add("Deposit", l.Label, null, l.Status, $"Amount {l.Amount}. {l.Explanation}");
            if (m.Forwarding is { } f) Add("Move-out", "Forwarding address", null, null, $"{f.Line}, {f.City}, {f.State} {f.Zip}");
        });
        await Section(async () =>
        {
            var r = await renewal.OfferAsync(user, ct);
            if (r.Decision is { } d) Add("Renewal", d.AnswerLabel, d.DecidedOn, r.Status, d.Reason);
        });
        await Section(async () =>
        {
            var h = await community.HouseholdAsync(user, ct);
            if (h.HasHousehold) Add("Household", "What you share with roommates", null, h.Mine.Shared ? "SHARED" : "NOT SHARED", h.Mine.Shared ? $"{h.Mine.Intro} {string.Join(", ", h.Mine.Interests)}".Trim() : null);
        });
        await Section(async () =>
        {
            foreach (var e in (await life.EventsAsync(user, ct)).Items.Where(e => e.Status == "GOING")) Add("Events", e.Title, e.Date, e.Status, string.Join(", ", e.MyDiet));
            foreach (var c in (await life.ClubsAsync(user, ct)).Items.Where(c => c.Mine)) Add("Clubs", c.Name, null, "JOINED", null);
            foreach (var b in (await life.BoardAsync(user, ct)).Items.Where(b => b.Mine)) Add("Your board posts", b.Title, b.Posted, b.State, b.Body);
            foreach (var b in (await life.BillsAsync(user, ct)).Items.Where(b => b.Mine)) Add("Household bills you paid", b.KindLabel, b.Date, null, $"Amount {b.Amount}");
        });
        await Section(async () =>
        {
            var n = await touchpoints.PrefsAsync(user, ct);
            foreach (var x in n.Preferences) Add("Notification choices", $"{x.Category} by {x.Channel}", null, x.On ? "ON" : "OFF", null);
            Add("Notification choices", "Quiet hours", null, null, $"{Time(n.QuietStartMinute)} to {Time(n.QuietEndMinute)}");
        });

        string[] notes =
        [
            "Campus Living: your own record. Every person, building and figure in this demonstration is fictional.",
            $"As of {clock.Today:yyyy-MM-dd}. Pickup, fast-pass and guest pass codes are left out. Nothing about another resident is included.",
        ];
        return new LivingDataFile(System.Text.Encoding.UTF8.GetBytes(CsvWriter.Write(notes, Headers, rows)), "campus-living-my-data.csv", rows.Count);
    }

    private static string Time(int minute) => $"{minute / 60:00}:{minute % 60:00}";

    /// <summary>A part of the record the resident has nothing in yet (no household, no move-out) is left empty. A refusal is not swallowed.</summary>
    private static async Task Section(Func<Task> read)
    {
        try { await read(); }
        catch (ApiException e) when (e.Status is StatusCodes.Status404NotFound or StatusCodes.Status409Conflict) { }
    }
}
