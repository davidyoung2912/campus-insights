using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>A retried create with the same Idempotency-Key runs once; no key, or a different key, runs every time.</summary>
public class IdempotencyGuardTests
{
    private sealed class MovableClock(DateTime now) : IClock
    {
        public DateTime UtcNow { get; set; } = now;
    }

    private static readonly DateTime T0 = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task A_repeat_with_the_same_key_returns_the_first_result_and_does_not_run_again()
    {
        var guard = new IdempotencyGuard(new MovableClock(T0));
        var runs = 0;
        Task<string> Run() { runs++; return Task.FromResult($"result-{runs}"); }
        var first = await guard.RunAsync(1, "createAction", "key-12345678", Run);
        var second = await guard.RunAsync(1, "createAction", "key-12345678", Run);
        Assert.Equal("result-1", first);
        Assert.Equal(first, second);
        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task No_key_a_different_key_user_or_operation_each_run()
    {
        var guard = new IdempotencyGuard(new MovableClock(T0));
        var runs = 0;
        Task<string> Run() => Task.FromResult($"r{++runs}");
        await guard.RunAsync(1, "createAction", null, Run);
        await guard.RunAsync(1, "createAction", null, Run);
        await guard.RunAsync(1, "createAction", "key-aaaaaaaa", Run);
        await guard.RunAsync(1, "createAction", "key-bbbbbbbb", Run);
        await guard.RunAsync(2, "createAction", "key-aaaaaaaa", Run);
        await guard.RunAsync(1, "createException", "key-aaaaaaaa", Run);
        Assert.Equal(6, runs);
    }

    [Fact]
    public async Task A_failed_first_attempt_can_be_retried_and_a_key_expires()
    {
        var clock = new MovableClock(T0);
        var guard = new IdempotencyGuard(clock);
        var runs = 0;
        await Assert.ThrowsAsync<InvalidOperationException>(() => guard.RunAsync<string>(1, "op", "key-12345678", () => throw new InvalidOperationException()));
        Assert.Equal("ok", await guard.RunAsync(1, "op", "key-12345678", () => { runs++; return Task.FromResult("ok"); }));
        clock.UtcNow = T0 + IdempotencyGuard.Window + TimeSpan.FromSeconds(1);
        await guard.RunAsync(1, "op", "key-12345678", () => { runs++; return Task.FromResult("ok"); });
        Assert.Equal(2, runs);
    }

    [Fact]
    public async Task A_malformed_key_is_a_validation_error()
    {
        var guard = new IdempotencyGuard(new MovableClock(T0));
        var ex = await Assert.ThrowsAsync<ApiException>(() => guard.RunAsync(1, "op", "short", () => Task.FromResult("x")));
        Assert.Equal(400, ex.Status);
    }
}
