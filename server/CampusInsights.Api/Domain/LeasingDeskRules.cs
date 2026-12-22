namespace CampusInsights.Api.Domain;

public sealed record DeskLead(long PropertyKey, Guid PropertyId, string PropertyName, string Email, string GivenName, Guid Id, string? Phone, string FollowUp, string? Term, string ConsentVersion, DateTime ConsentAtUtc, string Source, string Status, DateTime CreatedAtUtc, DateTime? ContactedAtUtc, int RepeatCount);
public sealed record DeskTour(long PropertyKey, Guid PropertyId, string PropertyName, string Email, string GivenName, Guid Id, string? Phone, string FollowUp, string ConsentVersion, DateTime ConsentAtUtc, string Status, DateOnly SlotDate, TimeSpan Start, int PartySize, string? AccessNeed, string? HostName, DateTime CreatedAtUtc);
public sealed record DeskQuestion(long PropertyKey, Guid PropertyId, string PropertyName, string Email, string GivenName, Guid Id, string? Phone, string FollowUp, string ConsentVersion, DateTime ConsentAtUtc, string Topic, string? Note, string Status, DateTime CreatedAtUtc, DateTime? AnsweredAtUtc);
public sealed record DeskApplication(long PropertyKey, Guid PropertyId, string PropertyName, string Email, string GivenName, Guid Id, string Status, DateTime CreatedAtUtc, DateTime? SubmittedAtUtc, string? Phone, string? FollowUp, string? ConsentVersion, DateTime? ConsentAtUtc, bool EmailVerified, bool MarketingOptIn);
public sealed record DeskEvent(long PropertyKey, string Email, string Status, string Source, DateTime AtUtc);
public sealed record DeskApplicationQuestion(long PropertyKey, string Email, string Title, string Body, DateTime AtUtc);
public sealed record DeskWork(long PropertyKey, string Email, long? OwnerKey, Guid? OwnerId, string? OwnerName, string? NextCode, DateOnly? NextDueOn, int Version);
public sealed record DeskHistory(long PropertyKey, string Email, string Kind, string Detail, long ActorKey, string ActorName, DateTime AtUtc, DateOnly? DueOn, DateOnly? DoneOn);
public sealed record DeskInteraction(long PropertyKey, string Email, Guid Id, long ActorKey, string ActorName, string Channel, string Direction, string Category, string? Note, string Delivery, DateTime AtUtc);
public sealed record DeskMatchReview(long PropertyKey, string EmailA, string EmailB, string Decision);
public sealed record DeskColleague(long PropertyKey, long UserKey, Guid Id, string Name);

/// <summary>Everything a consultant's pages are worked out from, already limited to their assigned properties.</summary>
public sealed record DeskData(
    IReadOnlyList<DeskLead> Leads, IReadOnlyList<DeskTour> Tours, IReadOnlyList<DeskQuestion> Questions, IReadOnlyList<DeskApplication> Applications, IReadOnlyList<DeskEvent> Events,
    IReadOnlyList<DeskApplicationQuestion> ApplicationQuestions, IReadOnlyList<DeskWork> Work, IReadOnlyList<DeskHistory> History, IReadOnlyList<DeskInteraction> Interactions,
    IReadOnlyList<DeskMatchReview> Reviews, IReadOnlyList<DeskColleague> Colleagues);

/// <summary>One person at one property: their public leads, tours, questions and application, gathered by email address. Nothing is copied or merged.</summary>
public sealed record DeskCase(
    Guid Id, long PropertyKey, Guid PropertyId, string PropertyName, string Email, string GivenName, DateTime FirstAtUtc, DateTime LastAtUtc, string FollowUp, string? Phone, string? ConsentVersion,
    DateTime? ConsentAtUtc, IReadOnlyList<DeskLead> Leads, IReadOnlyList<DeskTour> Tours, IReadOnlyList<DeskQuestion> Questions, DeskApplication? Application,
    IReadOnlyList<DeskInteraction> Interactions, IReadOnlyList<DeskHistory> History, DeskWork? Work)
{
    /// <summary>When a person first replied: the earliest of a lead marked contacted and an outbound contact recorded here.</summary>
    public DateTime? FirstContactUtc => Leads.Where(l => l.ContactedAtUtc is not null).Select(l => l.ContactedAtUtc!.Value)
        .Concat(Interactions.Where(i => i.Direction == LeasingDeskRules.Outbound).Select(i => i.AtUtc)).Select(d => (DateTime?)d).Min();
}

public sealed record DeskRank(int Rank, string Code, string Reason);
public sealed record DeskQuality(string Code, string Title, int Numerator, int Denominator, decimal? Value, string Unit, string Basis, bool SmallSample);

/// <summary>
/// LSG13 rules for the leasing consultant's pages (pure, tested): how records become one lead per person and property, why a lead is in the follow-up queue, which contact a person's follow-up
/// choice allows, which other leads might be the same person, and the consultant's own service measures. Nothing is sent anywhere and nothing is ranked between people.
/// <b>All limits are untuned</b> (docs/kpi-fixtures.md section 71).
/// </summary>
public static class LeasingDeskRules
{
    public const string Inbound = "IN", Outbound = "OUT";
    public const int ResponseHours = 24;
    /// <summary>A booked tour this many days away, today included, puts the lead near the top of the queue.</summary>
    public const int TourSoonDays = 2;
    public const int ApplicationQuietDays = 7;
    public const int MaxNextStepDays = 60;
    public const int NoteMaxLength = 300;
    public const int QualityWindowDays = 30;
    public const int SmallSample = 5;

    public static readonly IReadOnlyDictionary<string, string> NextSteps = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["TOUR_FOLLOWUP"] = "Follow up after the tour", ["PRICING_QUESTION"] = "Answer a pricing question", ["GUARANTOR_INVITE"] = "Explain the guarantor invitation",
        ["APPLICATION_REMINDER"] = "Remind about the application", ["CALL_BACK"] = "Get back to them",
    };
    public static readonly IReadOnlyDictionary<string, string> Outcomes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["DONE"] = "Done", ["NO_ANSWER"] = "No answer", ["NOT_INTERESTED"] = "No longer interested", ["TOUR_BOOKED"] = "Booked a tour",
    };
    public static readonly IReadOnlyDictionary<string, string> Channels = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["CALL"] = "Phone call", ["EMAIL"] = "Email", ["SMS"] = "Text message", ["APP"] = "In the app",
    };
    public static readonly IReadOnlyDictionary<string, string> Categories = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["INQUIRY_REPLY"] = "Reply to an inquiry", ["TOUR_FOLLOWUP"] = "Tour follow-up", ["PRICING_QUESTION"] = "Pricing question", ["APPLICATION_REMINDER"] = "Application reminder",
        ["SHARE_CARD"] = "Option summary", ["OTHER"] = "Other",
    };
    public static readonly IReadOnlyDictionary<string, string> OwnerReasons = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["TAKING_ON"] = "Taking it on", ["COVERING"] = "Covering for a colleague", ["WORKLOAD"] = "Sharing the workload", ["PROSPECT_ASKED"] = "The person asked", ["RELEASED"] = "Back to the team",
    };

    public static IReadOnlyList<DeskCase> Cases(DeskData data)
    {
        var keys = data.Leads.Select(l => (l.PropertyKey, l.Email)).Concat(data.Tours.Select(t => (t.PropertyKey, t.Email)))
            .Concat(data.Questions.Select(q => (q.PropertyKey, q.Email))).Concat(data.Applications.Select(a => (a.PropertyKey, a.Email))).Distinct().ToList();
        var leads = data.Leads.ToLookup(x => (x.PropertyKey, x.Email));
        var tours = data.Tours.ToLookup(x => (x.PropertyKey, x.Email));
        var questions = data.Questions.ToLookup(x => (x.PropertyKey, x.Email));
        var apps = data.Applications.ToLookup(x => (x.PropertyKey, x.Email));
        var interactions = data.Interactions.ToLookup(x => (x.PropertyKey, x.Email));
        var history = data.History.ToLookup(x => (x.PropertyKey, x.Email));
        var work = data.Work.ToDictionary(x => (x.PropertyKey, x.Email));
        return keys.Select(k =>
        {
            var l = leads[k].OrderBy(x => x.CreatedAtUtc).ToList();
            var t = tours[k].OrderBy(x => x.CreatedAtUtc).ToList();
            var q = questions[k].OrderBy(x => x.CreatedAtUtc).ToList();
            var a = apps[k].OrderBy(x => x.CreatedAtUtc).ToList();
            var records = l.Select(x => (x.Id, At: x.CreatedAtUtc, x.PropertyId, x.PropertyName, x.GivenName))
                .Concat(t.Select(x => (x.Id, At: x.CreatedAtUtc, x.PropertyId, x.PropertyName, x.GivenName)))
                .Concat(q.Select(x => (x.Id, At: x.CreatedAtUtc, x.PropertyId, x.PropertyName, x.GivenName)))
                .Concat(a.Select(x => (x.Id, At: x.CreatedAtUtc, x.PropertyId, x.PropertyName, x.GivenName)))
                .OrderBy(x => x.At).ThenBy(x => x.Id).ToList();
            var first = records[0];
            // The latest consent the person gave decides how they may be contacted.
            var choices = l.Select(x => (At: x.ConsentAtUtc, x.FollowUp, x.Phone, x.ConsentVersion))
                .Concat(t.Select(x => (At: x.ConsentAtUtc, x.FollowUp, x.Phone, x.ConsentVersion)))
                .Concat(q.Select(x => (At: x.ConsentAtUtc, x.FollowUp, x.Phone, x.ConsentVersion)))
                .Concat(a.Where(x => x.FollowUp is not null).Select(x => (At: x.ConsentAtUtc ?? x.CreatedAtUtc, FollowUp: x.FollowUp!, x.Phone, ConsentVersion: x.ConsentVersion ?? "")))
                .OrderByDescending(x => x.At).ToList();
            var choice = choices.Count > 0 ? choices[0] : default;
            var chats = interactions[k].OrderBy(x => x.AtUtc).ToList();
            var last = records[^1].At;
            if (chats.Count > 0 && chats[^1].AtUtc > last) last = chats[^1].AtUtc;
            return new DeskCase(first.Id, k.PropertyKey, first.PropertyId, first.PropertyName, k.Email, records[^1].GivenName, first.At, last, choice.FollowUp ?? "NONE",
                choice.FollowUp == "PHONE" ? choice.Phone : null, choice.ConsentVersion, choices.Count > 0 ? choice.At : null, l, t, q, a.LastOrDefault(), chats,
                history[k].OrderBy(x => x.AtUtc).ToList(), work.GetValueOrDefault(k));
        }).OrderByDescending(c => c.LastAtUtc).ThenBy(c => c.Id).ToList();
    }

    /// <summary>The ways a person may be contacted, from their follow-up choice. None means no outbound contact at all.</summary>
    public static IReadOnlyList<string> AllowedChannels(string followUp) => followUp switch { "EMAIL" => ["EMAIL", "APP"], "PHONE" => ["CALL", "SMS"], _ => [] };

    /// <summary>Why a lead needs a person now, first rule that fits; null when it does not. A person who asked for no follow-up is never queued.</summary>
    public static DeskRank? Rank(DeskCase c, DateTime nowUtc, DateOnly today)
    {
        if (c.FollowUp == "NONE") return null;
        var contacted = c.FirstContactUtc is not null;
        if (!contacted && c.FirstAtUtc.AddHours(ResponseHours) < nowUtc) return new(1, "OVERDUE_RESPONSE", $"No reply yet, over the {ResponseHours}-hour response time.");
        if (c.Tours.Any(t => t.Status == "BOOKED" && t.SlotDate >= today && t.SlotDate <= today.AddDays(TourSoonDays))) return new(2, "TOUR_SOON", "A tour is in the next two days.");
        if (c.Tours.Any(t => t.Status == "BOOKED" && t.SlotDate < today)) return new(3, "TOUR_PASSED", "A tour day has passed with no outcome recorded.");
        if (c.Work?.NextDueOn is { } due && due <= today) return new(4, "NEXT_STEP_DUE", due < today ? "The next step is overdue." : "The next step is due today.");
        if (c.Application is { SubmittedAtUtc: null, Status: "HANDED_OFF" or "IN_REVIEW" } a && a.CreatedAtUtc.AddDays(ApplicationQuietDays) < nowUtc && c.LastAtUtc.AddDays(ApplicationQuietDays) < nowUtc)
            return new(5, "APPLICATION_WAITING", $"An application has not been sent and nothing has happened for {ApplicationQuietDays} days.");
        if (!contacted) return new(6, "NEW", "New and not yet replied to.");
        return null;
    }

    /// <summary>Another lead at the same property that may be the same person: the same phone number, or the same given name, under a different email address. A person decides; nothing is merged.</summary>
    public static IReadOnlyList<(DeskCase Other, string Why)> PossibleMatches(DeskCase c, IReadOnlyList<DeskCase> all) => all
        .Where(o => o.PropertyKey == c.PropertyKey && o.Email != c.Email)
        .Select(o => (Other: o, Why: c.Phone is not null && o.Phone == c.Phone ? "The same phone number." : string.Equals(o.GivenName.Trim(), c.GivenName.Trim(), StringComparison.OrdinalIgnoreCase) ? "The same given name." : null))
        .Where(x => x.Why is not null).Select(x => (x.Other, x.Why!)).ToList();

    public static (string A, string B) Pair(string x, string y) => string.CompareOrdinal(x, y) < 0 ? (x, y) : (y, x);

    public static IReadOnlyDictionary<string, string[]> CheckInteraction(string? channel, string? direction, string? category, string? note, Guid? requestId, string followUp)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (channel is null || !Channels.ContainsKey(channel)) errors["channel"] = ["Choose how you were in contact."];
        else if (direction == Outbound && !AllowedChannels(followUp).Contains(channel))
            errors["channel"] = [followUp == "NONE" ? "This person asked for no follow-up, so no outbound contact can be recorded." : "Their follow-up choice does not allow that way of contacting them."];
        if (direction is not (Inbound or Outbound)) errors["direction"] = ["Choose who contacted whom."];
        if (category is null || !Categories.ContainsKey(category)) errors["category"] = ["Choose what it was about."];
        if (note?.Trim().Length > NoteMaxLength) errors["note"] = [$"Keep the note to {NoteMaxLength} characters."];
        if (requestId is null || requestId == Guid.Empty) errors["requestId"] = ["The request has no reference. Reload the page and try again."];
        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> CheckNextStep(string? code, DateOnly? dueOn, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (code is null || !NextSteps.ContainsKey(code)) errors["code"] = ["Choose the next step."];
        if (dueOn is null || dueOn < today || dueOn > today.AddDays(MaxNextStepDays)) errors["dueOn"] = [$"Choose a date from today to {MaxNextStepDays} days ahead."];
        return errors;
    }

    /// <summary>The application stage a consultant may see: where it is, never a screening detail or the reason for a decision.</summary>
    public static (string Code, string Label) Stage(string eventOrHandoffStatus, bool submitted) => eventOrHandoffStatus switch
    {
        "APPROVED" or "DECLINED" => ("DECISION_RECORDED", "A decision is recorded in the application system"),
        "ACTION_REQUIRED" => ("ACTION_REQUIRED", "Waiting on something from the applicant"),
        "AWAITING_THIRD_PARTY" => ("IN_REVIEW", "Waiting on another service"),
        "LEASE_PREPARATION" => ("LEASE_PREPARATION", "The lease is being prepared"),
        "LEASE_EXECUTED" or "LEASE_SIGNED" => ("LEASE_SIGNED", "The lease is signed"),
        "WITHDRAWN" => ("WITHDRAWN", "Withdrawn"),
        "SUBMITTED" or "IN_REVIEW" => ("SUBMITTED", "Sent"),
        _ => submitted ? ("SUBMITTED", "Sent") : ("STARTED", "Started, not sent"),
    };

    /// <summary>
    /// One consultant's own service measures over the last <see cref="QualityWindowDays"/> days, each a ratio of counts with its volume. A ratio with nothing to divide by has no value. For coaching,
    /// not for comparing people: there is no ranking and no other consultant's figure.
    /// </summary>
    public static IReadOnlyList<DeskQuality> Quality(IReadOnlyList<DeskCase> cases, long userKey, DateTime nowUtc, DateOnly today)
    {
        var since = nowUtc.AddDays(-QualityWindowDays);
        var replied = cases.Where(c => c.FirstAtUtc >= since && c.Interactions.Any(i => i.ActorKey == userKey && i.Direction == Outbound && i.AtUtc == c.FirstContactUtc)).ToList();
        var inTime = replied.Count(c => c.FirstContactUtc!.Value <= c.FirstAtUtc.AddHours(ResponseHours));
        var done = cases.SelectMany(c => c.History).Where(h => h.Kind == "DONE" && h.ActorKey == userKey && h.AtUtc >= since && h.DueOn is not null && h.DoneOn is not null).ToList();
        var overdueOpen = cases.Count(c => c.Work is { OwnerKey: var o, NextDueOn: { } due } && o == userKey && due < today);
        var onTime = done.Count(h => h.DoneOn <= h.DueOn);
        var booked = cases.SelectMany(c => c.Tours.Where(t => c.History.Any(h => h.Kind == "TOUR_BOOKED" && h.ActorKey == userKey && h.Detail.EndsWith(t.Id.ToString(), StringComparison.Ordinal)))).ToList();
        var happened = booked.Where(t => t.Status is "ATTENDED" or "NO_SHOW").ToList();
        return
        [
            Ratio("REPLY_IN_TIME", "First replies within the response time", inTime, replied.Count, $"Leads that first arrived in the last {QualityWindowDays} days and that you replied to first."),
            Ratio("STEPS_ON_TIME", "Next steps finished by their date", onTime, done.Count + overdueOpen, "Steps you finished, plus those you own that are overdue now."),
            Ratio("TOURS_ATTENDED", "Tours you booked that took place", happened.Count(t => t.Status == "ATTENDED"), happened.Count, "Only tours with a recorded outcome."),
        ];
    }

    private static DeskQuality Ratio(string code, string title, int num, int den, string basis) =>
        new(code, title, num, den, den == 0 ? null : Math.Round(100m * num / den, 1, MidpointRounding.AwayFromZero), "PERCENT", basis, den < SmallSample);
}
