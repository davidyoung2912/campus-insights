using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Services;

public interface ITeamworkReader
{
    Task<SinceData> SinceAsync(UserRecord user, DateTime? sinceUtc, CancellationToken ct);
    Task<DecisionListData> DecisionsAsync(UserRecord user, Guid? propertyId, CancellationToken ct);
}

public interface ITeamworkService : ITeamworkReader
{
    Task<NoteThreadData> ThreadAsync(UserRecord user, Guid annotationId, CancellationToken ct);
    Task<NoteThreadData> ReplyAsync(UserRecord user, Guid annotationId, NoteReplyRequest request, CancellationToken ct);
    Task<NoteThreadData> ResolveAsync(UserRecord user, Guid annotationId, bool resolved, CancellationToken ct);
    Task<ViewShareData> SharesAsync(UserRecord user, Guid viewId, CancellationToken ct);
    Task<ViewShareData> ShareViewAsync(UserRecord user, Guid viewId, ViewShareData request, CancellationToken ct);
    Task<CollectionListData> CollectionsAsync(UserRecord user, CancellationToken ct);
    Task<CollectionListData> CreateCollectionAsync(UserRecord user, CollectionRequest request, CancellationToken ct);
    Task<CollectionListData> AddItemAsync(UserRecord user, Guid collectionId, CollectionItemRequest request, CancellationToken ct);
    Task<CollectionListData> RemoveItemAsync(UserRecord user, Guid collectionId, Guid itemId, CancellationToken ct);
    Task<CollectionListData> RemoveCollectionAsync(UserRecord user, Guid collectionId, CancellationToken ct);
    Task<DecisionListData> DecideAsync(UserRecord user, RecordDecisionRequest request, CancellationToken ct);
    Task<string> MinutesAsync(UserRecord user, Guid packId, DateOnly? date, CancellationToken ct);
    Task<FollowListData> FollowsAsync(UserRecord user, CancellationToken ct);
    Task<FollowListData> FollowAsync(UserRecord user, FollowRequest request, CancellationToken ct);
    Task<FollowListData> UnfollowAsync(UserRecord user, Guid followId, CancellationToken ct);
    Task<int> RunFollowsAsync(CancellationToken ct);
}

/// <summary>Working together (R8). Access is applied by the store in SQL; this checks the words and turns store refusals into 404 or 422.</summary>
public sealed class TeamworkService(ITeamworkStore store, IFollowThroughStore measures, IAccessService access, IAuditLog audit, IClock clock) : ITeamworkService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    private static string Required(string? value, string field, int max)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > max) throw Bad(field, $"Enter 1 to {max} characters.");
        return text;
    }

    private async Task<bool> Portfolio(CancellationToken ct) => (await access.PermissionsAsync(ct)).Contains(PermissionCodes.PortfolioRead);

    public async Task<NoteThreadData> ThreadAsync(UserRecord user, Guid annotationId, CancellationToken ct) =>
        await store.ThreadAsync(user.Id, clock.UtcNow, await Portfolio(ct), annotationId, ct) ?? throw ApiException.NotFound();

    public async Task<NoteThreadData> ReplyAsync(UserRecord user, Guid annotationId, NoteReplyRequest request, CancellationToken ct)
    {
        var body = Required(request.Body, "body", TeamworkRules.MaxReply);
        var mentions = (request.MentionUserIds ?? []).Distinct().Take(TeamworkRules.MaxShares).ToList();
        if (!await store.ReplyAsync(user.Id, clock.UtcNow, await Portfolio(ct), annotationId, body, mentions, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "NOTE_REPLIED", "ANNOTATION", annotationId, AuditOutcome.Success, null, ct);
        return await ThreadAsync(user, annotationId, ct);
    }

    public async Task<NoteThreadData> ResolveAsync(UserRecord user, Guid annotationId, bool resolved, CancellationToken ct)
    {
        if (!await store.ResolveAsync(user.Id, clock.UtcNow, await Portfolio(ct), annotationId, resolved, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, resolved ? "NOTE_RESOLVED" : "NOTE_REOPENED", "ANNOTATION", annotationId, AuditOutcome.Success, null, ct);
        return await ThreadAsync(user, annotationId, ct);
    }

    public async Task<ViewShareData> SharesAsync(UserRecord user, Guid viewId, CancellationToken ct) => await store.SharesAsync(user.Id, viewId, ct) ?? throw ApiException.NotFound();

    public async Task<ViewShareData> ShareViewAsync(UserRecord user, Guid viewId, ViewShareData request, CancellationToken ct)
    {
        var people = (request.UserIds ?? []).Distinct().ToList();
        var roles = (request.RoleCodes ?? []).Distinct(StringComparer.Ordinal).ToList();
        if (people.Count + roles.Count > TeamworkRules.MaxShares) throw Bad("userIds", $"Share with at most {TeamworkRules.MaxShares} people and roles.");
        if (!await store.SetSharesAsync(user.Id, viewId, people, roles, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "SAVED_VIEW_SHARED", "SAVED_VIEW", viewId, AuditOutcome.Success, new { people = people.Count, roles }, ct);
        return await SharesAsync(user, viewId, ct);
    }

    public async Task<CollectionListData> CollectionsAsync(UserRecord user, CancellationToken ct) => new(await store.CollectionsAsync(user.Id, ct));

    public async Task<CollectionListData> CreateCollectionAsync(UserRecord user, CollectionRequest request, CancellationToken ct)
    {
        var title = Required(request.Title, "title", TeamworkRules.MaxCollectionTitle);
        var role = string.IsNullOrWhiteSpace(request.TeamRoleCode) ? null : request.TeamRoleCode.Trim();
        if (role is not null && !FollowThroughRules.TeamRoles.Contains(role)) throw Bad("teamRoleCode", "Choose one of the team roles.");
        await store.CreateCollectionAsync(user.Id, clock.UtcNow, title, role, ct);
        return await CollectionsAsync(user, ct);
    }

    public async Task<CollectionListData> AddItemAsync(UserRecord user, Guid collectionId, CollectionItemRequest request, CancellationToken ct)
    {
        var title = Required(request.Title, "title", TeamworkRules.MaxCollectionTitle);
        // A collection holds links to pages, never data, so a reader sees only what their own access allows.
        if (!CollaborationRules.IsShareRoute(request.Route)) throw Bad("route", "Only pages inside the app can be added.");
        if (!await store.AddItemAsync(user.Id, collectionId, title, request.Route!, TeamworkRules.MaxCollectionItems, ct)) throw ApiException.NotFound();
        return await CollectionsAsync(user, ct);
    }

    public async Task<CollectionListData> RemoveItemAsync(UserRecord user, Guid collectionId, Guid itemId, CancellationToken ct)
    {
        if (!await store.RemoveItemAsync(user.Id, collectionId, itemId, ct)) throw ApiException.NotFound();
        return await CollectionsAsync(user, ct);
    }

    public async Task<CollectionListData> RemoveCollectionAsync(UserRecord user, Guid collectionId, CancellationToken ct)
    {
        if (!await store.RemoveCollectionAsync(user.Id, collectionId, ct)) throw ApiException.NotFound();
        return await CollectionsAsync(user, ct);
    }

    public async Task<DecisionListData> DecisionsAsync(UserRecord user, Guid? propertyId, CancellationToken ct)
    {
        var permissions = await access.PermissionsAsync(ct);
        var rows = await store.DecisionsAsync(user.Id, clock.UtcNow, propertyId, null, ct);
        return new(rows.Where(r => MayRead(r, permissions)).Select(Map).ToList());
    }

    /// <summary>A decision from a review is shown only to someone who may read that review.</summary>
    private static bool MayRead(DecisionRow row, IReadOnlySet<string> permissions) =>
        row.ReviewCode is null || (ReviewCatalog.Find(row.ReviewCode) is { } review && permissions.Contains(review.ReadPermission));

    private static DecisionData Map(DecisionRow r) => new(r.Source, r.Title, r.Detail, r.PropertyName, r.DecidedByName, DateOnly.FromDateTime(r.DecidedDate), r.OutcomeCode, r.ActionId);

    public async Task<DecisionListData> DecideAsync(UserRecord user, RecordDecisionRequest request, CancellationToken ct)
    {
        Required(request.Title, "title", TeamworkRules.MaxDecisionTitle);
        if (request.Detail is { Length: > TeamworkRules.MaxDecisionDetail }) throw Bad("detail", $"At most {TeamworkRules.MaxDecisionDetail} characters.");
        if (!await store.DecideAsync(user.Id, clock.UtcNow, clock.Today, request, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "DECISION_RECORDED", "DECISION", request.MeetingPackId, AuditOutcome.Success, new { propertyId = request.PropertyId, actionId = request.ActionId }, ct);
        return await DecisionsAsync(user, request.PropertyId, ct);
    }

    public async Task<string> MinutesAsync(UserRecord user, Guid packId, DateOnly? date, CancellationToken ct)
    {
        var day = date ?? clock.Today;
        var m = await store.MinutesAsync(user.Id, packId, day, ct) ?? throw ApiException.NotFound();
        var text = new StringBuilder().AppendLine($"Minutes: {m.PackTitle}").AppendLine(day.ToString("d MMMM yyyy", CultureInfo.InvariantCulture))
            .AppendLine("Synthetic demonstration data.").AppendLine();
        foreach (var (heading, actions) in new[] { ("Decisions", false), ("Actions", true) })
        {
            text.AppendLine(heading);
            var lines = m.Lines.Where(l => l.IsAction == actions).ToList();
            if (lines.Count == 0) text.AppendLine("  None recorded.");
            foreach (var l in lines) text.AppendLine($"  - {l.Title} ({l.DecidedByName}){(string.IsNullOrWhiteSpace(l.Detail) ? "" : ": " + l.Detail)}");
            text.AppendLine();
        }
        return text.ToString();
    }

    public async Task<FollowListData> FollowsAsync(UserRecord user, CancellationToken ct) => new(await store.FollowsAsync(user.Id, clock.UtcNow, ct));

    public async Task<FollowListData> FollowAsync(UserRecord user, FollowRequest request, CancellationToken ct)
    {
        var kind = request.KindCode?.Trim().ToUpperInvariant() ?? "";
        if (!TeamworkRules.FollowKinds.Contains(kind)) throw Bad("kindCode", "Choose a property, a measure or an action.");
        var measure = kind == "MEASURE" ? request.MeasureCode : null;
        if (kind == "MEASURE" && !TeamworkRules.FollowMeasures.Contains(measure ?? "")) throw Bad("measureCode", "That measure cannot be followed.");
        if (kind == "ACTION" ? request.ActionId is null : request.PropertyId is null) throw Bad(kind == "ACTION" ? "actionId" : "propertyId", "Say what to follow.");
        if (!await store.FollowAsync(user.Id, clock.UtcNow, kind, request.PropertyId, request.ActionId, measure, TeamworkRules.MaxFollows, ct)) throw ApiException.NotFound();
        return await FollowsAsync(user, ct);
    }

    public async Task<FollowListData> UnfollowAsync(UserRecord user, Guid followId, CancellationToken ct)
    {
        if (!await store.UnfollowAsync(user.Id, followId, ct)) throw ApiException.NotFound();
        return await FollowsAsync(user, ct);
    }

    /// <summary>Checks every follow and tells the follower what changed materially. The first check only records where things stand.</summary>
    public async Task<int> RunFollowsAsync(CancellationToken ct)
    {
        var sent = 0;
        foreach (var f in await store.FollowChecksAsync(clock.UtcNow, ct))
        {
            if (f.KindCode == "ACTION")
            {
                if (f.LastText is not null && f.ActionStatus is not null && f.ActionStatus != f.LastText)
                {
                    await store.NotifyAsync(f.AppUserKey, "An action you follow changed", $"{f.Title} is now {f.ActionStatus.Replace('_', ' ').ToLowerInvariant()}.", $"/work/actions/{f.ActionId:D}", f.ActionId, clock.UtcNow, ct);
                    sent++;
                }
                await store.RecordCheckAsync(f.FollowKey, null, null, f.ActionStatus, clock.UtcNow, ct);
                continue;
            }
            var code = f.MeasureCode ?? "PHYSICAL_OCCUPANCY";
            var value = await measures.ValueAsync(f.PropertyKey!.Value, code, clock.Today, ct);
            var moved = TeamworkRules.IsMaterial(code, f.LastValue, value);
            var newExceptions = f.KindCode == "PROPERTY" && f.LastCount is { } before && f.OpenExceptions > before;
            if (moved || newExceptions)
            {
                var label = FollowThroughRules.Measures[code].Label;
                await store.NotifyAsync(f.AppUserKey, $"{f.Title} changed", moved ? $"{label} has moved materially." : "There are new open exceptions.", "/me/following", null, clock.UtcNow, ct);
                sent++;
            }
            // The baseline moves only when a notice was sent, so a slow drift is still reported once it adds up.
            await store.RecordCheckAsync(f.FollowKey, moved || f.LastValue is null ? value : f.LastValue, f.KindCode == "PROPERTY" ? f.OpenExceptions : null, null, clock.UtcNow, ct);
        }
        return sent;
    }

    public async Task<SinceData> SinceAsync(UserRecord user, DateTime? sinceUtc, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var floor = now.AddDays(-TeamworkRules.MaxSinceDays);
        var since = sinceUtc is { } s && s.ToUniversalTime() > floor ? s.ToUniversalTime() : floor;
        var permissions = await access.PermissionsAsync(ct);
        var decided = (await store.DecisionsAsync(user.Id, now, null, since, ct)).Where(r => MayRead(r, permissions)).Take(10)
            .Select(r => new SinceItemData(r.Title, $"{r.OutcomeCode.ToLowerInvariant()} by {r.DecidedByName}", "/me/decisions")).ToList();
        var wins = new List<SinceItemData>();
        foreach (var w in await store.WinCandidatesAsync(user.Id, now, now.AddDays(-TeamworkRules.WinDays), ct))
        {
            // Balances need their own permission; everything else here is portfolio information.
            if (w.MeasureCode == "RESIDENT_PAST_DUE" && !permissions.Contains(PermissionCodes.CollectionsWork)) continue;
            var value = await measures.ValueAsync(w.PropertyKey, w.MeasureCode, clock.Today, ct);
            if (value is { } v && TeamworkRules.Improved(w.MeasureCode, w.BaselineValue, v))
                wins.Add(new SinceItemData(w.Title, $"{FollowThroughRules.Measures[w.MeasureCode].Label} at {w.PropertyName} is better than when this started. The change is observed, not proven cause.", $"/work/actions/{w.ActionId:D}"));
        }
        return new SinceData(since, await store.NowYoursAsync(user.Id, now, since, ct), decided, await store.MovedAsync(user.Id, now, since, ct), wins);
    }
}

public interface IStudioService
{
    Task<(byte[] Bytes, string ContentType, string FileName, int Rows)> ActionRegisterAsync(UserRecord user, Guid? propertyId, string? initiativeCode, bool mine, string format, CancellationToken ct);
    Task<byte[]> DatesAsync(UserRecord user, CancellationToken ct);
    Task<BuilderCatalogueData> CatalogueAsync(CancellationToken ct);
    Task<BuilderResultData> BuildAsync(UserRecord user, IReadOnlySet<string> permissions, string? measures, string? groupBy, string? compare, CancellationToken ct);
}

/// <summary>The export studio (R8): files and tables built under the caller's own access.</summary>
public sealed class StudioService(IActionStore actions, IDbConnectionFactory db, IAccessService access, IOccupancyService occupancy, IFinanceService finance, IReferenceStore reference, IClock clock) : IStudioService
{
    /// <summary>Starting values, untuned: the most rows in a register and how far ahead the calendar looks.</summary>
    public const int MaxRegisterRows = 2000;
    public const int CalendarDays = 365;

    private const string Notice = "Synthetic demonstration data.";

    public async Task<(byte[] Bytes, string ContentType, string FileName, int Rows)> ActionRegisterAsync(UserRecord user, Guid? propertyId, string? initiativeCode, bool mine, string format, CancellationToken ct)
    {
        if (format is not (ExportFormats.Csv or ExportFormats.Xlsx)) throw ApiException.Invalid("The register is CSV or XLSX.");
        var (items, _) = await actions.ActionsAsync(user.Id, clock.UtcNow, new ActionFilter(propertyId, null, null, mine), null, 0, MaxRegisterRows, ct);
        var code = initiativeCode?.Trim().ToUpperInvariant();
        var rows = items.Where(a => string.IsNullOrEmpty(code) || a.InitiativeCode == code)
            .Select(a => (IReadOnlyList<object?>)new object?[] { a.ActionCode, a.Title, a.PropertyName, a.PriorityCode, a.StatusCode, a.AssignedToName, a.DueDate, a.InitiativeCode, a.ExpectedOutcomeAmount, a.ActualOutcomeAmount })
            .ToList();
        string[] headers = ["Code", "Title", "Property", "Priority", "Status", "Owner", "Due", "Initiative", "Expected outcome", "Actual outcome"];
        string[] notes = [Notice, $"Actions you can see, as of {clock.Today:yyyy-MM-dd}."];
        return format == ExportFormats.Xlsx
            ? (XlsxWriter.Write("Actions", notes, headers, rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "action-register.xlsx", rows.Count)
            : (Encoding.UTF8.GetBytes(CsvWriter.Write(notes, headers, rows)), "text/csv; charset=utf-8", "action-register.csv", rows.Count);
    }

    private sealed class DateRow { public string Kind { get; set; } = ""; public string Code { get; set; } = ""; public DateTime Date { get; set; } public string Title { get; set; } = ""; }

    public async Task<byte[]> DatesAsync(UserRecord user, CancellationToken ct)
    {
        var p = await access.PermissionsAsync(ct);
        // Each kind of date appears only with the access its own page needs.
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<DateRow>(new CommandDefinition("""
            SELECT N'OBLIGATION' AS Kind, o.ObligationCode AS Code, o.DueDate AS [Date], N'Partnership obligation: ' + o.ObligationName AS Title
            FROM dw.FactPartnershipObligation o JOIN app.fnAllowedAgreement(@userKey, @now) aa ON aa.PartnershipAgreementKey = o.PartnershipAgreementKey
            WHERE @partner = 1 AND o.DueDate BETWEEN @from AND @to
            UNION ALL
            SELECT N'LEGAL', o.ObligationCode, o.DueDate, N'Legal obligation: ' + o.ObligationName
            FROM dw.FactLegalObligation o JOIN app.fnAllowedVehicle(@userKey, @now) av ON av.OwnershipVehicleKey = o.OwnershipVehicleKey
            WHERE @legal = 1 AND o.DueDate BETWEEN @from AND @to
            UNION ALL
            SELECT N'CONTRACT', k.ContractCode, k.EndDate, N'Contract ends: ' + k.ContractCode + N' at ' + pr.PropertyName
            FROM dw.FactVendorContract k JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = k.PropertyKey JOIN dw.DimProperty pr ON pr.PropertyKey = k.PropertyKey
            WHERE @finance = 1 AND k.EndDate BETWEEN @from AND @to
            UNION ALL
            SELECT DISTINCT N'MOVE_IN', t.AcademicTermCode + N'-' + pr.PropertyCode, t.MoveInDate, N'Move-in: ' + t.AcademicTermName + N' at ' + pr.PropertyName
            FROM dw.DimAcademicTerm t JOIN dw.DimProperty pr ON pr.PrimaryCampusKey = t.CampusKey JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = pr.PropertyKey
            WHERE @portfolio = 1 AND t.MoveInDate BETWEEN @from AND @to
            """, new
        {
            userKey = user.Id, now = clock.UtcNow, from = clock.Today, to = clock.Today.AddDays(CalendarDays),
            partner = p.Contains(PermissionCodes.PartnerRead) ? 1 : 0, legal = p.Contains(PermissionCodes.LegalRead) ? 1 : 0,
            finance = p.Contains(PermissionCodes.FinanceRead) ? 1 : 0, portfolio = p.Contains(PermissionCodes.PortfolioRead) ? 1 : 0,
        }, cancellationToken: ct));
        return CalendarFile.Write(rows.Select(r => new CalendarEntry(Stable(r.Kind + r.Code), DateOnly.FromDateTime(r.Date), r.Title)).OrderBy(e => e.Date), clock.UtcNow);
    }

    /// <summary>The same date gets the same calendar identity each download, so a calendar updates it rather than adding a copy.</summary>
    private static Guid Stable(string text) => new(SHA256.HashData(Encoding.UTF8.GetBytes(text)).AsSpan(0, 16));

    public async Task<BuilderCatalogueData> CatalogueAsync(CancellationToken ct)
    {
        var p = await access.PermissionsAsync(ct);
        return new(TeamworkRules.BuilderMeasures.Where(m => p.Contains(m.Permission)).Select(m => new BuilderMeasureData(m.Code, m.Label, m.Unit)).ToList(), TeamworkRules.BuilderGroupings, TeamworkRules.BuilderComparisons);
    }

    public async Task<BuilderResultData> BuildAsync(UserRecord user, IReadOnlySet<string> permissions, string? measures, string? groupBy, string? compare, CancellationToken ct)
    {
        var group = (groupBy ?? "PROPERTY").ToUpperInvariant();
        var comparison = (compare ?? "NONE").ToUpperInvariant();
        if (!TeamworkRules.BuilderGroupings.Contains(group) || !TeamworkRules.BuilderComparisons.Contains(comparison)) throw ApiException.Invalid("Choose a listed grouping and comparison.");
        var chosen = (measures ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal)
            .Select(code => TeamworkRules.BuilderMeasures.FirstOrDefault(m => m.Code == code) ?? throw ApiException.Invalid("Choose listed measures.")).ToList();
        if (chosen.Count == 0) throw ApiException.Invalid("Choose at least one measure.");
        if (chosen.Any(m => !permissions.Contains(m.Permission))) throw ApiException.Forbidden();

        var (summaries, _) = await reference.PropertiesAsync(user.Id, clock.UtcNow, new PropertyQuery(null, null, null, 0, 100, DapperReferenceStore.PropertyOrders["propertyName:asc"]), ct);
        var now = await PartsAsync(user, chosen, clock.Today, ct);
        var prior = comparison == "PRIOR_YEAR" ? await PartsAsync(user, chosen, clock.Today.AddYears(-1), ct) : null;

        var columns = new List<BuilderColumnData>();
        foreach (var m in chosen)
        {
            columns.Add(new(m.Code, m.Label, m.Unit));
            if (prior is not null) columns.Add(new(m.Code + "_PRIOR", m.Label + ", a year earlier", m.Unit));
        }
        string Name(PropertySummary s) => group switch { "PROPERTY" => s.PropertyName, "REGION" => s.RegionName ?? "No region", _ => "All your properties" };
        var rows = summaries.GroupBy(Name, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var values = new Dictionary<string, decimal?>(StringComparer.Ordinal);
            foreach (var m in chosen)
            {
                decimal? Total(IReadOnlyDictionary<(Guid, string), (decimal?, decimal?)> parts) =>
                    TeamworkRules.RollUp(m.Unit == "PERCENT", g.Select(s => parts.GetValueOrDefault((s.PropertyId, m.Code))));
                values[m.Code] = Total(now);
                if (prior is not null) values[m.Code + "_PRIOR"] = Total(prior);
            }
            return new BuilderRowData(g.Key, values);
        }).ToList();
        return new(clock.Today, group, columns, rows, "Ratios are ratios of sums. Income is the year to date of the last complete month. A blank cell means there is no figure, not zero.");
    }

    private async Task<IReadOnlyDictionary<(Guid, string), (decimal?, decimal?)>> PartsAsync(UserRecord user, IReadOnlyList<BuilderMeasure> chosen, DateOnly asOf, CancellationToken ct)
    {
        var parts = new Dictionary<(Guid, string), (decimal?, decimal?)>();
        if (chosen.Any(m => m.Permission == PermissionCodes.PortfolioRead))
        {
            var r = await occupancy.OccupancyAsync(user.Id, asOf, new OccupancyFilter(), ct);
            foreach (var p in r.Properties)
            {
                parts[(p.PropertyId, "PHYSICAL_OCCUPANCY")] = (p.Metrics.PhysicalOccupancy.Numerator, p.Metrics.PhysicalOccupancy.Denominator);
                parts[(p.PropertyId, "LEASED_OCCUPANCY")] = (p.Metrics.LeasedOccupancy.Numerator, p.Metrics.LeasedOccupancy.Denominator);
                parts[(p.PropertyId, "RENTABLE_BEDS")] = (p.Metrics.RentableBeds.Value, null);
                parts[(p.PropertyId, "AVAILABLE_BEDS")] = (p.Metrics.AvailableBeds.Value, null);
            }
        }
        if (chosen.Any(m => m.Permission == PermissionCodes.FinanceRead))
        {
            var r = await finance.FinanceAsync(user.Id, asOf, finance.ResolvePeriod(asOf, null, null), new OccupancyFilter(), ct);
            foreach (var p in r.Properties.Where(x => x.HasData))
            {
                parts[(p.Property.PropertyId, "NOI")] = (p.Noi.Value, null);
                parts[(p.Property.PropertyId, "NOI_BUDGET_VARIANCE")] = (p.NoiVsBudget.Amount, null);
            }
        }
        return parts;
    }
}
