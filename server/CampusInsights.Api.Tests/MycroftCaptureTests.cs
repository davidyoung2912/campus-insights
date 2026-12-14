using CampusInsights.Api.Mycroft;
using CampusInsights.Api.Mycroft.Capture;
using CampusInsights.Api.Mycroft.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static CampusInsights.Api.Tests.FakeCaptureProvider;

namespace CampusInsights.Api.Tests;

/// <summary>Mycroft capture (M2): the LSN type, update-mask decoding, update pairing, normalisation, the gap rule and the capture cycle over fakes (docs/kpi-fixtures.md section 46).</summary>
public class MycroftCaptureTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
    private static readonly string[] WoColumns = ["PublicId", "PropertyKey", "PriorityCode", "StatusCode"];
    private static readonly Guid WoId = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    private static readonly SourceDefinition Source = new(4, "WorkOrder", "mycroft_FactWorkOrder", "WorkOrder", "PublicId", "PropertyKey", "ACTIVE", WoColumns);

    private static Dictionary<string, object?> Values(string status = "OPEN", string priority = "CRITICAL", long property = 7, Guid? id = null) =>
        new() { ["PublicId"] = id ?? WoId, ["PropertyKey"] = property, ["PriorityCode"] = priority, ["StatusCode"] = status };

    private static RawChange Row(long lsn, ChangeOperation op, Dictionary<string, object?>? values = null, long key = 1, params string[] changed) =>
        new("mycroft_FactWorkOrder", L(lsn), L(lsn), op, changed, values ?? Values(), key, Now);

    // ---- Lsn ----

    [Fact]
    public void An_lsn_round_trips_orders_and_steps()
    {
        var a = L(255);
        Assert.Equal(10, a.ToBytes().Length);
        Assert.Equal("0x000000000000000000FF", a.ToString());
        Assert.True(Lsn.TryParse("0x000000000000000000ff", out var parsed));
        Assert.Equal(a, parsed);
        Assert.True(L(256) > a);
        Assert.Equal(L(256), a.Next());
        Assert.Equal(L(254), a.Previous());
        Assert.Equal(Lsn.Zero, Lsn.Zero.Previous());
        Assert.False(Lsn.TryParse("0x12", out _));
        Assert.False(Lsn.TryParse("zz", out _));
        Assert.Throws<ArgumentException>(() => Lsn.FromBytes(new byte[9]));
    }

    // ---- masks and rows ----

    [Fact]
    public void An_integer_mask_names_the_changed_columns_by_ordinal()
    {
        Assert.Equal(["StatusCode"], ChangeRows.Decode(WoColumns, 8));
        Assert.Equal(["PublicId", "PriorityCode"], ChangeRows.Decode(WoColumns, 5));
        Assert.Empty(ChangeRows.Decode(WoColumns, 0));
    }

    [Fact]
    public void A_byte_mask_reads_the_lowest_column_from_the_last_byte()
    {
        // 0x0A = columns 2 and 4 (bits 1 and 3), as SQL Server CDC lays the mask out.
        Assert.Equal(["PropertyKey", "StatusCode"], ChangeRows.Decode(WoColumns, new byte[] { 0x0A }));
        var nine = Enumerable.Range(1, 9).Select(i => "C" + i).ToArray();
        Assert.Equal(["C1", "C9"], ChangeRows.Decode(nine, new byte[] { 0x01, 0x01 }));
    }

    [Fact]
    public void A_recorded_row_maps_to_a_change()
    {
        IDictionary<string, object?> row = new Dictionary<string, object?>
        {
            [ChangeRows.StartLsn] = Bytes(40), [ChangeRows.SeqVal] = Bytes(40), [ChangeRows.Operation] = 4, [ChangeRows.UpdateMask] = 8, [ChangeRows.CapturedUtc] = Now, [ChangeRows.SourceKey] = 12L,
            ["PublicId"] = WoId, ["PropertyKey"] = 7L, ["PriorityCode"] = "CRITICAL", ["StatusCode"] = "ON_HOLD",
        };
        var c = ChangeRows.Map("mycroft_FactWorkOrder", WoColumns, row);
        Assert.Equal(ChangeOperation.UpdateAfter, c.Operation);
        Assert.Equal(["StatusCode"], c.ChangedColumns);
        Assert.Equal(L(40), c.StartLsn);
        Assert.Equal(12L, c.SourceRowKey);
        Assert.Equal("ON_HOLD", c.Values["StatusCode"]);
        row[ChangeRows.Operation] = 9;
        Assert.Throws<FormatException>(() => ChangeRows.Map("x", WoColumns, row));
    }

    // ---- pairing ----

    [Fact]
    public void A_statement_that_updates_several_rows_pairs_by_row_key()
    {
        // Before rows for both, then after rows for both, as the capture trigger writes them.
        var rows = new[]
        {
            Row(10, ChangeOperation.UpdateBefore, Values("OPEN"), key: 1), Row(11, ChangeOperation.UpdateBefore, Values("OPEN"), key: 2),
            Row(12, ChangeOperation.UpdateAfter, Values("ON_HOLD"), 1, "StatusCode"), Row(13, ChangeOperation.UpdateAfter, Values("ON_HOLD"), 2, "StatusCode"),
        };
        var r = ChangePairing.Pair(rows, readWasLimited: false);
        Assert.Equal(2, r.Changes.Count);
        Assert.All(r.Changes, c => Assert.Equal("UPDATE", c.OperationCode));
        Assert.Equal([L(12), L(13)], r.Changes.Select(c => c.Row.StartLsn));
        Assert.Equal(L(10), r.Changes[0].Before!.StartLsn);
        Assert.Empty(r.Orphans);
        Assert.Equal(L(13), r.ConsumedThrough);
    }

    [Fact]
    public void A_limited_read_never_moves_the_checkpoint_past_half_an_update()
    {
        // The read stopped after the before rows: nothing from the first before row on is consumed.
        var rows = new[] { Row(5, ChangeOperation.Insert, key: 9), Row(10, ChangeOperation.UpdateBefore, key: 1), Row(11, ChangeOperation.UpdateBefore, key: 2) };
        var r = ChangePairing.Pair(rows, readWasLimited: true);
        Assert.Single(r.Changes);
        Assert.Equal("INSERT", r.Changes[0].OperationCode);
        Assert.Equal(L(5), r.ConsumedThrough);
        Assert.Empty(r.Orphans);
    }

    [Fact]
    public void A_pair_that_straddles_the_cut_is_left_for_the_next_read()
    {
        // Row 1's pair is complete but row 2's after row is beyond the cut; row 1 must wait too only if it is after row 2's before row.
        var rows = new[]
        {
            Row(10, ChangeOperation.UpdateBefore, key: 1), Row(11, ChangeOperation.UpdateBefore, key: 2), Row(12, ChangeOperation.UpdateBefore, key: 3), Row(13, ChangeOperation.UpdateAfter, null, 1, "StatusCode"),
        };
        var r = ChangePairing.Pair(rows, readWasLimited: true);
        Assert.Empty(r.Changes);
        Assert.Null(r.ConsumedThrough);
    }

    [Fact]
    public void A_finished_read_turns_a_lone_update_row_into_an_orphan()
    {
        var r = ChangePairing.Pair([Row(10, ChangeOperation.UpdateAfter, null, 1, "StatusCode")], readWasLimited: false);
        Assert.Empty(r.Changes);
        Assert.Equal(ChangePairing.OrphanAfter, Assert.Single(r.Orphans).Reason);
        Assert.Equal(L(10), r.ConsumedThrough);
    }

    [Fact]
    public void Real_cdc_rows_without_a_key_pair_by_sharing_an_lsn()
    {
        RawChange R(ChangeOperation op, string status) => new("i", L(20), op == ChangeOperation.UpdateBefore ? L(20) : L(20).Next(), op, op == ChangeOperation.UpdateAfter ? new[] { "StatusCode" } : Array.Empty<string>(), Values(status), 0, Now);
        var r = ChangePairing.Pair([R(ChangeOperation.UpdateBefore, "OPEN"), R(ChangeOperation.UpdateAfter, "ON_HOLD")], false);
        var c = Assert.Single(r.Changes);
        Assert.Equal("OPEN", c.Before!.Values["StatusCode"]);
        Assert.Equal("ON_HOLD", c.Row.Values["StatusCode"]);
    }

    // ---- normalising ----

    [Fact]
    public void An_update_becomes_one_event_with_its_business_identity_and_changed_columns()
    {
        var change = new PairedChange(Row(12, ChangeOperation.UpdateAfter, Values("ON_HOLD"), 1, "StatusCode"), Row(11, ChangeOperation.UpdateBefore));
        var n = EventNormalizer.Normalize(Source, change);
        Assert.Null(n.Quarantine);
        var e = n.Event!;
        Assert.Equal("SourceRowChanged", e.CategoryCode);
        Assert.Equal("WorkOrder.Updated", e.TypeCode);
        Assert.Equal("UPDATE", e.OperationCode);
        Assert.Equal("StatusCode", e.ChangedColumns);
        Assert.Equal(WoId, e.EntityPublicId);
        Assert.Null(e.EntityCode);
        Assert.Equal(7L, e.PropertyKey);
        Assert.Equal(32, e.IdempotencyHash.Length);
    }

    [Theory]
    [InlineData(ChangeOperation.Insert, "INSERT", "Inserted")]
    [InlineData(ChangeOperation.Delete, "DELETE", "Deleted")]
    public void Inserts_and_deletes_are_one_event_each(ChangeOperation op, string code, string verb)
    {
        var e = EventNormalizer.Normalize(Source, new PairedChange(Row(3, op), null)).Event!;
        Assert.Equal(code, e.OperationCode);
        Assert.Equal("WorkOrder." + verb, e.TypeCode);
        Assert.Null(e.ChangedColumns);
    }

    [Fact]
    public void The_idempotency_key_depends_on_the_position_not_the_time()
    {
        var a = EventNormalizer.Idempotency("i", L(5), L(5), "UPDATE", 1);
        Assert.Equal(a, EventNormalizer.Idempotency("i", L(5), L(5), "UPDATE", 1));
        Assert.NotEqual(a, EventNormalizer.Idempotency("i", L(6), L(6), "UPDATE", 1));
        Assert.NotEqual(a, EventNormalizer.Idempotency("j", L(5), L(5), "UPDATE", 1));
    }

    [Fact]
    public void A_row_that_does_not_match_the_registry_is_quarantined_not_guessed_at()
    {
        var odd = Values(); odd["Surprise"] = "x";
        Assert.Equal(EventNormalizer.ReasonSchemaDrift, EventNormalizer.Normalize(Source, new PairedChange(Row(3, ChangeOperation.Insert, odd), null)).Quarantine!.ReasonCode);

        var noId = Values(); noId["PublicId"] = null;
        Assert.Equal(EventNormalizer.ReasonMissingEntity, EventNormalizer.Normalize(Source, new PairedChange(Row(3, ChangeOperation.Insert, noId), null)).Quarantine!.ReasonCode);

        var noProperty = Values(); noProperty["PropertyKey"] = null;
        Assert.Equal(EventNormalizer.ReasonMissingScope, EventNormalizer.Normalize(Source, new PairedChange(Row(3, ChangeOperation.Insert, noProperty), null)).Quarantine!.ReasonCode);
    }

    [Fact]
    public void A_business_code_source_uses_the_code_column()
    {
        var app = new SourceDefinition(1, "FactApplication", "mycroft_FactApplication", "Application", "ApplicationCode", "PropertyKey", "ACTIVE", ["ApplicationCode", "PropertyKey", "CurrentStageCode"]);
        var values = new Dictionary<string, object?> { ["ApplicationCode"] = "APP-0042", ["PropertyKey"] = 3L, ["CurrentStageCode"] = "TOUR" };
        var e = EventNormalizer.Normalize(app, new PairedChange(new RawChange("mycroft_FactApplication", L(1), L(1), ChangeOperation.Insert, [], values, 5, Now), null)).Event!;
        Assert.Equal("APP-0042", e.EntityCode);
        Assert.Null(e.EntityPublicId);
    }

    [Fact]
    public void Drift_names_what_differs_and_ignores_order()
    {
        Assert.Null(EventNormalizer.Drift(Source, ["StatusCode", "PublicId", "PropertyKey", "PriorityCode"]));
        var text = EventNormalizer.Drift(Source, ["PublicId", "PropertyKey", "PriorityCode", "Summary"])!;
        Assert.Contains("Summary", text);
        Assert.Contains("StatusCode", text);
    }

    // ---- the plan for a source ----

    [Fact]
    public void The_plan_reads_idles_or_reports_a_gap()
    {
        var window = new CaptureWindow(L(10), L(50), null);
        Assert.Equal(CaptureAction.Read, CaptureRules.Plan(L(20), window).Action);
        Assert.Equal(L(21), CaptureRules.Plan(L(20), window).From);
        Assert.Equal(CaptureAction.Idle, CaptureRules.Plan(L(50), window).Action);
        Assert.Equal(CaptureAction.Read, CaptureRules.Plan(L(9), window).Action); // exactly at the low end: nothing was lost
        var gap = CaptureRules.Plan(L(5), window);
        Assert.Equal(CaptureAction.Gap, gap.Action);
        Assert.Equal(L(10), gap.From);
        Assert.Equal(CaptureAction.Gap, CaptureRules.Plan(L(80), window).Action); // ahead of the capture: it was rebuilt
    }

    // ---- hosting rules ----

    [Fact]
    public void A_failing_stage_backs_off_and_a_success_resets_it()
    {
        var poll = TimeSpan.FromSeconds(2);
        Assert.Equal(poll, StageBackoff.Delay(poll, 0));
        Assert.Equal(TimeSpan.FromSeconds(4), StageBackoff.Delay(poll, 1));
        Assert.Equal(TimeSpan.FromSeconds(8), StageBackoff.Delay(poll, 2));
        Assert.Equal(StageBackoff.Ceiling, StageBackoff.Delay(poll, 20));
    }

    [Fact]
    public void A_worker_is_running_failing_or_stale()
    {
        Assert.Equal(MycroftHealth.Running, MycroftHealth.WorkerState(Now.AddSeconds(-3), null, Now));
        Assert.Equal(MycroftHealth.Running, MycroftHealth.WorkerState(Now.AddSeconds(-3), Now.AddMinutes(-10), Now));
        Assert.Equal(MycroftHealth.Failing, MycroftHealth.WorkerState(Now.AddSeconds(-3), Now.AddSeconds(-3), Now));
        Assert.Equal(MycroftHealth.Stale, MycroftHealth.WorkerState(Now.AddMinutes(-5), null, Now));
    }

    [Fact]
    public void Provider_labels_say_what_is_running()
    {
        Assert.Contains("Simulated", CaptureProviders.SimulatedBadge);
        Assert.Contains("not yet verified", CaptureProviders.CdcUnverified);
        Assert.True(new CaptureOptions().IsSimulated);
        Assert.Equal(CaptureProviders.SqlCdc, new CaptureOptions { Provider = "Cdc" }.ProviderCode);
    }

    // ---- the cycle over fakes ----

    private sealed class FixedClock : CampusInsights.Api.Domain.IClock { public DateTime UtcNow => Now; }

    private static (CaptureCycle cycle, FakeCaptureProvider provider, FakeCaptureStore store, FakeHostStore host) Build(int batch = 500, long checkpoint = 10)
    {
        var provider = new FakeCaptureProvider("mycroft_FactWorkOrder", WoColumns) { Min = L(1), Max = L(100) };
        var store = new FakeCaptureStore(Source) { Checkpoint = new CheckpointState(L(checkpoint), "OK", null, 0, Now, null) };
        var host = new FakeHostStore();
        var options = Options.Create(new MycroftOptions { Capture = new CaptureOptions { BatchSize = batch } });
        return (new CaptureCycle(provider, store, host, new FixedClock(), options, NullLogger<CaptureCycle>.Instance), provider, store, host);
    }

    [Fact]
    public async Task A_cycle_turns_changes_into_events_and_moves_the_checkpoint()
    {
        var (cycle, provider, store, _) = Build();
        provider.Rows.Add(Row(20, ChangeOperation.Insert, Values(id: Guid.NewGuid()), key: 1));
        provider.Rows.Add(Row(30, ChangeOperation.UpdateBefore, Values("OPEN"), key: 2));
        provider.Rows.Add(Row(31, ChangeOperation.UpdateAfter, Values("ON_HOLD"), 2, "StatusCode"));
        var result = await cycle.RunAsync("holder", default);
        Assert.Equal(2, result.EventsAccepted);
        Assert.Equal(2, store.Inbox.Count);
        Assert.Equal(L(100), store.Checkpoint!.Last); // a finished read moves to the end of the window
    }

    [Fact]
    public async Task Reading_the_same_changes_again_adds_no_second_event()
    {
        var (cycle, provider, store, _) = Build();
        provider.Rows.Add(Row(20, ChangeOperation.Insert, Values(id: WoId), key: 1));
        await cycle.RunAsync("h", default);
        store.Checkpoint = new CheckpointState(L(10), "OK", null, 0, Now, null); // a restart between persisting and checkpointing: the same range is read again
        var again = await cycle.RunAsync("h", default);
        Assert.Equal(0, again.EventsAccepted);
        Assert.Single(store.Inbox);
    }

    [Fact]
    public async Task A_burst_larger_than_a_batch_is_read_in_pieces_without_loss_or_duplicates()
    {
        var (cycle, provider, store, _) = Build(batch: 10);
        for (var i = 0; i < 95; i++) provider.Rows.Add(Row(11 + i, ChangeOperation.Insert, Values(id: Guid.NewGuid()), key: i + 1));
        var result = await cycle.RunAsync("h", default);
        Assert.Equal(90, result.EventsAccepted); // 90 rows within the window of 100; rows above it are not yet readable
        Assert.Equal(90, store.Inbox.Count);
        Assert.True(provider.Reads >= 9);
        Assert.Equal(L(100), store.Checkpoint!.Last);
    }

    [Fact]
    public async Task A_cut_between_two_rows_of_an_update_is_never_split()
    {
        var (cycle, provider, store, _) = Build(batch: 3);
        provider.Rows.Add(Row(11, ChangeOperation.Insert, Values(id: Guid.NewGuid()), key: 1));
        provider.Rows.Add(Row(12, ChangeOperation.UpdateBefore, Values("OPEN"), key: 2));
        provider.Rows.Add(Row(13, ChangeOperation.UpdateBefore, Values("OPEN"), key: 3));
        provider.Rows.Add(Row(14, ChangeOperation.UpdateAfter, Values("ON_HOLD"), 2, "StatusCode"));
        provider.Rows.Add(Row(15, ChangeOperation.UpdateAfter, Values("ON_HOLD"), 3, "StatusCode"));
        var result = await cycle.RunAsync("h", default);
        Assert.Equal(3, result.EventsAccepted);
        Assert.Empty(store.Quarantined);
        Assert.Equal(["INSERT", "UPDATE", "UPDATE"], store.Inbox.Values.OrderBy(e => e.StartLsn).Select(e => e.OperationCode));
    }

    [Fact]
    public async Task Changes_removed_by_cleanup_before_they_were_read_are_a_gap_and_say_so()
    {
        var (cycle, provider, store, _) = Build(checkpoint: 5);
        provider.Min = L(40);
        provider.Rows.Add(Row(50, ChangeOperation.Insert, Values(id: Guid.NewGuid()), key: 1));
        var result = await cycle.RunAsync("h", default);
        Assert.Equal(1, result.Gaps);
        Assert.Equal("HISTORY_INCOMPLETE", store.State);
        Assert.Equal("GAP", store.Checkpoint!.StatusCode);
        Assert.Equal(1, result.EventsAccepted); // reading resumes from what is still held
    }

    [Fact]
    public async Task A_capture_instance_that_no_longer_matches_the_registry_is_quarantined_and_skipped()
    {
        var (cycle, provider, store, _) = Build();
        provider.Columns = [.. WoColumns, "Summary"];
        provider.Rows.Add(Row(20, ChangeOperation.Insert, Values(id: Guid.NewGuid()), key: 1));
        var result = await cycle.RunAsync("h", default);
        Assert.Equal("SCHEMA_DRIFT", store.State);
        Assert.Equal(EventNormalizer.ReasonSchemaDrift, Assert.Single(store.Quarantined).ReasonCode);
        Assert.Empty(store.Inbox);
        Assert.Equal(1, result.Skipped);
        await cycle.RunAsync("h", default);
        Assert.Single(store.Quarantined); // quarantined once, not on every cycle
    }

    [Fact]
    public async Task A_source_another_instance_holds_the_lease_for_is_left_alone()
    {
        var (cycle, provider, store, host) = Build();
        host.GrantLease = false;
        provider.Rows.Add(Row(20, ChangeOperation.Insert, Values(id: Guid.NewGuid()), key: 1));
        var result = await cycle.RunAsync("h", default);
        Assert.Equal(0, result.EventsAccepted);
        Assert.Equal(1, result.Skipped);
        Assert.Empty(store.Inbox);
    }

    [Fact]
    public async Task A_row_that_cannot_be_normalised_is_quarantined_and_the_rest_still_arrive()
    {
        var (cycle, provider, store, _) = Build();
        var bad = Values(); bad["PublicId"] = null;
        provider.Rows.Add(Row(20, ChangeOperation.Insert, bad, key: 1));
        provider.Rows.Add(Row(21, ChangeOperation.Insert, Values(id: Guid.NewGuid()), key: 2));
        var result = await cycle.RunAsync("h", default);
        Assert.Equal(1, result.EventsAccepted);
        Assert.Equal(1, result.Quarantined);
        Assert.Equal(L(100), store.Checkpoint!.Last);
    }

    [Fact]
    public async Task A_paused_source_is_not_read()
    {
        var (cycle, provider, store, _) = Build();
        store.State = "PAUSED";
        provider.Rows.Add(Row(20, ChangeOperation.Insert, Values(id: Guid.NewGuid()), key: 1));
        Assert.Equal(1, (await cycle.RunAsync("h", default)).Skipped);
        Assert.Empty(store.Inbox);
    }
}
