using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>
/// The adapters of CNV-11: what residents, vendors, partners and applicants wrote stays in their own tables and is read from there. Nothing is copied into `comm`,
/// and no audience endpoint reads `comm` (src/gates/threadSides.test.ts). The caller has already checked that the person may see the record.
/// </summary>
internal static class ThreadShared
{
    private sealed class Row
    {
        public string FromName { get; set; } = "";
        public bool FromStaff { get; set; }
        public string? Topic { get; set; }
        public string? Text { get; set; }
        public DateTime AtUtc { get; set; }
    }

    private static string? Query(string subjectType) => subjectType switch
    {
        ThreadSubjects.ResidentRequest => """
            SELECT N'Resident' AS FromName, CAST(0 AS BIT) AS FromStaff, CAST(NULL AS NVARCHAR(150)) AS Topic, q.DescriptionText AS Text,
              CAST(COALESCE(q.CreatedDate, DATEADD(DAY, q.OffsetDays, @today)) AS DATETIME2) AS AtUtc, CAST(0 AS BIGINT) AS SortKey
            FROM app.ResidentRequest q WHERE q.PublicId = @id
            UNION ALL
            SELECT CASE WHEN n.AuthorCode = N'TEAM' THEN N'Property team' ELSE N'Resident' END, CAST(CASE WHEN n.AuthorCode = N'TEAM' THEN 1 ELSE 0 END AS BIT), NULL, n.NoteText,
              CAST(COALESCE(n.CreatedDate, DATEADD(DAY, n.OffsetDays, @today)) AS DATETIME2), n.ResidentRequestNoteKey
            FROM app.ResidentRequestNote n JOIN app.ResidentRequest q ON q.ResidentRequestKey = n.ResidentRequestKey
            WHERE q.PublicId = @id AND COALESCE(n.CreatedDate, DATEADD(DAY, n.OffsetDays, @today)) <= @today
            ORDER BY AtUtc, SortKey
            """,
        ThreadSubjects.CrewJob => """
            SELECT m.SenderGivenName AS FromName, CAST(CASE WHEN m.SideCode = N'PROPERTY' THEN 1 ELSE 0 END AS BIT) AS FromStaff, m.QuestionCode AS Topic, m.Note AS Text, m.CreatedAtUtc AS AtUtc
            FROM app.CrewJobMessage m JOIN app.CrewJob j ON j.CrewJobKey = m.CrewJobKey WHERE j.PublicId = @id
            UNION ALL
            SELECT N'Campus staff', CAST(1 AS BIT), NULL, CASE WHEN x.WithdrawnAtUtc IS NULL THEN x.BodyText ELSE N'(withdrawn)' END, x.PublishedAtUtc
            FROM app.Publication x JOIN app.CrewJob j ON j.CrewJobKey = x.CrewJobKey WHERE j.PublicId = @id
            ORDER BY AtUtc
            """,
        ThreadSubjects.ConnectPackage => """
            SELECT CASE WHEN m.SideCode = N'CAMPUS' THEN N'Campus staff' ELSE N'Partner' END AS FromName, CAST(CASE WHEN m.SideCode = N'CAMPUS' THEN 1 ELSE 0 END AS BIT) AS FromStaff,
              CAST(NULL AS NVARCHAR(150)) AS Topic, m.NoteText AS Text, m.CreatedAtUtc AS AtUtc
            FROM app.ConnectComment m JOIN app.ConnectPackage k ON k.ConnectPackageKey = m.ConnectPackageKey WHERE k.PublicId = @id
            UNION ALL
            SELECT N'Campus staff', CAST(1 AS BIT), NULL, CASE WHEN x.WithdrawnAtUtc IS NULL THEN x.BodyText ELSE N'(withdrawn)' END, x.PublishedAtUtc
            FROM app.Publication x JOIN app.ConnectPackage k ON k.ConnectPackageKey = x.ConnectPackageKey WHERE k.PublicId = @id
            ORDER BY AtUtc
            """,
        // Application messages reach a lead the way the consultant's desk matches them: the same email at the same property.
        ThreadSubjects.LeasingLead => """
            SELECT m.FromText AS FromName, CAST(CASE WHEN m.KindCode = N'QUESTION' THEN 0 ELSE 1 END AS BIT) AS FromStaff, m.TitleText AS Topic, m.BodyText AS Text, m.CreatedAtUtc AS AtUtc
            FROM app.LeasingLead l JOIN app.AppUser u ON u.EmailAddress = l.Email JOIN app.LeasingApplication x ON x.AppUserKey = u.AppUserKey AND x.PropertyKey = l.PropertyKey
            JOIN app.LeasingApplicationMessage m ON m.LeasingApplicationKey = x.LeasingApplicationKey
            WHERE l.PublicId = @id ORDER BY m.CreatedAtUtc, m.LeasingApplicationMessageKey
            """,
        ThreadSubjects.LeasingTour => """
            SELECT N'Leasing team' AS FromName, CAST(1 AS BIT) AS FromStaff, m.KindCode AS Topic, N'By ' + LOWER(m.ChannelCode) + N' (simulated)' AS Text, m.AtUtc
            FROM app.LeasingTourMessage m JOIN app.LeasingTourBooking b ON b.LeasingTourBookingKey = m.LeasingTourBookingKey WHERE b.PublicId = @id ORDER BY m.AtUtc, m.LeasingTourMessageKey
            """,
        _ => null,
    };

    /// <summary>A fixed code such as ROUTE_CHANGE read as words.</summary>
    private static string Words(string code) => code.Length == 0 || code != code.ToUpperInvariant() ? code : char.ToUpperInvariant(code[0]) + code[1..].Replace('_', ' ').ToLowerInvariant();

    public static async Task<IReadOnlyList<SharedMessage>> ReadAsync(DbConnection c, string subjectType, Guid id, DateOnly today, CancellationToken ct)
    {
        if (Query(subjectType) is not { } sql) return [];
        var rows = await c.QueryAsync<Row>(new CommandDefinition(sql, new { id, today = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return rows.Select(r => new SharedMessage(r.FromName, r.FromStaff,
            string.Join(": ", new[] { r.Topic is null ? null : Words(r.Topic), r.Text }.Where(x => !string.IsNullOrWhiteSpace(x))),
            DateTime.SpecifyKind(r.AtUtc, DateTimeKind.Utc))).ToList();
    }
}
