using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Live;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace CampusInsights.Api.Tests;

public sealed class FakeCommChangeStore : ICommChangeStore
{
    public List<(long UserKey, CommChange Row)> Rows { get; } = [];
    private long next;

    public CommChange Add(long userKey, Guid userId, Guid? subjectId)
    {
        var row = new CommChange { Key = ++next, UserId = userId, Kind = LiveFeed.Notice, SubjectId = subjectId, CreatedAtUtc = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc) };
        Rows.Add((userKey, row));
        return row;
    }

    public Task<long> HeadAsync(CancellationToken ct) => Task.FromResult(Rows.Count == 0 ? 0L : Rows.Max(r => r.Row.Key));

    public Task<IReadOnlyList<CommChange>> AfterAsync(long afterKey, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CommChange>>(Rows.Where(r => r.Row.Key > afterKey).Take(limit).Select(r => r.Row).ToList());

    public Task<IReadOnlyList<CommChange>> ForUserAsync(long userKey, long afterKey, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CommChange>>(Rows.Where(r => r.UserKey == userKey && r.Row.Key > afterKey).Take(limit).Select(r => r.Row).ToList());
}

public class LiveCursorTests
{
    [Theory]
    [InlineData(0L)]
    [InlineData(987_654_321L)]
    public void A_cursor_round_trips_and_does_not_look_like_a_number(long position)
    {
        var cursor = LiveCursor.Encode(position);
        Assert.True(LiveCursor.TryDecode(cursor, out var back));
        Assert.Equal(position, back);
        Assert.False(long.TryParse(cursor, out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("42")]
    [InlineData("not a cursor")]
    public void A_value_the_server_did_not_issue_is_refused(string? cursor) => Assert.False(LiveCursor.TryDecode(cursor, out _));

    [Fact]
    public void A_mycroft_cursor_is_refused() => Assert.False(LiveCursor.TryDecode(CampusInsights.Api.Mycroft.Live.ChangeCursor.Encode(5), out _));
}

/// <summary>The hub and the cursor for staff and for a constituent account (LIV-01..03).</summary>
public class LiveHubApiTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public LiveHubApiTests(ApiFactory factory)
    {
        _factory = factory;
        _factory.CommChanges.Rows.Clear();
    }

    private async Task<(HttpClient Http, string Token)> As(string who)
    {
        var c = _factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (c, token);
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();

    private HubConnection Connect(string token) => new HubConnectionBuilder()
        .WithUrl(new Uri(_factory.Server.BaseAddress, LiveHub.Path), o =>
        {
            o.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
            o.Transports = HttpTransportType.LongPolling;
            o.AccessTokenProvider = () => Task.FromResult<string?>(token);
        }).Build();

    [Theory]
    [InlineData("demo.facilities")]
    [InlineData("demo.family.supporter")]
    public async Task The_cursor_gives_a_person_only_their_own_changes(string who)
    {
        var (http, _) = await As(who);
        var start = await Data(await http.GetAsync("/api/v1/me/changes"));
        Assert.Empty(start.GetProperty("items").EnumerateArray());

        var me = _factory.Users.Get(who);
        var other = _factory.Users.Get("demo.coo");
        var mine = Guid.NewGuid();
        _factory.CommChanges.Add(other.Id, other.PublicId, Guid.NewGuid());
        _factory.CommChanges.Add(me.Id, me.PublicId, mine);

        var cursor = start.GetProperty("cursor").GetString()!;
        var next = await Data(await http.GetAsync($"/api/v1/me/changes?after={cursor}"));
        Assert.Equal(mine, Assert.Single(next.GetProperty("items").EnumerateArray()).GetProperty("subjectId").GetGuid());
        Assert.False(next.GetProperty("more").GetBoolean());
        var after = await Data(await http.GetAsync($"/api/v1/me/changes?after={next.GetProperty("cursor").GetString()}"));
        Assert.Empty(after.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task A_cursor_needs_a_sign_in_and_must_be_one_the_server_issued()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient().GetAsync("/api/v1/me/changes")).StatusCode);
        var (http, _) = await As("demo.facilities");
        Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync("/api/v1/me/changes?after=42")).StatusCode);
    }

    [Theory]
    [InlineData("demo.facilities")]
    [InlineData("demo.family.supporter")]
    public async Task A_hint_reaches_the_person_it_is_for_and_nobody_else(string who)
    {
        var (_, myToken) = await As(who);
        var (_, otherToken) = await As("demo.coo");
        await using var mine = Connect(myToken);
        await using var theirs = Connect(otherToken);
        var received = new TaskCompletionSource<LiveHint>(TaskCreationOptions.RunContinuationsAsynchronously);
        var wrongPerson = 0;
        mine.On<LiveHint>(LiveFeed.Changed, h => received.TrySetResult(h));
        theirs.On<LiveHint>(LiveFeed.Changed, _ => Interlocked.Increment(ref wrongPerson));
        await mine.StartAsync();
        await theirs.StartAsync();

        var me = _factory.Users.Get(who);
        var subject = Guid.NewGuid();
        var row = _factory.CommChanges.Add(me.Id, me.PublicId, subject);
        await LiveHintPusher.PushAsync(_factory.Services.GetRequiredService<IHubContext<LiveHub>>(), [row], default);

        var hint = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(new LiveHint(LiveFeed.Notice, subject), hint);
        Assert.Equal(0, wrongPerson);
    }
}
