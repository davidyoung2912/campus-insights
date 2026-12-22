using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IAskService
{
    Task<ResidentAsksData> MineAsync(UserRecord user, CancellationToken ct);
    Task<ResidentAsksData> AskAsync(UserRecord user, CreateAskRequest request, CancellationToken ct);
    Task EnquireAsync(UserRecord user, CreateGroupEnquiryRequest request, CancellationToken ct);
    Task RecordOnJobAsync(UserRecord user, Guid? relationshipId, Guid jobId, CreateCrewUnitRecordRequest request, CancellationToken ct);
    Task<IReadOnlyList<LateOpeningData>> LateOpeningsAsync(UserRecord user, CancellationToken ct);
    Task<IReadOnlyList<ListingFeeData>> ListingFeesAsync(Guid propertyId, CancellationToken ct);
}

/// <summary>What residents and prospects put to the office. Audited with codes only, never the note or the organisation's name.</summary>
public sealed class AskService(IAskStore store, ILeasingPublicService listings, ICrewJobService jobs, IClock clock, IAuditLog audit) : IAskService
{
    public async Task<ResidentAsksData> MineAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await store.MineAsync(user.Id, ct);
        return new ResidentAsksData(
            AskCatalog.Resident.Select(k => new AskKindData(k.Code, k.Label, k.Choices.Select(c => new AskChoiceData(c, ReviewCatalog.Words(c))).ToList())).ToList(),
            rows.Where(r => AskCatalog.Find(r.KindCode) is not null).Select(r => new AskData(AskCatalog.Find(r.KindCode)!.Label,
                r.ChoiceCode is null ? null : ReviewCatalog.Words(r.ChoiceCode), r.Note, r.StatusCode == ReviewStatus.Done ? "Handled" : "Waiting", r.RequestedDate)).ToList());
    }

    public async Task<ResidentAsksData> AskAsync(UserRecord user, CreateAskRequest request, CancellationToken ct)
    {
        var kind = AskCatalog.Find(request.Kind) ?? throw Bad("kind", "Pick what you want to ask.");
        if (kind.Choices.Length > 0 && !kind.Choices.Contains(request.Choice)) throw Bad("choice", "Pick one.");
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note?.Length > 300) throw Bad("note", "Keep it to 300 characters.");
        var me = await store.ResidentAsync(user.Id, ct) ?? throw ApiException.NotFound();
        var choice = kind.Choices.Length > 0 ? request.Choice : null;
        var title = choice is null ? $"{kind.Label}: {me.LeaseCode}" : $"{kind.Label}: {me.LeaseCode}, {ReviewCatalog.Words(choice)}";
        if (!await store.AddAsync(new NewAsk(kind.ReviewCode, kind.Code, me.PropertyKey, null, me.LeaseCode, title, null, null, choice, note, user.Id, clock.Today, clock.UtcNow), ct))
            throw ApiException.Conflict("You have already asked this and it is waiting.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_ASK", "LIVING", null, AuditOutcome.Success, new { kind = kind.Code }, ct);
        return await MineAsync(user, ct);
    }

    public async Task EnquireAsync(UserRecord user, CreateGroupEnquiryRequest request, CancellationToken ct)
    {
        var organisation = request.Organisation?.Trim();
        if (string.IsNullOrEmpty(organisation) || organisation.Length > 100) throw Bad("organisation", "Say who is asking, in up to 100 characters.");
        if (request.Beds is < 1 or > 500) throw Bad("beds", "Use 1 to 500 beds.");
        if (request.ArrivalDate <= clock.Today) throw Bad("arrivalDate", "Pick a date after today.");
        // Only a property with a public listing can be asked about.
        await listings.DetailAsync(request.PropertyId, ct);
        if (!await store.AddAsync(new NewAsk("shortstays", "STAY_ENQUIRY", null, request.PropertyId, null, organisation, request.Beds, request.ArrivalDate, null, null, user.Id, clock.Today, clock.UtcNow), ct))
            throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "LEASING_GROUP_ENQUIRY", "Property", request.PropertyId, AuditOutcome.Success, new { beds = request.Beds }, ct);
    }

    public async Task RecordOnJobAsync(UserRecord user, Guid? relationshipId, Guid jobId, CreateCrewUnitRecordRequest request, CancellationToken ct)
    {
        var (review, label, verb) = request.Kind switch
        {
            "TREATMENT" => ("condition", "Treatment", "treated"),
            "FURNITURE_ORDER" => ("condition", "Replacement", "needs replacing"),
            "PART_USED" => ("supplychain", "Part used", "used"),
            "DOOR_REPAIR" => ("access", "Door repair", "repaired"),
            _ => throw Bad("kind", "Pick what happened.")
        };
        var note = request.Note?.Trim();
        if (string.IsNullOrEmpty(note) || note.Length > 200) throw Bad("note", $"Say what was {verb}, in up to 200 characters.");
        // The crew queue holds only the jobs this person may see; a job outside it does not exist to them.
        var job = (await jobs.JobsAsync(user, relationshipId, ct)).Jobs.FirstOrDefault(j => j.Id == jobId) ?? throw ApiException.NotFound();
        if (job.State != "ACCEPTED") throw ApiException.Conflict("Accept the job before recording on it.");
        var place = await store.JobAsync(jobId, ct) ?? throw ApiException.NotFound();
        if (place.UnitCode is null) throw ApiException.Conflict("This job is not for a unit.");
        if (!await store.AddAsync(new NewAsk(review, request.Kind!, place.PropertyKey, null, place.UnitCode, $"{label}: {place.UnitCode}, {job.WorkOrderCode}", null, null, null, note, user.Id, clock.Today, clock.UtcNow), ct))
            throw ApiException.Conflict("That is already recorded for this unit and waiting.");
        await audit.WriteAsync(user.ExternalSubject, "CREW_UNIT_RECORD", "CrewJob", jobId, AuditOutcome.Success, new { kind = request.Kind }, ct);
    }

    public async Task<IReadOnlyList<LateOpeningData>> LateOpeningsAsync(UserRecord user, CancellationToken ct) =>
        (await store.LateOpeningsAsync(user.Id, clock.UtcNow, clock.Today, ct)).Select(o => new LateOpeningData(o.PropertyName, o.PlannedOpenDate, o.UnitsLate, o.SignedBeds)).ToList();

    public async Task<IReadOnlyList<ListingFeeData>> ListingFeesAsync(Guid propertyId, CancellationToken ct)
    {
        // Only a property with a public listing answers.
        await listings.DetailAsync(propertyId, ct);
        return (await store.MandatoryFeesAsync(propertyId, clock.Today, ct)).Select(f => new ListingFeeData(ReviewCatalog.Words(f.FeeTypeCode), f.MonthlyAmount)).ToList();
    }

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });
}
