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
}

/// <summary>
/// LSG1. Public, anonymous property content and lead capture for Campus Leasing. It holds no rent, no availability and no revenue assumption (those are LSG2, with an "as of"), and a floor plan is a
/// shape only. A prospect is not a resident: a lead is an expressed interest with the consent the person gave, nothing more. The audit record names the lead's public id and the property, never the
/// email, phone or name.
/// </summary>
public sealed class LeasingPublicService(ILeasingPublicStore store, LeadChallenge challenge, IAuditLog audit, IClock clock) : ILeasingPublicService
{
    private const string Note = "Floor plans and words only. Availability and prices are not shown yet, so nothing here promises a bed, a price or a lease term. A person confirms everything before you apply.";
    private const string AvailabilityNote = "Availability and pricing are not shown yet. Leave your details and a person will confirm what is open and what it costs. Nothing here is an offer.";

    public async Task<LeasingPublicList> ListAsync(CancellationToken ct)
    {
        var (props, amenities, plans) = await store.ListAsync(null, ct);
        var list = props.Select(p => new PublicPropertySummary(p.PublicId, p.Name, p.CampusName, p.UniversityName, p.MarketName, Words(p.PropertyType), p.Headline, p.WalkNote, p.OpenedDate?.Year,
            Amenity(amenities, p.PropertyKey), plans.Where(x => x.PropertyKey == p.PropertyKey).Select(x => x.Bedrooms).Distinct().Order().ToList())).ToList();
        var choices = LeasingContent.Amenities.Select(a => new LeasingAmenityData(a.Key, a.Value)).ToList();
        return new LeasingPublicList(list, choices, Terms(), Note);
    }

    public async Task<LeasingPropertyDetail> DetailAsync(Guid propertyId, CancellationToken ct)
    {
        var (props, amenities, plans) = await store.ListAsync(propertyId, ct);
        var p = props.SingleOrDefault() ?? throw ApiException.NotFound("That property was not found.");
        return new LeasingPropertyDetail(p.PublicId, p.Name, p.CampusName, p.UniversityName, p.MarketName, Words(p.PropertyType), p.Headline, p.Summary, p.WalkNote, p.OpenedDate?.Year, Amenity(amenities, p.PropertyKey),
            plans.Where(x => x.PropertyKey == p.PropertyKey).Select(x => new LeasingFloorPlanData(x.Code, x.Name, x.Bedrooms, x.Bathrooms, x.Beds)).ToList(), AvailabilityNote);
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
        var result = await store.AddLeadAsync(new NewLeasingLead(property.Key, r.GivenName!.Trim(), email, phone, r.FollowUp!, r.MoveInTerm, LeasingLeadRules.ConsentVersion, clock.UtcNow),
            LeasingLeadRules.DuplicateWindowDays, LeasingLeadRules.DailyLeadsPerEmail, ct);
        if (result.Capped) throw ApiException.RateLimited("This email address has reached today's limit for interest forms. Try again tomorrow, or ask a person.");
        await audit.WriteAsync("anonymous", result.Duplicate ? "LEASING_LEAD_REPEATED" : "LEASING_LEAD_CREATED", "LeasingLead", result.PublicId, AuditOutcome.Success, new { property = r.PropertyId, followUp = r.FollowUp }, ct);
        var how = r.FollowUp switch { "EMAIL" => "by email", "PHONE" => "by phone", _ => "only if you ask" };
        var message = $"Thank you. We have your interest in {property.Name}. A person may follow up {how}. This is a demonstration, so nothing was sent.";
        return new LeasingLeadReceipt(result.PublicId, property.Name, LeasingLeadRules.Mask(email), r.FollowUp!, message);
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
