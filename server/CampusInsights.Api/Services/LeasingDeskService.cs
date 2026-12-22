using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.LeasingDeskRules;

namespace CampusInsights.Api.Services;

public interface ILeasingDeskService
{
    Task<DeskInbox> InboxAsync(UserRecord user, CancellationToken ct);
    Task<DeskLeadCard> CardAsync(UserRecord user, Guid leadId, CancellationToken ct);
    Task<DeskLeadCard> OwnerAsync(UserRecord user, Guid leadId, DeskOwnerRequest request, CancellationToken ct);
    Task<DeskLeadCard> MatchAsync(UserRecord user, Guid leadId, DeskMatchRequest request, CancellationToken ct);
    Task<DeskLeadCard> InteractionAsync(UserRecord user, Guid leadId, DeskInteractionRequest request, CancellationToken ct);
    Task<DeskLeadCard> NextStepAsync(UserRecord user, Guid leadId, DeskNextStepRequest request, CancellationToken ct);
    /// <summary>Records why a lead did not go ahead, for the Insights lead desk.</summary>
    Task LostAsync(UserRecord user, Guid leadId, LeadLostRequest request, CancellationToken ct);
    Task<DeskLeadCard> StepDoneAsync(UserRecord user, Guid leadId, DeskStepDoneRequest request, CancellationToken ct);
    Task<DeskShareCard> ShareCardAsync(UserRecord user, Guid leadId, string? planCode, CancellationToken ct);
    Task<DeskLeadCard> ShareAsync(UserRecord user, Guid leadId, DeskShareRequest request, CancellationToken ct);
    Task<DeskTourBoard> ToursAsync(UserRecord user, CancellationToken ct);
    Task<DeskTourBoard> BookTourAsync(UserRecord user, Guid leadId, DeskBookTourRequest request, CancellationToken ct);
    Task<DeskTourBoard> ChangeTourAsync(UserRecord user, Guid bookingId, DeskTourChangeRequest request, CancellationToken ct);
    Task<DeskEscalationList> EscalationsAsync(UserRecord user, CancellationToken ct);
    Task<DeskEscalationList> HandleAsync(UserRecord user, Guid escalationId, DeskHandleRequest request, CancellationToken ct);
    Task<DeskActivity> ActivityAsync(UserRecord user, CancellationToken ct);
    Task<DeskQualityData> QualityAsync(UserRecord user, CancellationToken ct);
}

/// <summary>
/// LSG13. The leasing consultant's pages: one lead per person and property over the public records at their assigned properties, who owns it, what to do next, contacts recorded (never sent), tours,
/// hand-offs and their own quality measures. A lead outside their properties does not exist for them. Changes are audited with codes and public ids only, never an address, a name or a note.
/// </summary>
public sealed class LeasingDeskService(ILeasingDeskStore store, ILeasingPublicStore publicStore, ILeasingPublicService publicPages, IAuditLog audit, IClock clock, IAskStore asks) : ILeasingDeskService
{
    private const string InboxNote = "One lead is one person at one property, gathered from public inquiries, tours, questions and applications at your assigned properties. The demonstration lead record is the source.";
    private const string CardNote = "Contacts you record are saved here and never sent. Screening detail and the reasons for a decision stay in the application system.";
    private const string TourNote = "Tours use the property's own tour times, in property time. Recording whether a tour took place belongs to the tour coordinator.";
    private const string EscalationNote = "Questions handed to a person, and callbacks asked by family supporters. A reply is recorded here and nothing is sent. No assistant answers for you.";
    private const string ActivityNote = "What you saved, newest first. Saved means saved in the demonstration lead record; there is no other system to write to.";
    private const string QualityNote = "Your own work, for coaching. Read each figure with its count; properties, lead mix and schedules differ, and there is no ranking.";

    public async Task<DeskInbox> InboxAsync(UserRecord user, CancellationToken ct)
    {
        var data = await Load(user, ct);
        var cases = R.Cases(data);
        var leads = cases.Select(c => Summary(c, user)).ToList();
        var matches = new List<DeskMatchData>();
        var seen = new HashSet<(long, string, string)>();
        foreach (var c in cases)
            foreach (var (other, why) in R.PossibleMatches(c, cases))
            {
                var (a, b) = R.Pair(c.Email, other.Email);
                if (!seen.Add((c.PropertyKey, a, b))) continue;
                var decision = data.Reviews.FirstOrDefault(r => r.PropertyKey == c.PropertyKey && r.EmailA == a && r.EmailB == b)?.Decision;
                matches.Add(new DeskMatchData(c.Id, other.Id, c.GivenName, other.GivenName, c.PropertyName, why, decision));
            }
        var colleagues = data.Colleagues.GroupBy(x => (x.Id, x.Name)).Select(g => new DeskColleagueData(g.Key.Id, g.Key.Name,
            cases.Where(c => g.Any(x => x.PropertyKey == c.PropertyKey)).Select(c => c.PropertyId).Distinct().ToList())).ToList();
        return new DeskInbox(leads, matches, colleagues, Choices(R.OwnerReasons), R.ResponseHours, InboxNote);
    }

    public async Task<DeskLeadCard> CardAsync(UserRecord user, Guid leadId, CancellationToken ct)
    {
        var data = await Load(user, ct);
        return Card(data, Find(R.Cases(data), leadId), user);
    }

    public async Task<DeskLeadCard> OwnerAsync(UserRecord user, Guid leadId, DeskOwnerRequest request, CancellationToken ct)
    {
        var data = await Load(user, ct);
        var c = Find(R.Cases(data), leadId);
        var errors = new Dictionary<string, string[]>();
        if (request.Action is not ("CLAIM" or "RELEASE" or "ASSIGN")) errors["action"] = ["Choose what to do."];
        if (request.Reason is null || !R.OwnerReasons.ContainsKey(request.Reason)) errors["reason"] = ["Choose a reason."];
        var colleague = request.Action == "ASSIGN" ? data.Colleagues.FirstOrDefault(x => x.Id == request.ColleagueId && x.PropertyKey == c.PropertyKey) : null;
        if (request.Action == "ASSIGN" && colleague is null) errors["colleagueId"] = ["Choose a colleague who covers this property."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var current = c.Work?.OwnerKey;
        if (request.Action == "RELEASE" && current != user.Id) throw ApiException.Conflict("You do not own this lead.");
        var owner = request.Action switch { "CLAIM" => user.Id, "ASSIGN" => colleague!.UserKey, _ => (long?)null };
        if (owner == current) throw ApiException.Conflict("The lead already has that owner.");
        var who = request.Action switch { "CLAIM" => current is null ? "Taken on" : $"Taken over from {c.Work!.OwnerName}", "ASSIGN" => $"Assigned to {colleague!.Name}", _ => "Released" };
        var history = new NewDeskHistory(user.Id, c.PropertyKey, c.Email, "OWNER", $"{who}: {R.OwnerReasons[request.Reason!]}", clock.UtcNow);
        if (!await store.SetOwnerAsync(user.Id, c.PropertyKey, c.Email, current, owner, history, ct)) throw Changed();
        await Audit(user, "LEASING_DESK_OWNER", c.Id, new { action = request.Action, reason = request.Reason }, ct);
        return await CardAsync(user, c.Id, ct);
    }

    public async Task<DeskLeadCard> MatchAsync(UserRecord user, Guid leadId, DeskMatchRequest request, CancellationToken ct)
    {
        var data = await Load(user, ct);
        var cases = R.Cases(data);
        var c = Find(cases, leadId);
        if (request.Decision is not ("SAME" or "DIFFERENT")) throw Field("decision", "Say whether these are the same person.");
        var other = R.PossibleMatches(c, cases).FirstOrDefault(m => m.Other.Id == request.OtherLeadId).Other ?? throw ApiException.NotFound("Those two leads are not a possible match.");
        var (a, b) = R.Pair(c.Email, other.Email);
        await store.SetMatchAsync(user.Id, c.PropertyKey, a, b, request.Decision, clock.UtcNow, ct);
        await Audit(user, "LEASING_DESK_MATCH", c.Id, new { decision = request.Decision }, ct);
        return await CardAsync(user, c.Id, ct);
    }

    public async Task<DeskLeadCard> InteractionAsync(UserRecord user, Guid leadId, DeskInteractionRequest r, CancellationToken ct)
    {
        var data = await Load(user, ct);
        var c = Find(R.Cases(data), leadId);
        var errors = R.CheckInteraction(r.Channel, r.Direction, r.Category, r.Note, r.RequestId, c.FollowUp);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        await Record(user, c, r.RequestId!.Value, r.Channel!, r.Direction!, r.Category!, Trimmed(r.Note), ct);
        return await CardAsync(user, c.Id, ct);
    }

    /// <summary>A repeated request id is the same save arriving twice: it is answered as saved and writes nothing.</summary>
    private async Task Record(UserRecord user, DeskCase c, Guid requestId, string channel, string direction, string category, string? note, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        if (await store.AddInteractionAsync(new NewDeskInteraction(user.Id, c.PropertyKey, c.Email, id, requestId, channel, direction, category, note, clock.UtcNow), ct))
            await Audit(user, "LEASING_DESK_CONTACT", id, new { channel, direction, category }, ct);
    }

    public async Task LostAsync(UserRecord user, Guid leadId, LeadLostRequest r, CancellationToken ct)
    {
        var c = Find(R.Cases(await Load(user, ct)), leadId);
        if (r.Reason is null || !AskCatalog.LossReasons.Contains(r.Reason)) throw Field("reason", "Say why.");
        var ask = new NewAsk("leads", "LEAD_LOSS", c.PropertyKey, null, c.Id.ToString(), $"Lead lost at {c.PropertyName}", null, null, r.Reason, null, user.Id, clock.Today, clock.UtcNow);
        if (!await asks.AddAsync(ask, ct)) throw ApiException.Conflict("A reason is already recorded for this lead.");
        await Audit(user, "LEASING_DESK_LOST", c.Id, new { reason = r.Reason }, ct);
    }

    public async Task<DeskLeadCard> NextStepAsync(UserRecord user, Guid leadId, DeskNextStepRequest r, CancellationToken ct)
    {
        var data = await Load(user, ct);
        var c = Find(R.Cases(data), leadId);
        var errors = R.CheckNextStep(r.Code, r.DueOn, clock.Today);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var history = new NewDeskHistory(user.Id, c.PropertyKey, c.Email, "NEXT", $"Next step: {R.NextSteps[r.Code!]}", clock.UtcNow, r.DueOn);
        if (!await store.SetNextStepAsync(user.Id, c.PropertyKey, c.Email, r.Code, r.DueOn, r.Version, history, ct)) throw Changed();
        await Audit(user, "LEASING_DESK_NEXT", c.Id, new { code = r.Code, dueOn = r.DueOn }, ct);
        return await CardAsync(user, c.Id, ct);
    }

    public async Task<DeskLeadCard> StepDoneAsync(UserRecord user, Guid leadId, DeskStepDoneRequest r, CancellationToken ct)
    {
        var data = await Load(user, ct);
        var c = Find(R.Cases(data), leadId);
        if (r.Outcome is null || !R.Outcomes.ContainsKey(r.Outcome)) throw Field("outcome", "Say how it went.");
        if (c.Work?.NextCode is not { } code) throw ApiException.Conflict("There is no next step to finish.");
        var history = new NewDeskHistory(user.Id, c.PropertyKey, c.Email, "DONE", $"{R.NextSteps[code]}: {R.Outcomes[r.Outcome]}", clock.UtcNow, c.Work.NextDueOn, clock.Today);
        if (!await store.SetNextStepAsync(user.Id, c.PropertyKey, c.Email, null, null, r.Version, history, ct)) throw Changed();
        await Audit(user, "LEASING_DESK_DONE", c.Id, new { outcome = r.Outcome }, ct);
        return await CardAsync(user, c.Id, ct);
    }

    public async Task<DeskShareCard> ShareCardAsync(UserRecord user, Guid leadId, string? planCode, CancellationToken ct)
    {
        var data = await Load(user, ct);
        return await ShareCard(Find(R.Cases(data), leadId), planCode, ct);
    }

    /// <summary>Read from the published listing each time, so a figure is as current as the public page.</summary>
    private async Task<DeskShareCard> ShareCard(DeskCase c, string? planCode, CancellationToken ct)
    {
        var p = await publicPages.DetailAsync(c.PropertyId, ct);
        var plan = (string.IsNullOrEmpty(planCode) ? p.FloorPlans.FirstOrDefault() : p.FloorPlans.FirstOrDefault(x => x.Code == planCode)) ?? throw ApiException.NotFound("That floor plan was not found.");
        var availability = p.Availability.Plans.FirstOrDefault(x => x.FloorPlanCode == plan.Code);
        var costs = p.Facts.Where(f => f.Topic is "FEE" or "DEPOSIT" or "UTILITY")
            .Select(f => $"{f.Label}: {(f.Amount is { } amount ? $"${amount:N2}{(f.Period == "MONTHLY" ? " a month" : " once")}. " : "")}{f.Detail} (reviewed {f.ReviewedOn:d MMM yyyy})").ToList();
        return new DeskShareCard(p.Id, p.Name, plan.Code, plan.Name, p.FloorPlans.Select(x => new DeskChoice(x.Code, x.Name)).ToList(), availability?.MonthlyRatePerBed, availability?.RateAsOf,
            p.Availability.RateBasis, p.Availability.TermLabel, availability?.StatusLabel ?? p.Availability.StatusLabel, availability?.OpenBeds, p.Availability.AsOf, p.Availability.ConfidenceLabel, costs,
            "An option summary from the published listing. It is not a quote or a reservation; fees are shown apart and never added into a total.");
    }

    public async Task<DeskLeadCard> ShareAsync(UserRecord user, Guid leadId, DeskShareRequest r, CancellationToken ct)
    {
        var data = await Load(user, ct);
        var c = Find(R.Cases(data), leadId);
        var errors = R.CheckInteraction(r.Channel, R.Outbound, "SHARE_CARD", null, r.RequestId, c.FollowUp);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var card = await ShareCard(c, r.PlanCode, ct);
        var note = $"{card.PlanName} at {card.PropertyName}: {(card.MonthlyRatePerBed is { } rate ? $"${rate:N2} a month per bed" : "no published rate")}; {card.AvailabilityLabel}{(card.AvailabilityAsOf is { } asOf ? $" as of {asOf:d MMM yyyy}" : "")}.";
        await Record(user, c, r.RequestId!.Value, r.Channel!, R.Outbound, "SHARE_CARD", note.Length > R.NoteMaxLength ? note[..R.NoteMaxLength] : note, ct);
        return await CardAsync(user, c.Id, ct);
    }

    public async Task<DeskTourBoard> ToursAsync(UserRecord user, CancellationToken ct)
    {
        var cases = R.Cases(await Load(user, ct));
        var today = clock.Today;
        var tours = cases.SelectMany(c => c.Tours.Where(t => t.Status != "CANCELLED" && (t.SlotDate >= today || t.Status == "BOOKED")).Select(t => (c, t)))
            .OrderBy(x => x.t.SlotDate).ThenBy(x => x.t.Start).Select(x =>
        {
            var (c, t) = x;
            var status = LeasingTourRules.StatusOn(t.Status, t.SlotDate, today);
            return new DeskTourRow(t.Id, c.Id, c.PropertyId, c.PropertyName, c.GivenName, t.SlotDate, LeasingTourRules.DayLabel(t.SlotDate), LeasingTourRules.TimeLabel(t.Start), t.PartySize,
                t.AccessNeed, t.HostName, status, LeasingTourRules.StatusLabel(status), LeasingTourRules.CanChange(t.Status, t.SlotDate, today));
        }).ToList();
        var bookable = cases.Where(c => c.FollowUp != "NONE").Select(c => new DeskBookable(c.Id, c.PropertyId, c.PropertyName, c.GivenName)).ToList();
        return new DeskTourBoard(tours, bookable, TourNote);
    }

    public async Task<DeskTourBoard> BookTourAsync(UserRecord user, Guid leadId, DeskBookTourRequest r, CancellationToken ct)
    {
        var data = await Load(user, ct);
        var c = Find(R.Cases(data), leadId);
        if (c.FollowUp == "NONE") throw ApiException.Conflict("This person asked for no follow-up, so a tour cannot be booked for them.");
        var errors = new Dictionary<string, string[]>(LeasingDiscoveryRules.CheckParty(r.PartySize, null));
        var start = LeasingTourRules.ParseTime(r.StartTime);
        if (r.SlotDate is null || start is null) errors["slot"] = ["Choose a tour time."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var offer = await publicPages.TourSlotsAsync(c.PropertyId, ct);
        if (!offer.Slots.Any(s => s.Date == r.SlotDate && s.StartTime == r.StartTime)) throw Gone();
        var result = await publicStore.AddTourAsync(new NewTourBooking(c.PropertyKey, r.SlotDate!.Value, start!.Value, c.GivenName, c.Email, c.Phone, c.FollowUp, c.ConsentVersion ?? LeasingLeadRules.ConsentVersion,
            clock.UtcNow, r.PartySize ?? 1, null), LeasingTourRules.DailyBookingsPerEmail, ct);
        if (result.Capped) throw ApiException.RateLimited("This person has reached today's limit for tour bookings.");
        if (result.Unavailable) throw Gone();
        await store.AddHistoryAsync(new NewDeskHistory(user.Id, c.PropertyKey, c.Email, "TOUR_BOOKED", $"Tour booked for {LeasingTourRules.DayLabel(r.SlotDate.Value)}: {result.PublicId}", clock.UtcNow), ct);
        await Audit(user, "LEASING_DESK_TOUR_BOOKED", result.PublicId, new { date = r.SlotDate, time = r.StartTime }, ct);
        return await ToursAsync(user, ct);
    }

    public async Task<DeskTourBoard> ChangeTourAsync(UserRecord user, Guid bookingId, DeskTourChangeRequest r, CancellationToken ct)
    {
        var cases = R.Cases(await Load(user, ct));
        var c = cases.FirstOrDefault(x => x.Tours.Any(t => t.Id == bookingId)) ?? throw ApiException.NotFound("That booking was not found.");
        var tour = c.Tours.First(t => t.Id == bookingId);
        // The public service applies the same rules (times, moves left, the day not yet come) as when the person changes it themselves.
        if (r.Action == "CANCEL") await publicPages.CancelTourAsync(bookingId, new TourEmailRequest(c.Email), ct);
        else if (r.Action == "RESCHEDULE") await publicPages.RescheduleTourAsync(bookingId, new RescheduleTourRequest(c.Email, r.SlotDate, r.StartTime), ct);
        else throw Field("action", "Choose to move or cancel.");
        var what = r.Action == "CANCEL" ? $"Tour on {LeasingTourRules.DayLabel(tour.SlotDate)} cancelled" : $"Tour moved from {LeasingTourRules.DayLabel(tour.SlotDate)}";
        await store.AddHistoryAsync(new NewDeskHistory(user.Id, c.PropertyKey, c.Email, "TOUR_CHANGED", what, clock.UtcNow), ct);
        await Audit(user, "LEASING_DESK_TOUR_CHANGED", bookingId, new { action = r.Action }, ct);
        return await ToursAsync(user, ct);
    }

    public async Task<DeskEscalationList> EscalationsAsync(UserRecord user, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var data = await Load(user, ct);
        var cases = R.Cases(data);
        var notes = (await store.EscalationNotesAsync(user.Id, now, ct)).ToDictionary(n => n.SourceId);
        var callbacks = await store.CallbacksAsync(user.Id, now, ct);
        DeskEscalation Item(Guid id, string kind, Guid? lead, string property, string from, string topic, string? note, string choice, string? answer, DateTime at, bool answeredElsewhere)
        {
            var n = notes.GetValueOrDefault(id);
            var handled = n is not null || answeredElsewhere;
            return new DeskEscalation(id, kind, lead, property, from, topic, note, choice, answer, at, handled, n?.Reply, n?.KnowledgeGap ?? false, n?.ActorName,
                !handled && at.AddHours(R.ResponseHours) < now);
        }
        var questions = cases.SelectMany(c => c.Questions.Select(q => Item(q.Id, "QUESTION", c.Id, c.PropertyName, c.GivenName, LeasingAnswerRules.TopicLabel(q.Topic), q.Note, q.FollowUp,
            LeasingAnswerRules.Answers.FirstOrDefault(a => a.Topic == q.Topic)?.Answer, q.CreatedAtUtc, q.Status != "NEW")));
        var asked = callbacks.Select(b => Item(b.Id, "CALLBACK", null, b.PropertyName, b.Linked ? $"{b.RequesterName} (family supporter, linked to a share)" : $"{b.RequesterName} (family supporter)",
            LeasingSupportRules.Topics.GetValueOrDefault(b.Topic, b.Topic), b.Note, b.Preference, null, b.CreatedAtUtc, false));
        return new DeskEscalationList(questions.Concat(asked).OrderBy(e => e.Handled).ThenBy(e => e.CreatedAtUtc).ToList(), EscalationNote);
    }

    public async Task<DeskEscalationList> HandleAsync(UserRecord user, Guid escalationId, DeskHandleRequest r, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var reply = Trimmed(r.Reply);
        if (reply?.Length > R.NoteMaxLength) throw Field("reply", $"Keep the reply to {R.NoteMaxLength} characters.");
        var cases = R.Cases(await Load(user, ct));
        var c = cases.FirstOrDefault(x => x.Questions.Any(q => q.Id == escalationId));
        long propertyKey;
        if (c is not null)
        {
            if (reply is not null && c.Questions.First(q => q.Id == escalationId).FollowUp == "NONE") throw Field("reply", "They asked for no follow-up. Leave the reply empty to close it.");
            propertyKey = c.PropertyKey;
        }
        else propertyKey = (await store.CallbacksAsync(user.Id, now, ct)).FirstOrDefault(b => b.Id == escalationId)?.PropertyKey ?? throw ApiException.NotFound();
        if (!await store.HandleAsync(user.Id, propertyKey, escalationId, c is not null, reply, r.KnowledgeGap, now, ct)) throw ApiException.Conflict("That was already handled.");
        await Audit(user, "LEASING_DESK_HANDLED", escalationId, new { replied = reply is not null, r.KnowledgeGap }, ct);
        return await EscalationsAsync(user, ct);
    }

    public async Task<DeskActivity> ActivityAsync(UserRecord user, CancellationToken ct)
    {
        var cases = R.Cases(await Load(user, ct));
        var items = cases.SelectMany(c => c.Interactions.Where(i => i.ActorKey == user.Id)
                .Select(i => new DeskActivityItem(i.AtUtc, $"{R.Categories.GetValueOrDefault(i.Category, "Contact")} ({R.Channels.GetValueOrDefault(i.Channel, i.Channel)})", c.GivenName, c.PropertyName,
                    i.Delivery == "RECORDED_NOT_SENT" ? "Saved, not sent" : "Saved", i.Id.ToString("N")[..8].ToUpperInvariant()))
            .Concat(c.History.Where(h => h.ActorKey == user.Id).Select(h => new DeskActivityItem(h.AtUtc, Words(h), c.GivenName, c.PropertyName, "Saved", c.Id.ToString("N")[..8].ToUpperInvariant()))))
            .OrderByDescending(i => i.AtUtc).Take(30).ToList();
        return new DeskActivity(items, ActivityNote);
    }

    public async Task<DeskQualityData> QualityAsync(UserRecord user, CancellationToken ct)
    {
        var cases = R.Cases(await Load(user, ct));
        var today = clock.Today;
        var mine = cases.Where(c => c.Work?.OwnerKey == user.Id).ToList();
        return new DeskQualityData(
            R.Quality(cases, user.Id, clock.UtcNow, today).Select(q => new DeskMeasure(q.Code, q.Title, q.Value, q.Unit, q.Numerator, q.Denominator, q.Basis, q.SmallSample)).ToList(),
            mine.Count, mine.Count(c => c.Work!.NextDueOn < today), mine.Count(c => c.FirstContactUtc is null && c.FollowUp != "NONE"), R.QualityWindowDays, QualityNote);
    }

    private Task<DeskData> Load(UserRecord user, CancellationToken ct) => store.LoadAsync(user.Id, clock.UtcNow, ct);
    private static DeskCase Find(IReadOnlyList<DeskCase> cases, Guid id) => cases.FirstOrDefault(c => c.Id == id) ?? throw ApiException.NotFound("That lead was not found.");

    private DeskLeadSummary Summary(DeskCase c, UserRecord user)
    {
        var rank = R.Rank(c, clock.UtcNow, clock.Today);
        var sources = new List<string>();
        if (c.Leads.Count > 0) sources.Add("Inquiry");
        if (c.Tours.Count > 0) sources.Add("Tour");
        if (c.Questions.Count > 0) sources.Add("Question");
        if (c.Application is not null) sources.Add("Application");
        (string Code, string Label)? stage = c.Application is { } a ? R.Stage(a.Status, a.SubmittedAtUtc is not null) : null;
        return new DeskLeadSummary(c.Id, c.PropertyId, c.PropertyName, c.GivenName, c.FirstAtUtc, c.LastAtUtc, sources, c.FollowUp, Term(c.Leads.LastOrDefault(l => l.Term is not null)?.Term),
            c.Work?.OwnerName, c.Work?.OwnerKey == user.Id, c.Work?.NextCode is { } n ? R.NextSteps[n] : null, c.Work?.NextDueOn, stage?.Code, stage?.Label, c.FirstContactUtc is not null, rank?.Rank, rank?.Reason);
    }

    private DeskLeadCard Card(DeskData data, DeskCase c, UserRecord user)
    {
        var facts = new List<DeskFact> { new("First contact from them", $"{c.FirstAtUtc:d MMM yyyy}", true) };
        if (c.Application is not null) facts.Add(new("Email address", c.Application.EmailVerified ? "Verified" : "Not verified", c.Application.EmailVerified));
        if (Term(c.Leads.LastOrDefault(l => l.Term is not null)?.Term) is { } term) facts.Add(new("Move-in term", term, false));
        if (c.Leads.Sum(l => l.RepeatCount) is var repeats and > 0) facts.Add(new("Sent the form again", $"{repeats} time(s)", true));
        if (c.Tours.LastOrDefault() is { } party) facts.Add(new("Tour party", $"{party.PartySize}{(party.AccessNeed is null ? "" : $", access need: {Words(party.AccessNeed)}")}", false));
        foreach (var q in c.Questions.TakeLast(3)) facts.Add(new("Asked about", LeasingAnswerRules.TopicLabel(q.Topic) + (string.IsNullOrEmpty(q.Note) ? "" : $": {q.Note}"), false));
        var consent = c.FollowUp == "NONE" ? "They asked for no follow-up. Do not contact them."
            : $"They chose follow-up by {(c.FollowUp == "PHONE" ? "phone" : "email")}{(c.ConsentAtUtc is { } at ? $" on {at:d MMM yyyy}" : "")}{(string.IsNullOrEmpty(c.ConsentVersion) ? "" : $", consent wording {c.ConsentVersion}")}.";

        var timeline = new List<DeskTimelineItem>();
        timeline.AddRange(c.Leads.Select(l => new DeskTimelineItem(l.CreatedAtUtc, "INQUIRY", "Sent an inquiry", null, "Public site")));
        timeline.AddRange(c.Tours.Select(t => new DeskTimelineItem(t.CreatedAtUtc, "TOUR", $"Tour booked for {LeasingTourRules.DayLabel(t.SlotDate)} {LeasingTourRules.TimeLabel(t.Start)}",
            LeasingTourRules.StatusLabel(LeasingTourRules.StatusOn(t.Status, t.SlotDate, clock.Today)), "Tour times")));
        timeline.AddRange(c.Questions.Select(q => new DeskTimelineItem(q.CreatedAtUtc, "QUESTION", $"Asked about {LeasingAnswerRules.TopicLabel(q.Topic).ToLowerInvariant()}", q.Note, "Handed to a person")));
        timeline.AddRange(data.Events.Where(e => e.PropertyKey == c.PropertyKey && e.Email == c.Email).Select(e => new DeskTimelineItem(e.AtUtc, "APPLICATION", "Application: " + R.Stage(e.Status, false).Label, null, e.Source)));
        timeline.AddRange(data.ApplicationQuestions.Where(m => m.PropertyKey == c.PropertyKey && m.Email == c.Email).Select(m => new DeskTimelineItem(m.AtUtc, "QUESTION", m.Title, m.Body, "Asked in their application")));
        timeline.AddRange(c.Interactions.Select(i => new DeskTimelineItem(i.AtUtc, "CONTACT",
            $"{(i.Direction == R.Outbound ? "To them" : "From them")}: {R.Categories.GetValueOrDefault(i.Category, "Contact")} ({R.Channels.GetValueOrDefault(i.Channel, i.Channel)})",
            i.Note, $"{i.ActorName}, {(i.Delivery == "RECORDED_NOT_SENT" ? "recorded, not sent" : "recorded")}")));
        timeline.AddRange(c.History.Select(h => new DeskTimelineItem(h.AtUtc, "TEAM", Words(h), h.DueOn is { } due && h.Kind == "NEXT" ? $"Due {due:d MMM yyyy}" : null, h.ActorName)));

        return new DeskLeadCard(Summary(c, user), c.FollowUp == "EMAIL" ? c.Email : Mask(c.Email), c.Phone, facts, consent, R.AllowedChannels(c.FollowUp), c.Application?.MarketingOptIn ?? false,
            timeline.OrderByDescending(x => x.AtUtc).ToList(), c.Work?.Version ?? 0, Choices(R.Channels), Choices(R.Categories), Choices(R.NextSteps), Choices(R.Outcomes), clock.Today,
            clock.Today.AddDays(R.MaxNextStepDays), CardNote);
    }

    /// <summary>History detail as a person reads it: a tour line keeps its reference for the measures but does not show it.</summary>
    private static string Words(DeskHistory h) => h.Kind == "TOUR_BOOKED" && h.Detail.LastIndexOf(':') is var i and > 0 ? h.Detail[..i] : h.Detail;
    private static string Words(string code) => code.Replace('_', ' ').ToLowerInvariant();
    private static string? Term(string? code) => code is null ? null : string.Join(' ', code.Split('_').Select(w => w.Length > 1 ? w[..1] + w[1..].ToLowerInvariant() : w));
    private static string Mask(string email) => email.IndexOf('@') is var at and > 0 ? $"{email[0]}***{email[at..]}" : "***";
    private static List<DeskChoice> Choices(IReadOnlyDictionary<string, string> d) => d.Select(x => new DeskChoice(x.Key, x.Value)).ToList();
    private static string? Trimmed(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    private static ApiException Field(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
    private static ApiException Changed() => ApiException.Conflict("Someone changed this lead. Reload it and try again.");
    private static ApiException Gone() => ApiException.Conflict("That time is no longer open. Choose another.");
    private Task Audit(UserRecord user, string action, Guid id, object detail, CancellationToken ct) =>
        audit.WriteAsync(user.ExternalSubject, action, "LeasingDesk", id, AuditOutcome.Success, detail, ct);
}
