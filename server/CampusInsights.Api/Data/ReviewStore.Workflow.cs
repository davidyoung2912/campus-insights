using Dapper;

namespace CampusInsights.Api.Data;

// Workflow records: line items, history and evidence codes. The service passes only records it has already read under the caller's scope.

public sealed class ReviewLineRow
{
    public Guid LineId { get; set; }
    public Guid RecordId { get; set; }
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
}

public sealed class ReviewEvidenceRow
{
    public Guid RecordId { get; set; }
    public string Title { get; set; } = "";
    public string ReferenceCode { get; set; } = "";
    public string AddedByName { get; set; } = "";
}

public sealed class ReviewEventRow
{
    public Guid RecordId { get; set; }
    public string? FromStatusCode { get; set; }
    public string ToStatusCode { get; set; } = "";
    public string ByName { get; set; } = "";
    public DateOnly BusinessDate { get; set; }
    public string? Note { get; set; }
}

public sealed record ReviewRecordParts(IReadOnlyList<ReviewLineRow> Lines, IReadOnlyList<ReviewEvidenceRow> Evidence, IReadOnlyList<ReviewEventRow> Events);

public sealed partial class DapperReviewStore
{
    public async Task<ReviewRecordParts> PartsAsync(IReadOnlyList<Guid> recordIds, CancellationToken ct)
    {
        if (recordIds.Count == 0) return new ReviewRecordParts([], [], []);
        var args = new { recordIds };
        var lines = await Query<ReviewLineRow>("""
            SELECT l.PublicId AS LineId, r.PublicId AS RecordId, l.Description, l.Amount FROM app.ReviewRecordLine l JOIN app.ReviewRecord r ON r.ReviewRecordKey = l.ReviewRecordKey
            WHERE r.PublicId IN @recordIds AND l.RemovedAtUtc IS NULL ORDER BY l.ReviewRecordLineKey
            """, args, ct);
        var evidence = await Query<ReviewEvidenceRow>("""
            SELECT r.PublicId AS RecordId, e.Title, e.ReferenceCode, u.DisplayName AS AddedByName FROM app.ReviewRecordEvidence e
            JOIN app.ReviewRecord r ON r.ReviewRecordKey = e.ReviewRecordKey JOIN app.AppUser u ON u.AppUserKey = e.AddedByUserKey
            WHERE r.PublicId IN @recordIds ORDER BY e.ReviewRecordEvidenceKey
            """, args, ct);
        var events = await Query<ReviewEventRow>("""
            SELECT r.PublicId AS RecordId, e.FromStatusCode, e.ToStatusCode, u.DisplayName AS ByName, e.BusinessDate, e.Note FROM app.ReviewRecordEvent e
            JOIN app.ReviewRecord r ON r.ReviewRecordKey = e.ReviewRecordKey JOIN app.AppUser u ON u.AppUserKey = e.ByUserKey
            WHERE r.PublicId IN @recordIds ORDER BY e.ReviewRecordEventKey
            """, args, ct);
        return new ReviewRecordParts(lines, evidence, events);
    }

    public Task<bool> AddLineAsync(ReviewScope scope, Guid recordId, string description, decimal amount, int most, CancellationToken ct) => ChangedAsync("""
        INSERT INTO app.ReviewRecordLine(ReviewRecordKey, Description, Amount, AddedByUserKey, AddedAtUtc)
        SELECT r.ReviewRecordKey, @description, @amount, @UserKey, @Now FROM app.ReviewRecord r
        WHERE r.PublicId = @recordId AND r.StatusCode IN(N'PENDING', N'REVIEWED', N'OPEN')
          AND (SELECT COUNT(*) FROM app.ReviewRecordLine l WHERE l.ReviewRecordKey = r.ReviewRecordKey AND l.RemovedAtUtc IS NULL) < @most
        """, new { recordId, description, amount, most, scope.UserKey, scope.Now }, ct);

    public Task<bool> RemoveLineAsync(ReviewScope scope, Guid recordId, Guid lineId, CancellationToken ct) => ChangedAsync("""
        UPDATE l SET RemovedByUserKey = @UserKey, RemovedAtUtc = @Now FROM app.ReviewRecordLine l JOIN app.ReviewRecord r ON r.ReviewRecordKey = l.ReviewRecordKey
        WHERE l.PublicId = @lineId AND r.PublicId = @recordId AND l.RemovedAtUtc IS NULL AND r.StatusCode IN(N'PENDING', N'REVIEWED', N'OPEN')
        """, new { recordId, lineId, scope.UserKey, scope.Now }, ct);

    public Task<bool> AddEvidenceAsync(ReviewScope scope, Guid recordId, string title, string referenceCode, int most, CancellationToken ct) => ChangedAsync("""
        INSERT INTO app.ReviewRecordEvidence(ReviewRecordKey, Title, ReferenceCode, AddedByUserKey, AddedAtUtc)
        SELECT r.ReviewRecordKey, @title, @referenceCode, @UserKey, @Now FROM app.ReviewRecord r
        WHERE r.PublicId = @recordId AND r.StatusCode IN(N'PENDING', N'REVIEWED', N'OPEN')
          AND (SELECT COUNT(*) FROM app.ReviewRecordEvidence e WHERE e.ReviewRecordKey = r.ReviewRecordKey) < @most
        """, new { recordId, title, referenceCode, most, scope.UserKey, scope.Now }, ct);
}
