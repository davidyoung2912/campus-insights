using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Endpoints;

namespace CampusInsights.Api.Services;

public interface IDutyHandoffService
{
    Task<HandoffOptionsData> OptionsAsync(UserRecord user, CancellationToken ct);
    Task SendAsync(UserRecord user, string sourceApp, DutyHandoffRequest request, CancellationToken ct);
    Task RespondAsync(UserRecord user, Guid handoffId, string action, string? reason, CancellationToken ct);
}

/// <summary>Cross-app hand-off (collaboration C1f, RSP-08).</summary>
public sealed class DutyHandoffService(IDutyHandoffStore store, IAuditLog audit, IClock clock) : IDutyHandoffService
{
    public async Task<HandoffOptionsData> OptionsAsync(UserRecord user, CancellationToken ct)
        => new(await store.PropertiesAsync(user.Id, clock.UtcNow, ct), ResponsibilityRules.Duties.Select(d => new HandoffDutyData(d.Code, d.Label)).ToList());

    public async Task SendAsync(UserRecord user, string sourceApp, DutyHandoffRequest request, CancellationToken ct)
    {
        if (!ResponsibilityRules.IsDuty(request.DutyCode)) throw Field("dutyCode", "Choose a team from the list.");
        var text = DutyHandoffRules.Text(request.Text) ?? throw Field("text", $"Write {DutyHandoffRules.MinText} to {DutyHandoffRules.MaxText} characters.");
        var (result, id) = await store.SendAsync(user.Id, clock.UtcNow, sourceApp, request.PropertyId, request.DutyCode!, text, ct);
        if (result == HandoffSend.NoProperty) throw Field("propertyId", "Choose one of your properties.");
        if (result == HandoffSend.NoOne) throw ApiException.Conflict("Nobody is named for that at this property. Ask a regional manager to name someone.");
        await audit.WriteAsync(user.ExternalSubject, "HANDOFF_SENT", "HANDOFF", id, AuditOutcome.Success, new { request.DutyCode, sourceApp }, ct);
    }

    public async Task RespondAsync(UserRecord user, Guid handoffId, string action, string? reason, CancellationToken ct)
    {
        var reply = action == DutyHandoffRules.Return
            ? ResponsibilityRules.Reason(reason) ?? throw Field("reason", $"Say why, in {ResponsibilityRules.MinReasonLength} to {ResponsibilityRules.MaxReasonLength} characters.")
            : null;
        var step = await store.RespondAsync(user.Id, clock.UtcNow, handoffId, action, reply, ct);
        if (step == HandoffStep.NotFound) throw ApiException.NotFound();
        if (step == HandoffStep.NotOpen) throw ApiException.Conflict("That step is no longer open for this item.");
        await audit.WriteAsync(user.ExternalSubject, "HANDOFF_" + action, "HANDOFF", handoffId, AuditOutcome.Success, null, ct);
    }

    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });
}
