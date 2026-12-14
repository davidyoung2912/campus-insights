namespace CampusInsights.Api.Mycroft.Capture;

/// <summary>
/// Turns the rows both providers read (a dictionary per row) into <see cref="RawChange"/> and decodes update masks. Pure, so it is unit tested against recorded rows
/// (the real CDC provider cannot be exercised on the demonstration host; see M15).
/// </summary>
public static class ChangeRows
{
    public const string StartLsn = "__$start_lsn";
    public const string SeqVal = "__$seqval";
    public const string Operation = "__$operation";
    public const string UpdateMask = "__$update_mask";
    public const string CapturedUtc = "__$captured_utc";
    public const string SourceKey = "__$source_key";

    /// <summary>Columns marked in an integer mask. Bit n (from 0) is the captured column with ordinal n + 1, as <c>cdcsim.fn_is_bit_set</c> reads it.</summary>
    public static IReadOnlyList<string> Decode(IReadOnlyList<string> columnsInOrder, int mask)
    {
        var names = new List<string>();
        for (var i = 0; i < columnsInOrder.Count && i < 31; i++) if ((mask & (1 << i)) != 0) names.Add(columnsInOrder[i]);
        return names;
    }

    /// <summary>Columns marked in a byte mask, the way SQL Server CDC returns it: the lowest column is bit 0 of the last byte.</summary>
    public static IReadOnlyList<string> Decode(IReadOnlyList<string> columnsInOrder, ReadOnlySpan<byte> mask)
    {
        var names = new List<string>();
        for (var i = 0; i < columnsInOrder.Count; i++)
        {
            var byteIndex = mask.Length - 1 - (i / 8);
            if (byteIndex >= 0 && (mask[byteIndex] & (1 << (i % 8))) != 0) names.Add(columnsInOrder[i]);
        }
        return names;
    }

    /// <summary>Maps one row. A row with no LSN or an operation outside 1 to 4 is not a change and throws <see cref="FormatException"/>.</summary>
    public static RawChange Map(string instance, IReadOnlyList<string> columnsInOrder, IDictionary<string, object?> row)
    {
        var start = Lsn.FromBytes(Bytes(row, StartLsn));
        var seq = row.ContainsKey(SeqVal) ? Lsn.FromBytes(Bytes(row, SeqVal)) : start;
        var op = Convert.ToInt32(row[Operation]);
        if (op is < 1 or > 4) throw new FormatException($"Unknown change operation {op}.");
        IReadOnlyList<string> changed = [];
        if (op is 3 or 4 && row.TryGetValue(UpdateMask, out var m))
            changed = m switch { byte[] b => Decode(columnsInOrder, b), null or DBNull => Array.Empty<string>(), _ => Decode(columnsInOrder, Convert.ToInt32(m)) };
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var c in columnsInOrder) if (row.TryGetValue(c, out var v)) values[c] = v is DBNull ? null : v;
        var captured = row.TryGetValue(CapturedUtc, out var t) && t is DateTime dt ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : DateTime.UtcNow;
        var key = row.TryGetValue(SourceKey, out var k) && k is not null and not DBNull ? Convert.ToInt64(k) : 0L;
        return new RawChange(instance, start, seq, (ChangeOperation)op, changed, values, key, captured);
    }

    private static byte[] Bytes(IDictionary<string, object?> row, string name) =>
        row.TryGetValue(name, out var v) && v is byte[] b ? b : throw new FormatException($"Column {name} is missing or not binary.");
}
