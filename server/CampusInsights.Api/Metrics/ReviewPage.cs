using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>What a row on a built page may be used for. It stays on the server: the browser sends back only the row key.</summary>
public sealed record ReviewTarget(Guid? RecordId, string? SubjectCode, Guid? PropertyId, Guid? ProjectId, string Title, IReadOnlySet<string> Actions, decimal? Amount = null)
{
    /// <summary>What each list's row carried, when one code is in more than one list.</summary>
    public IReadOnlyDictionary<string, decimal?> Amounts { get; init; } = new Dictionary<string, decimal?>();
    public decimal? AmountFor(string actionCode) => Amounts.TryGetValue(actionCode, out var amount) ? amount : Amount;
}

public sealed record BuiltReview(ReviewData Data, IReadOnlyDictionary<string, ReviewTarget> Targets);

/// <summary>A row about something in the facts. <c>Key</c> is its business code; <c>Actions</c> are offered only if the person may do them and no live record already covers it.</summary>
/// <summary><c>Amount</c> is carried onto a record raised from the row, when its action asks for none.</summary>
public sealed record ReviewLine(string Key, object?[] Cells, string Title, Guid? PropertyId = null, Guid? ProjectId = null, string[]? Actions = null, decimal? Amount = null, ReviewLink? Link = null);

/// <summary>
/// Puts one review together (pure). It is the single place that decides what is offered: an action appears only when the person holds its permission, a record is in a state that
/// allows it and, where a second person is needed, someone else asked. The service accepts nothing a page did not offer.
/// </summary>
public sealed class ReviewPage(ReviewDefinition definition, DateOnly asOf, IReadOnlySet<string> permissions, IReadOnlyList<ReviewPropertyRow> properties, IReadOnlyList<ReviewRecordRow> records,
    Guid? propertyId = null)
{
    /// <summary>The most rows one list shows. The total is still stated.</summary>
    public const int MaxRows = 60;

    private readonly List<ReviewFigure> _figures = [];
    private readonly List<ChartWidget> _charts = [];
    private readonly List<ReviewList> _lists = [];
    private readonly List<ReviewAction> _commands = [];
    private readonly Dictionary<string, ReviewTarget> _targets = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ReviewPropertyRow> _byCode = properties.ToDictionary(p => p.PropertyCode, StringComparer.Ordinal);

    public DateOnly AsOf => asOf;
    public IReadOnlyList<ReviewPropertyRow> Properties => properties;
    public IReadOnlyList<ReviewRecordRow> Records => records;

    public ReviewPropertyRow? Property(string code) => _byCode.GetValueOrDefault(code);
    public string Name(string code) => Property(code)?.PropertyName ?? code;
    public bool May(string permission) => permissions.Contains(permission);

    public IEnumerable<ReviewRecordRow> Of(string kind) => records.Where(r => r.KindCode == kind);
    public ReviewRecordRow? Latest(string kind, string subject) => records.Where(r => r.KindCode == kind && r.SubjectCode == subject).OrderByDescending(r => r.Sequence).FirstOrDefault();

    public void Figure(string key, string label, string unit, decimal? value, string? note = null) => _figures.Add(new ReviewFigure(key, label, unit, value, note));

    public static ChartSeries Series(string id, string name, string unit, IEnumerable<(string X, decimal? Y)> points) =>
        new(id, name, unit, points.Select(p => new ChartPoint(p.X, p.Y is null ? null : (double)p.Y.Value)).ToList());

    public void Chart(string type, string title, string empty, params ChartSeries[] series) =>
        _charts.Add(new ChartWidget(type, title, series.Any(s => s.Points.Count > 0) ? series : [], EmptyMessage: empty));

    public void Chart(string type, string title, string empty, string? xLabel, string? yLabel, params ChartSeries[] series) =>
        _charts.Add(new ChartWidget(type, title, series.Any(s => s.Points.Count > 0) ? series : [], XAxisLabel: xLabel, YAxisLabel: yLabel, EmptyMessage: empty));

    /// <summary>One series whose points carry more than a value (a band, ends, a state).</summary>
    public void Shape(string type, string title, string empty, string unit, IEnumerable<ChartPoint> points) =>
        Chart(type, title, empty, new ChartSeries(title, title, unit, points.ToList()));

    /// <summary>A bridge from a starting total through signed changes to the closing total. Each bar's ends are worked out here, so the browser adds nothing up.</summary>
    public static IReadOnlyList<ChartPoint> Bridge((string Label, decimal Value) from, IEnumerable<(string Label, decimal Change)> changes, string closing)
    {
        var points = new List<ChartPoint> { Bar(from.Label, from.Value, 0, from.Value) };
        var running = from.Value;
        foreach (var (label, change) in changes)
        {
            points.Add(Bar(label, change, running, running + change));
            running += change;
        }
        points.Add(Bar(closing, running, 0, running));
        return points;

        static ChartPoint Bar(string label, decimal value, decimal a, decimal b) =>
            new(label, (double)Math.Round(value, 2), Low: (double)Math.Round(Math.Min(a, b), 2), High: (double)Math.Round(Math.Max(a, b), 2));
    }

    /// <summary>A timeline bar's end: whole days since 1970-01-01.</summary>
    public static double Day(DateOnly date) => date.DayNumber - new DateOnly(1970, 1, 1).DayNumber;

    private static List<TableColumn> Columns(IEnumerable<(string Label, string Type)> columns) =>
        columns.Select((c, i) => new TableColumn($"c{i}", c.Label, c.Type, c.Type is "TEXT" or "STATUS" or "DATE" ? "LEFT" : "RIGHT", true)).ToList();

    private static IReadOnlyDictionary<string, object?> Cells(object?[] values) => values.Select((v, i) => ($"c{i}", v)).ToDictionary(x => x.Item1, x => x.v);

    private ReviewAction? Offer(ReviewActionRule rule) => May(rule.Permission) ? new ReviewAction(rule.ActionCode, rule.Label, rule.Fields, ReviewWorkflow.Bulk(rule)) : null;

    /// <summary>The queues of a row about facts: those of the records open on it, and NOTHING_OPEN where something could be started and nothing has been.</summary>
    private IReadOnlyList<string> QueuesAbout(string subject, bool offersSomething)
    {
        var live = records.Where(r => r.SubjectCode == subject && ReviewStatus.IsLive(r.StatusCode)).ToList();
        if (live.Count == 0) return offersSomething ? [ReviewWorkflow.NothingOpen] : [];
        return live.SelectMany(r => ReviewWorkflow.Queues(r.StatusCode, r.IsMine, r.TargetDate, asOf)).Distinct().ToList();
    }

    /// <summary>A list about facts.</summary>
    public void List(string key, string title, (string Label, string Type)[] columns, IEnumerable<ReviewLine> lines, string empty)
    {
        var all = lines.ToList();
        var rows = new List<ReviewListRow>();
        foreach (var line in all.Take(MaxRows))
        {
            var offered = new List<ReviewAction>();
            foreach (var code in line.Actions ?? [])
            {
                var rule = ReviewCatalog.Rule(definition.Code, code);
                if (rule is null || rule.Mode != ReviewMode.Subject) continue;
                if (rule.KeepSubject && records.Any(r => r.KindCode == rule.Kind && r.SubjectCode == line.Key && ReviewStatus.IsLive(r.StatusCode))) continue;
                if (Offer(rule) is { } action) offered.Add(action);
            }
            if (offered.Count > 0) Target(line, offered);
            rows.Add(new ReviewListRow(line.Key, Cells(line.Cells), offered, line.Link, Queues: QueuesAbout(line.Key, offered.Count > 0)));
        }
        _lists.Add(new ReviewList(key, title, Columns(columns), rows, empty, all.Count));
    }

    /// <summary>The same code can be a row in two lists; it keeps the buttons of both.</summary>
    private void Target(ReviewLine line, List<ReviewAction> offered)
    {
        var earlier = _targets.GetValueOrDefault(line.Key);
        var actions = new HashSet<string>(earlier?.Actions ?? new HashSet<string>(), StringComparer.Ordinal);
        var amounts = new Dictionary<string, decimal?>(earlier?.Amounts ?? new Dictionary<string, decimal?>(), StringComparer.Ordinal);
        foreach (var action in offered)
        {
            actions.Add(action.ActionCode);
            amounts[action.ActionCode] = line.Amount;
        }
        _targets[line.Key] = new ReviewTarget(null, line.Key, line.PropertyId, line.ProjectId, line.Title, actions, line.Amount) { Amounts = amounts };
    }

    /// <summary>A list of managed records of the given kinds, waiting ones first. <paramref name="allow"/> can hold an action back (an approval limit, say).</summary>
    public void RecordList(string key, string title, string[] kinds, (string Label, string Type, Func<ReviewRecordRow, object?> Value)[] extra, string empty,
        Func<ReviewRecordRow, ReviewActionRule, bool>? allow = null, Func<ReviewRecordRow, ReviewLink?>? link = null)
    {
        var all = records.Where(r => kinds.Contains(r.KindCode)).OrderBy(r => ReviewStatus.IsLive(r.StatusCode) ? 0 : 1).ThenByDescending(r => r.Sequence).ToList();
        var columns = new List<(string, string)> { ("What", "TEXT"), ("Where", "TEXT") };
        columns.AddRange(extra.Select(e => (e.Label, e.Type)));
        columns.AddRange([("Status", "STATUS"), ("By", "TEXT"), ("On", "DATE")]);
        var rows = new List<ReviewListRow>();
        foreach (var r in all.Take(MaxRows))
        {
            var offered = ReviewCatalog.Actions
                .Where(a => a.Review == definition.Code && a.Mode == ReviewMode.Transition && a.Kind == r.KindCode && a.From.Contains(r.StatusCode))
                .Where(a => !a.SecondPerson || !r.IsMine)
                .Where(a => allow?.Invoke(r, a) != false)
                .Select(Offer).OfType<ReviewAction>().ToList();
            var rowRef = r.RecordId.ToString();
            if (offered.Count > 0)
                _targets[rowRef] = new ReviewTarget(r.RecordId, r.SubjectCode, r.PropertyId, r.ProjectId, r.Title, offered.Select(a => a.ActionCode).ToHashSet(StringComparer.Ordinal));
            var cells = new List<object?> { r.Note is null ? r.Title : $"{r.Title}: {r.Note}", r.ProjectName ?? r.PropertyName };
            cells.AddRange(extra.Select(e => e.Value(r)));
            cells.AddRange([ReviewCatalog.Words(r.StatusCode), r.RequestedByName, r.RequestedDate]);
            rows.Add(new ReviewListRow(rowRef, Cells([.. cells]), offered, link?.Invoke(r), ReviewWorkflow.Queues(r.StatusCode, r.IsMine, r.TargetDate, asOf)));
        }
        _lists.Add(new ReviewList(key, title, Columns(columns), rows, empty, all.Count));
    }

    /// <summary>A button for a new record. It asks which property, from those in scope.</summary>
    public void Command(string actionCode)
    {
        var rule = ReviewCatalog.Rule(definition.Code, actionCode);
        if (rule is null || rule.Mode != ReviewMode.Create || properties.Count == 0 || !May(rule.Permission)) return;
        var property = new ReviewField("propertyId", "Property", "CHOICE", true, properties.Select(p => new ReviewOption(p.PropertyId.ToString(), p.PropertyName)).ToList());
        _commands.Add(new ReviewAction(rule.ActionCode, rule.Label, [property, .. rule.Fields]));
    }

    public BuiltReview Build(string basis) =>
        new(new ReviewData(definition.Code, definition.Title, asOf, _figures, _charts, _lists, _commands, basis, propertyId), _targets);
}
