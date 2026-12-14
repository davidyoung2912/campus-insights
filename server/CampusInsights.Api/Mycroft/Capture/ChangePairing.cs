namespace CampusInsights.Api.Mycroft.Capture;

/// <summary>An insert, a delete, or an update with both of its rows. <see cref="Row"/> is the row that carries the operation (the after row of an update).</summary>
public sealed record PairedChange(RawChange Row, RawChange? Before)
{
    public string OperationCode => Row.Operation switch
    {
        ChangeOperation.Insert => "INSERT",
        ChangeOperation.Delete => "DELETE",
        _ => "UPDATE",
    };
}

/// <summary>A row that is not part of a complete change: an after row with no before row, or a before row with no after row at the end of a finished read.</summary>
public sealed record OrphanRow(RawChange Row, string Reason);

/// <summary>The outcome of pairing one read: complete changes, orphans, and the LSN the checkpoint may move to (everything at or below it is accounted for).</summary>
public sealed record PairingResult(IReadOnlyList<PairedChange> Changes, IReadOnlyList<OrphanRow> Orphans, Lsn? ConsumedThrough);

/// <summary>
/// Joins the two rows of an update (BP 4.4, 7.2). A statement that updates several rows writes all the before rows, then all the after rows, so rows are matched by row key
/// (or by being next to each other with the same LSN when a provider has no key). When a read stopped at its row limit, an update whose second row has not been read yet is left
/// for the next read, and so is every change from that row on: the checkpoint never moves past half an update. Pure.
/// </summary>
public static class ChangePairing
{
    public const string OrphanAfter = "UPDATE_AFTER_WITHOUT_BEFORE";
    public const string OrphanBefore = "UPDATE_BEFORE_WITHOUT_AFTER";

    public static PairingResult Pair(IReadOnlyList<RawChange> rows, bool readWasLimited)
    {
        if (rows.Count == 0) return new PairingResult([], [], null);

        var partner = new int?[rows.Count]; // for a before row: the index of its after row, and the other way round
        var open = new Dictionary<long, Queue<int>>();
        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (r.Operation == ChangeOperation.UpdateBefore)
            {
                if (r.SourceRowKey != 0)
                {
                    if (!open.TryGetValue(r.SourceRowKey, out var q)) open[r.SourceRowKey] = q = new Queue<int>();
                    q.Enqueue(i);
                }
                else if (i + 1 < rows.Count && rows[i + 1].Operation == ChangeOperation.UpdateAfter && rows[i + 1].SourceRowKey == 0 && rows[i + 1].StartLsn == r.StartLsn)
                {
                    partner[i] = i + 1; partner[i + 1] = i; i++;
                }
            }
            else if (r.Operation == ChangeOperation.UpdateAfter && r.SourceRowKey != 0 && open.TryGetValue(r.SourceRowKey, out var waiting) && waiting.Count > 0)
            {
                var b = waiting.Dequeue();
                partner[b] = i; partner[i] = b;
            }
        }

        // The earliest index the checkpoint must stay at or below (rows from there on are re-read), only when the read was cut short.
        var boundary = rows.Count;
        if (readWasLimited)
        {
            for (var i = 0; i < rows.Count; i++) if (rows[i].Operation == ChangeOperation.UpdateBefore && partner[i] is null) { boundary = i; break; }
            var moved = true;
            while (moved)
            {
                moved = false;
                for (var i = 0; i < boundary; i++)
                    if (rows[i].Operation == ChangeOperation.UpdateBefore && partner[i] is int a && a >= boundary) { boundary = i; moved = true; break; }
            }
        }

        var changes = new List<PairedChange>();
        var orphans = new List<OrphanRow>();
        for (var i = 0; i < boundary; i++)
        {
            var r = rows[i];
            switch (r.Operation)
            {
                case ChangeOperation.Insert or ChangeOperation.Delete: changes.Add(new PairedChange(r, null)); break;
                case ChangeOperation.UpdateBefore when partner[i] is int a: changes.Add(new PairedChange(rows[a], r)); break;
                case ChangeOperation.UpdateBefore: orphans.Add(new OrphanRow(r, OrphanBefore)); break;
                case ChangeOperation.UpdateAfter when partner[i] is null: orphans.Add(new OrphanRow(r, OrphanAfter)); break;
            }
        }
        changes.Sort((x, y) => x.Row.StartLsn.CompareTo(y.Row.StartLsn));
        // The checkpoint is an LSN, and the next read starts just above it. When cut short at a row, it may only move to the highest LSN below that row's, because real CDC gives
        // both rows of an update the same LSN.
        Lsn? consumed = null;
        if (boundary == rows.Count) consumed = rows[^1].StartLsn;
        else for (var j = boundary - 1; j >= 0; j--) if (rows[j].StartLsn < rows[boundary].StartLsn) { consumed = rows[j].StartLsn; break; }
        return new PairingResult(changes, orphans, consumed);
    }
}
