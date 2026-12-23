using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IRecordService
{
    Task<RecordData> GetAsync(UserRecord user, IReadOnlySet<string> permissions, string kind, Guid id, CancellationToken ct);
}

public sealed class RecordService(IRecordStore store, IClock clock) : IRecordService
{
    public const int TimelineRows = 20;

    public async Task<RecordData> GetAsync(UserRecord user, IReadOnlySet<string> permissions, string kind, Guid id, CancellationToken ct)
    {
        var record = RecordKinds.Find(kind) ?? throw ApiException.NotFound();
        if (!record.Permissions.All(permissions.Contains)) throw ApiException.Forbidden();
        var reviews = ReviewCatalog.All.Where(r => permissions.Contains(r.ReadPermission)).Select(r => r.Code).ToList();
        var read = await store.ReadAsync(record.Code, id, user.Id, clock.UtcNow, clock.Today, permissions, reviews, TimelineRows, ct) ?? throw ApiException.NotFound();

        var h = read.Header;
        var propertyId = h["PropertyId"] as Guid?;
        var propertyName = h["PropertyName"] as string;
        var query = RecordQueries.All[record.Code];

        var facts = query.Facts.Where(f => f.Permission is null || permissions.Contains(f.Permission))
            .Select(f => new RecordFact(f.Label, f.Format, Value(f.Format, h.GetValueOrDefault(f.Alias)),
                h.GetValueOrDefault("Link_" + f.Alias) is Guid target ? RecordKinds.Route(f.Alias.ToLowerInvariant(), target) : null))
            .ToList();

        var sections = read.Sections.Select(s =>
        {
            var fields = s.Query.Fields.Where(f => f.Permission is null || permissions.Contains(f.Permission)).ToList();
            var opens = s.Query.LinkKind is { } k && RecordKinds.Find(k)!.Permissions.All(permissions.Contains);
            var rows = s.Rows.Select(row => new RecordRow(fields.Select(f => Value(f.Format, row.GetValueOrDefault(f.Alias))).ToList(),
                opens && row.GetValueOrDefault("LinkId") is Guid link ? RecordKinds.Route(s.Query.LinkKind!, link) : null)).ToList();
            var total = s.Rows.Count == 0 ? 0 : Convert.ToInt32(s.Rows[0]["Total"], CultureInfo.InvariantCulture);
            return new RecordSection(s.Query.Code, s.Query.Title, fields.Select(f => new RecordColumn(f.Label, f.Format)).ToList(), rows, total);
        }).Where(s => s.Rows.Count > 0).ToList();

        var links = new List<RecordLink>();
        if (record.Code == RecordKinds.Property)
        {
            links.Add(new("Performance", $"/performance/properties/{id:D}"));
            links.Add(new("Structure and targets", $"/performance/properties/{id:D}/structure"));
            if (permissions.Contains(PermissionCodes.FinanceRead)) links.Add(new("Finance", $"/finance/properties/{id:D}"));
        }
        else
        {
            if (propertyId is { } p && permissions.Contains(PermissionCodes.PortfolioRead)) links.Add(new(propertyName ?? "Property", RecordKinds.Route(RecordKinds.Property, p)));
            if (record.Code == RecordKinds.Project) links.Add(new("Development", "/development"));
        }

        return new RecordData(record.Code, record.Label, id, (string)h["Title"]!, h["Subtitle"] as string, propertyId, propertyName, record.ThreadSubject, facts, sections,
            read.Timeline.Select(m => new RecordMoment(m.Date, m.Text)).ToList(),
            read.Open.Select(o => new RecordOpenItem(o.Kind, o.Title, o.Status, o.ReviewCode is { } code ? $"/reviews/{code}" : o.Kind == "Action" ? $"/work/actions/{o.Id:D}" : $"/work/exceptions/{o.Id:D}")).ToList(),
            links);
    }

    /// <summary>A database value as the format names it. A missing value stays missing, never zero.</summary>
    public static RecordValue Value(string format, object? value) => (format, value) switch
    {
        (_, null) or (_, DBNull) => new(null, null, null),
        ("DATE", DateTime d) => new(null, null, DateOnly.FromDateTime(d)),
        ("DATE", DateOnly d) => new(null, null, d),
        ("NUMBER" or "MONEY" or "PERCENT", _) => new(null, Convert.ToDecimal(value, CultureInfo.InvariantCulture), null),
        _ => new(Convert.ToString(value, CultureInfo.InvariantCulture), null, null),
    };
}
