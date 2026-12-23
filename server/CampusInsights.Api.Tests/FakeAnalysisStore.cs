using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>Saved analyses in memory, with the same visibility rules as the SQL store.</summary>
public sealed class FakeAnalysisStore : IAnalysisStore
{
    private readonly List<(long User, AnalysisRow Row)> _rows = [];

    private static AnalysisRow For(long userKey, (long User, AnalysisRow Row) r) => r.Row with { Mine = r.User == userKey };

    public Task<IReadOnlyList<AnalysisRow>> ListAsync(long userKey, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<AnalysisRow>>(_rows.Where(r => r.User == userKey || r.Row.Visibility == "STARTER").Select(r => For(userKey, r)).ToList());

    public Task<AnalysisRow?> FindAsync(long userKey, Guid id, CancellationToken ct) =>
        Task.FromResult(_rows.Where(r => r.Row.AnalysisId == id && (r.User == userKey || r.Row.Visibility != "PERSONAL")).Select(r => For(userKey, r)).FirstOrDefault());

    public Task<int> CountAsync(long userKey, CancellationToken ct) => Task.FromResult(_rows.Count(r => r.User == userKey));

    public Task<Guid> AddAsync(long userKey, AnalysisContent content, DateTime nowUtc, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        _rows.Add((userKey, new(id, content.Name, content.Kind, content.Visibility, content.Address, content.StepsJson, "Someone", false, nowUtc)));
        return Task.FromResult(id);
    }

    public Task<bool> UpdateAsync(long userKey, Guid id, AnalysisContent content, DateTime nowUtc, CancellationToken ct)
    {
        var at = _rows.FindIndex(r => r.User == userKey && r.Row.AnalysisId == id);
        if (at >= 0) _rows[at] = (userKey, new(id, content.Name, content.Kind, content.Visibility, content.Address, content.StepsJson, "Someone", false, nowUtc));
        return Task.FromResult(at >= 0);
    }

    public Task<bool> DeleteAsync(long userKey, Guid id, CancellationToken ct) => Task.FromResult(_rows.RemoveAll(r => r.User == userKey && r.Row.AnalysisId == id) > 0);
}
