using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>
/// Touchpoints held in memory for two residents: the signed-in demonstration resident (<see cref="OwnerKey"/>) and another (<see cref="OtherKey"/>), so a test can prove one cannot
/// reach the other's items. Issue and due dates are offsets from today, the way the seed stores them.
/// </summary>
public sealed class FakeTouchpointStore : ITouchpointStore
{
    public static readonly Guid Repair = Guid.Parse("11111111-0000-0000-0000-000000000001");
    public static readonly Guid Permission = Guid.Parse("11111111-0000-0000-0000-000000000002");
    public static readonly Guid Outage = Guid.Parse("11111111-0000-0000-0000-000000000003");
    public static readonly Guid Pulse = Guid.Parse("11111111-0000-0000-0000-000000000004");
    public static readonly Guid Fire = Guid.Parse("11111111-0000-0000-0000-000000000005");
    public static readonly Guid Old = Guid.Parse("11111111-0000-0000-0000-000000000006");
    public static readonly Guid Foreign = Guid.Parse("11111111-0000-0000-0000-000000000007");

    public long OwnerKey { get; set; }
    public long OtherKey { get; set; }

    private sealed class Entry
    {
        public long Owner;
        public TouchpointRow Row = new();
        public int IssuedOffset;
        public int? DueOffset;
        public List<TouchpointEventRow> Events = [];
    }

    private List<Entry> _entries = [];
    private readonly Dictionary<long, (List<NotificationPref> Prefs, QuietHours? Quiet)> _prefs = [];

    public FakeTouchpointStore() => Reset();

    private Entry Make(long owner, Guid id, string template, string kind, string category, string status, string title, int issued, int? due, string? ackCode = null)
    {
        var e = new Entry
        {
            Owner = owner, IssuedOffset = issued, DueOffset = due,
            Row = new TouchpointRow
            {
                PublicId = id, TemplateCode = template, KindCode = kind, CategoryCode = category, StageCode = "DAILY", TitleText = title, BodyText = "Body of " + title,
                AckCode = ackCode, AckVersion = ackCode is null ? null : "1", StatusCode = status,
            },
        };
        e.Events.Add(new TouchpointEventRow("CREATED", new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), "IN_APP", "SYSTEM"));
        e.Events.Add(new TouchpointEventRow("DELIVERED", new DateTime(2026, 12, 1, 9, 1, 0, DateTimeKind.Utc), "IN_APP", "SYSTEM"));
        return e;
    }

    public void Reset()
    {
        _prefs.Clear();
        _entries =
        [
            Make(OwnerKey, Repair, "STATUS_REPAIR", "STATUS_UPDATE", "SERVICE", "DELIVERED", "Repair in progress", -1, null),
            Make(OwnerKey, Permission, "REQ_PERMISSION_TO_ENTER", "REQUEST", "ACTION", "DELIVERED", "Permission to enter", -1, 2),
            Make(OwnerKey, Outage, "NOTICE_OUTAGE", "NOTICE", "URGENT", "SEEN", "Water shut-off", -2, null),
            Make(OwnerKey, Pulse, "PULSE_REPAIR", "PULSE", "SERVICE", "DELIVERED", "How was your repair?", -3, null),
            Make(OwnerKey, Fire, "ACK_FIRE_ALARM_TEST", "ACKNOWLEDGEMENT", "SERVICE", "DELIVERED", "Fire-alarm test", -1, 6, "FIRE_ALARM_TEST"),
            Make(OwnerKey, Old, "NOTICE_OUTAGE", "NOTICE", "URGENT", "CLOSED", "Old notice", -20, null),
            Make(OtherKey, Foreign, "REQ_INSURANCE", "REQUEST", "ACTION", "DELIVERED", "Someone else's request", -1, 5),
        ];
    }

    private static TouchpointRow Resolve(Entry e, DateOnly today) => new()
    {
        PublicId = e.Row.PublicId, TemplateCode = e.Row.TemplateCode, KindCode = e.Row.KindCode, CategoryCode = e.Row.CategoryCode, StageCode = e.Row.StageCode,
        TitleText = e.Row.TitleText, BodyText = e.Row.BodyText, AckCode = e.Row.AckCode, AckVersion = e.Row.AckVersion, StatusCode = e.Row.StatusCode,
        IssuedOn = today.AddDays(e.IssuedOffset), DueOn = e.DueOffset is null ? null : today.AddDays(e.DueOffset.Value),
        ExtensionCount = e.Row.ExtensionCount, ResponseText = e.Row.ResponseText, ResponseRating = e.Row.ResponseRating,
    };

    public Task<IReadOnlyList<TouchpointRow>> ListAsync(long userKey, DateOnly today, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<TouchpointRow>>(_entries.Where(e => e.Owner == userKey).Select(e => Resolve(e, today)).ToList());

    public Task<TouchpointDetailRow?> GetAsync(long userKey, Guid id, DateOnly today, CancellationToken ct)
    {
        var e = _entries.FirstOrDefault(x => x.Owner == userKey && x.Row.PublicId == id);
        return Task.FromResult<TouchpointDetailRow?>(e is null ? null : new TouchpointDetailRow(Resolve(e, today), e.Events.ToList()));
    }

    public Task<bool> ApplyAsync(long userKey, Guid id, TouchpointChange change, DateTime nowUtc, CancellationToken ct)
    {
        var e = _entries.FirstOrDefault(x => x.Owner == userKey && x.Row.PublicId == id && x.Row.StatusCode == change.FromStatus);
        if (e is null) return Task.FromResult(false);
        if (change.ExtendDays > 0)
        {
            if (e.Row.ExtensionCount >= TouchpointParameters.MaxExtensions || e.DueOffset is null) return Task.FromResult(false);
            e.DueOffset += change.ExtendDays;
            e.Row.ExtensionCount++;
        }
        e.Row.StatusCode = change.ToStatus;
        e.Row.ResponseText = change.ResponseText ?? e.Row.ResponseText;
        e.Row.ResponseRating = change.Rating ?? e.Row.ResponseRating;
        e.Events.Add(new TouchpointEventRow(change.EventCode, nowUtc, change.Channel, change.Actor));
        return Task.FromResult(true);
    }

    public Task<NotificationPrefsRow> PrefsAsync(long userKey, CancellationToken ct) =>
        Task.FromResult(_prefs.TryGetValue(userKey, out var p) ? new NotificationPrefsRow(p.Prefs, p.Quiet) : new NotificationPrefsRow([], null));

    public Task<bool> SavePrefsAsync(long userKey, IReadOnlyList<NotificationPref> prefs, QuietHours quiet, DateTime nowUtc, CancellationToken ct)
    {
        if (userKey != OwnerKey && userKey != OtherKey) return Task.FromResult(false);
        _prefs[userKey] = (prefs.ToList(), quiet);
        return Task.FromResult(true);
    }
}
