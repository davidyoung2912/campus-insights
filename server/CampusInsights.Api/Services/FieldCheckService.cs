using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>Field checks, read only.</summary>
public interface IFieldCheckReader
{
    Task<FieldChecksData> ListAsync(UserRecord user, IReadOnlySet<string> permissions, Guid? propertyId, CancellationToken ct);
}

public interface IFieldCheckService : IFieldCheckReader
{
    Task<FieldChecksData> RecordAsync(UserRecord user, IReadOnlySet<string> permissions, FieldCheckRequest request, CancellationToken ct);
}

/// <summary>Field mode for staff (V5e): the checks of the properties a person may see, and recording one. Online only; nothing is kept on the device.</summary>
public sealed class FieldCheckService(IFieldCheckStore store, IAuditLog audit, IClock clock) : IFieldCheckService
{
    /// <summary>The most checks the page lists.</summary>
    public const int MaxRecent = 40;

    public async Task<FieldChecksData> ListAsync(UserRecord user, IReadOnlySet<string> permissions, Guid? propertyId, CancellationToken ct)
    {
        var units = propertyId is { } p ? await store.UnitsAsync(user.Id, clock.UtcNow, p, ct) : [];
        var recent = await store.RecentAsync(user.Id, clock.UtcNow, clock.Today, propertyId, MaxRecent, ct);
        return new FieldChecksData(Kinds(FieldCheckRules.Kinds), units, Describe(recent), permissions.Contains(Auth.PermissionCodes.ActionsWrite));
    }

    public async Task<FieldChecksData> RecordAsync(UserRecord user, IReadOnlySet<string> permissions, FieldCheckRequest request, CancellationToken ct)
    {
        var answers = (request.Items ?? []).Select(a => (a.ItemCode, a.ConditionCode)).ToList();
        var errors = FieldCheckRules.Problems(request.Kind, answers);
        if (request.PropertyId is null) errors["propertyId"] = ["Choose a property."];
        if (string.IsNullOrWhiteSpace(request.UnitCode)) errors["unitCode"] = ["Choose a unit."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        var id = await store.InsertAsync(user.Id, clock.UtcNow, clock.Today, request.PropertyId!.Value, request.UnitCode!.Trim(), request.Kind!,
            answers.Select(a => (a.ItemCode!, a.ConditionCode!)).ToList(), ct) ?? throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "FIELD_CHECK_RECORDED", "FieldCheck", id, AuditOutcome.Success, new { kind = request.Kind }, ct);
        return await ListAsync(user, permissions, request.PropertyId, ct);
    }

    public static IReadOnlyList<FieldKindData> Kinds(IEnumerable<FieldKind> kinds) =>
        kinds.Select(k => new FieldKindData(k.Code, k.Label, Codes(k.Items), Codes(k.Conditions))).ToList();

    private static IReadOnlyList<FieldCodeData> Codes(IEnumerable<FieldCode> codes) => codes.Select(c => new FieldCodeData(c.Code, c.Label, c.Flagged)).ToList();

    /// <summary>Each check with the items that need attention, and those nobody looked at counted.</summary>
    public static IReadOnlyList<FieldCheckData> Describe(FieldCheckRows rows)
    {
        var items = rows.Items.ToLookup(i => i.CheckId);
        return rows.Checks.Select(c =>
        {
            var kind = FieldCheckRules.Find(c.KindCode);
            var answers = items[c.PublicId].ToDictionary(i => i.ItemCode, i => i.ConditionCode, StringComparer.Ordinal);
            var findings = (kind?.Items ?? []).Where(i => answers.TryGetValue(i.Code, out var a) && FieldCheckRules.IsFlagged(c.KindCode, a))
                .Select(i => $"{i.Label}: {kind!.Conditions.First(x => x.Code == answers[i.Code]).Label}").ToList();
            var skipped = answers.Values.Count(a => a == FieldCheckRules.NotChecked);
            if (skipped > 0) findings.Add($"{skipped} not checked");
            return new FieldCheckData(c.PublicId, c.PropertyName, c.UnitCode, c.KindCode, kind?.Label ?? c.KindCode, c.BusinessDate, c.ByName, findings, c.PropertyId);
        }).ToList();
    }
}
