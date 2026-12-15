using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public interface ILeasingFunnelService
{
    Task<ProspectFunnelData> ScopeAsync(UserRecord user, CancellationToken ct);
    Task<LeasingFunnelWorkData> WorkAsync(UserRecord user, CancellationToken ct);
    Task<LeasingFunnelWorkData> MarkContactedAsync(UserRecord user, Guid leadId, CancellationToken ct);
    Task<LeasingFunnelWorkData> RecordOutcomeAsync(UserRecord user, Guid bookingId, RecordTourOutcomeRequest request, CancellationToken ct);
    Task<LeasingFunnelWorkData> MarkQuestionAnsweredAsync(UserRecord user, Guid questionId, CancellationToken ct);
}

/// <summary>
/// LSG6. The funnel from a prospect's first interest to an application hand-off, as the property team sees it (<see cref="LeasingFunnel"/>), and the two things a person records for it: that a new lead
/// was contacted and what happened at a tour. Reads only the properties in the person's scope (applied in SQL), shows no email address or number, and never infers an outcome from the clock.
/// Every write is audited with codes and public ids only.
/// </summary>
public sealed class LeasingFunnelService(ILeasingFunnelStore store, IAuditLog audit, IClock clock) : ILeasingFunnelService
{
    private const string Note = "These describe what was recorded in Campus Leasing, not why it happened, and none is a target. The application system is simulated, so application figures follow the demonstration's own hand-offs.";
    private const string WorkNote = "Mark a lead contacted and a question answered when a person has replied, and record each tour after its day. Nothing is guessed from the clock: a tour with no outcome stays here until someone records it.";

    public async Task<ProspectFunnelData> ScopeAsync(UserRecord user, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var since = now.AddDays(-LeasingFunnelParameters.WindowDays);
        var today = clock.Today;
        var rows = await store.FactsAsync(user.Id, now, since, today, ct);
        var listings = rows.Listings.Select(l => new FunnelListingFact(l.PropertyId, l.PropertyCode, l.PropertyName,
            LeasingAvailabilityRules.Confidence(l.SnapshotDate is null ? null : DateOnly.FromDateTime(l.SnapshotDate.Value), today) == LeasingAvailabilityRules.Recent)).ToList();
        var overall = Card(null, "All properties in view", rows.Leads, rows.Tours, listings, rows.Questions, now);
        var ids = rows.Leads.Select(l => (l.PropertyId, l.PropertyCode, l.PropertyName)).Concat(rows.Questions.Select(q => (q.PropertyId, q.PropertyCode, q.PropertyName))).Concat(rows.Tours.Select(t => (t.PropertyId, t.PropertyCode, t.PropertyName)))
            .Concat(listings.Select(l => (l.PropertyId, l.PropertyCode, l.PropertyName))).Distinct().OrderBy(p => p.PropertyCode, StringComparer.Ordinal).ToList();
        var properties = ids.Select(p => Card(p.PropertyId, p.PropertyName, rows.Leads.Where(l => l.PropertyId == p.PropertyId).ToList(),
            rows.Tours.Where(t => t.PropertyId == p.PropertyId).ToList(), listings.Where(l => l.PropertyId == p.PropertyId).ToList(), rows.Questions.Where(q => q.PropertyId == p.PropertyId).ToList(), now)).ToList();
        return new ProspectFunnelData(DateOnly.FromDateTime(since), today, LeasingFunnelParameters.WindowDays, LeasingFunnelParameters.ResponseHours, overall, properties, Note);
    }

    public async Task<LeasingFunnelWorkData> WorkAsync(UserRecord user, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var rows = await store.WorkAsync(user.Id, now, clock.Today, LeasingFunnelRules.QueueLimit, ct);
        return new LeasingFunnelWorkData(
            rows.Leads.Select(l => new FunnelLeadWorkData(l.LeadId, l.PropertyId, l.PropertyName, l.GivenName, l.CreatedAtUtc, l.FollowUpCode,
                LeasingFunnelRules.Overdue(l.CreatedAtUtc, now, LeasingFunnelParameters.ResponseHours))).ToList(),
            rows.Tours.Select(t => new FunnelTourWorkData(t.BookingId, t.PropertyId, t.PropertyName, t.GivenName, DateOnly.FromDateTime(t.SlotDate), LeasingTourRules.TimeLabel(t.SlotTime))).ToList(),
            rows.Questions.Select(q => new FunnelQuestionWorkData(q.QuestionId, q.PropertyId, q.PropertyName, q.GivenName, q.TopicCode, LeasingAnswerRules.TopicLabel(q.TopicCode), q.NoteText, q.CreatedAtUtc, q.FollowUpCode,
                LeasingFunnelRules.Overdue(q.CreatedAtUtc, now, LeasingFunnelParameters.ResponseHours))).ToList(),
            rows.LeadsWaiting, rows.ToursWaiting, rows.QuestionsWaiting, WorkNote);
    }

    public async Task<LeasingFunnelWorkData> MarkContactedAsync(UserRecord user, Guid leadId, CancellationToken ct)
    {
        switch (await store.MarkContactedAsync(user.Id, leadId, clock.UtcNow, ct))
        {
            case FunnelChange.NotFound: throw ApiException.NotFound();
            case FunnelChange.WrongState: throw ApiException.Conflict("That lead is already marked contacted.");
        }
        await audit.WriteAsync(user.ExternalSubject, "LEASING_LEAD_CONTACTED", "LeasingLead", leadId, AuditOutcome.Success, new { status = "CONTACTED" }, ct);
        return await WorkAsync(user, ct);
    }

    public async Task<LeasingFunnelWorkData> MarkQuestionAnsweredAsync(UserRecord user, Guid questionId, CancellationToken ct)
    {
        switch (await store.MarkQuestionAnsweredAsync(user.Id, questionId, clock.UtcNow, ct))
        {
            case FunnelChange.NotFound: throw ApiException.NotFound();
            case FunnelChange.WrongState: throw ApiException.Conflict("That question is already marked answered.");
        }
        await audit.WriteAsync(user.ExternalSubject, "LEASING_QUESTION_ANSWERED", "LeasingQuestion", questionId, AuditOutcome.Success, new { status = "ANSWERED" }, ct);
        return await WorkAsync(user, ct);
    }

    public async Task<LeasingFunnelWorkData> RecordOutcomeAsync(UserRecord user, Guid bookingId, RecordTourOutcomeRequest request, CancellationToken ct)
    {
        if (!LeasingFunnelRules.IsOutcome(request.Outcome))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["outcome"] = ["Choose attended or no-show."] });
        switch (await store.RecordOutcomeAsync(user.Id, bookingId, request.Outcome!, clock.UtcNow, clock.Today, ct))
        {
            case FunnelChange.NotFound: throw ApiException.NotFound();
            case FunnelChange.WrongState: throw ApiException.Conflict("That tour is not waiting for an outcome. Its day may not have come, or it was already recorded.");
        }
        await audit.WriteAsync(user.ExternalSubject, "LEASING_TOUR_OUTCOME", "LeasingTourBooking", bookingId, AuditOutcome.Success, new { outcome = request.Outcome }, ct);
        return await WorkAsync(user, ct);
    }

    private static FunnelScorecardData Card(Guid? id, string name, IReadOnlyCollection<FunnelLeadFact> leads, IReadOnlyCollection<FunnelTourFact> tours, IReadOnlyCollection<FunnelListingFact> listings, IReadOnlyCollection<FunnelQuestionFact> questions, DateTime now) =>
        new(id, name, leads.Count, LeasingFunnel.IsSmallSample(leads.Count),
            LeasingFunnel.All(leads, tours, listings, questions, now).Select(m => new FunnelMeasureData(m.Code, m.Title, m.Unit, m.Value, m.Numerator, m.Denominator, m.Status, m.Basis)).ToList());
}
