namespace CampusInsights.Api.Mycroft.Capture;

/// <summary>
/// A log sequence number as the capture providers see it: an opaque 10-byte value that only orders. Nothing outside the providers builds one except through this type
/// (BP 4.1). It is shown as hex in logs and on the administrator's screens and is never a key.
/// </summary>
public readonly struct Lsn : IComparable<Lsn>, IEquatable<Lsn>
{
    public const int Length = 10;
    private readonly UInt128 _value;

    private Lsn(UInt128 value) => _value = value;

    public static Lsn Zero => new(UInt128.Zero);

    public static Lsn FromBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != Length) throw new ArgumentException($"An LSN is {Length} bytes, not {bytes.Length}.", nameof(bytes));
        UInt128 v = UInt128.Zero;
        foreach (var b in bytes) v = (v << 8) | b;
        return new Lsn(v);
    }

    public byte[] ToBytes()
    {
        var bytes = new byte[Length];
        var v = _value;
        for (var i = Length - 1; i >= 0; i--) { bytes[i] = (byte)(v & 0xFF); v >>= 8; }
        return bytes;
    }

    /// <summary>The next LSN (what <c>sys.fn_cdc_increment_lsn</c> returns for a real one).</summary>
    public Lsn Next() => new(_value + UInt128.One);

    /// <summary>The LSN just below this one (zero stays zero): where a checkpoint is put so that the next read starts exactly here.</summary>
    public Lsn Previous() => _value == UInt128.Zero ? this : new(_value - UInt128.One);

    public override string ToString() => "0x" + Convert.ToHexString(ToBytes());

    public static bool TryParse(string? text, out Lsn lsn)
    {
        lsn = Zero;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var hex = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? text[2..] : text;
        if (hex.Length != Length * 2 || !hex.All(Uri.IsHexDigit)) return false;
        lsn = FromBytes(Convert.FromHexString(hex));
        return true;
    }

    public int CompareTo(Lsn other) => _value.CompareTo(other._value);
    public bool Equals(Lsn other) => _value == other._value;
    public override bool Equals(object? obj) => obj is Lsn o && Equals(o);
    public override int GetHashCode() => _value.GetHashCode();
    public static bool operator ==(Lsn a, Lsn b) => a._value == b._value;
    public static bool operator !=(Lsn a, Lsn b) => a._value != b._value;
    public static bool operator <(Lsn a, Lsn b) => a._value < b._value;
    public static bool operator >(Lsn a, Lsn b) => a._value > b._value;
    public static bool operator <=(Lsn a, Lsn b) => a._value <= b._value;
    public static bool operator >=(Lsn a, Lsn b) => a._value >= b._value;

}
