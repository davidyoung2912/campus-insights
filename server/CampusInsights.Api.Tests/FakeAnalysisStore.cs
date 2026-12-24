using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>Saved analyses in memory, with the same visibility rules as the SQL store.</summary>
public sealed class FakeAnalysisStore : IAnalysisStore
{
    private readonly List<(long User, AnalysisRow Row)> _rows = [];

    private readonly List<(Guid Id, AnalysisVersionRow Row)> _versions = [];

    private static bool TeamOf(AnalysisRow row, string[] roles) => row.Visibility == "TEAM" && roles.Contains(row.TeamRoleCode);

    private static AnalysisRow For(long userKey, (long User, AnalysisRow Row) r) => r.Row with { Mine = r.User == userKey };

    public Task<IReadOnlyList<AnalysisRow>> ListAsync(long userKey, string[] roles, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<AnalysisRow>>(_rows.Where(r => r.User == userKey || r.Row.Visibility == "STARTER" || TeamOf(r.Row, roles)).Select(r => For(userKey, r)).ToList());

    public Task<AnalysisRow?> FindAsync(long userKey, string[] roles, Guid id, CancellationToken ct) =>
        Task.FromResult(_rows.Where(r => r.Row.AnalysisId == id && (r.User == userKey || r.Row.Visibility is "SHARED" or "STARTER" || TeamOf(r.Row, roles))).Select(r => For(userKey, r)).FirstOrDefault());

    public Task<IReadOnlyList<AnalysisVersionRow>> VersionsAsync(long userKey, Guid id, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<AnalysisVersionRow>>(_rows.Any(r => r.User == userKey && r.Row.AnalysisId == id)
            ? _versions.Where(v => v.Id == id).Select(v => v.Row).OrderByDescending(v => v.VersionNumber).ToList() : []);

    public Task<int> CountAsync(long userKey, CancellationToken ct) => Task.FromResult(_rows.Count(r => r.User == userKey));

    public Task<Guid> AddAsync(long userKey, AnalysisContent content, DateTime nowUtc, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        _rows.Add((userKey, new(id, content.Name, content.Kind, content.Visibility, content.Address, content.StepsJson, "Someone", false, nowUtc, content.Description, content.IntendedUse, content.Notes, content.TeamRoleCode)));
        return Task.FromResult(id);
    }

    public Task<bool> UpdateAsync(long userKey, Guid id, AnalysisContent content, DateTime nowUtc, CancellationToken ct)
    {
        var at = _rows.FindIndex(r => r.User == userKey && r.Row.AnalysisId == id);
        if (at < 0) return Task.FromResult(false);
        var was = _rows[at].Row;
        if (was.Address != content.Address || was.StepsJson != content.StepsJson)
            _versions.Add((id, new(_versions.Count(v => v.Id == id) + 1, was.Address, was.StepsJson, nowUtc)));
        _rows[at] = (userKey, new(id, content.Name, content.Kind, content.Visibility, content.Address, content.StepsJson, "Someone", false, nowUtc, content.Description, content.IntendedUse, content.Notes, content.TeamRoleCode));
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(long userKey, Guid id, CancellationToken ct) => Task.FromResult(_rows.RemoveAll(r => r.User == userKey && r.Row.AnalysisId == id) > 0);
}
