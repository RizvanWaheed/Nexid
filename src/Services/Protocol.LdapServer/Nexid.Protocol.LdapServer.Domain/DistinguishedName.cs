using System.Text;

namespace Nexid.Protocol.LdapServer.Domain;

/// <summary>RFC 4514 distinguished name (leaf RDN first). Multi-valued RDNs and #hex values are not supported.</summary>
public sealed class DistinguishedName : IEquatable<DistinguishedName>
{
    public static readonly DistinguishedName Root = new([]);

    private DistinguishedName(IReadOnlyList<Rdn> rdns)
    {
        Rdns = rdns;
        Normalized = string.Join(",", rdns.Select(r => r.Normalized));
    }

    public IReadOnlyList<Rdn> Rdns { get; }
    public string Normalized { get; }
    public int Depth => Rdns.Count;
    public bool IsRoot => Rdns.Count == 0;
    public DistinguishedName? Parent => IsRoot ? null : new DistinguishedName(Rdns.Skip(1).ToList());

    public DistinguishedName Child(string type, string value) => new([new Rdn(type, value), .. Rdns]);

    /// <summary>True when this DN equals <paramref name="ancestor"/> or lies below it.</summary>
    public bool IsWithin(DistinguishedName ancestor) =>
        Depth >= ancestor.Depth && Rdns.Skip(Depth - ancestor.Depth).Select(r => r.Normalized).SequenceEqual(ancestor.Rdns.Select(r => r.Normalized));

    public static DistinguishedName Parse(string value) =>
        TryParse(value, out var dn) ? dn : throw new FormatException($"Invalid distinguished name '{value}'.");

    public static bool TryParse(string? value, out DistinguishedName dn)
    {
        dn = Root;
        if (string.IsNullOrWhiteSpace(value)) return true;
        if (value.Length > 4096) return false;
        var rdns = new List<Rdn>();
        var type = new StringBuilder();
        var val = new StringBuilder();
        var inValue = false;
        var lastSignificant = 0; // length of val up to the last escaped/non-space char (trailing-space trimming)
        var bytes = new List<byte>();

        void FlushBytes()
        {
            if (bytes.Count == 0) return;
            val.Append(Encoding.UTF8.GetString(bytes.ToArray()));
            bytes.Clear();
            lastSignificant = val.Length;
        }

        bool Complete()
        {
            FlushBytes();
            var t = type.ToString().Trim();
            if (t.Length == 0 || !inValue || t.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '.'))) return false;
            var v = val.ToString(0, lastSignificant).TrimStart();
            if (v.StartsWith('#')) return false;
            rdns.Add(new Rdn(t, v));
            type.Clear();
            val.Clear();
            inValue = false;
            lastSignificant = 0;
            return true;
        }

        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (!inValue)
            {
                if (c == '=') inValue = true;
                else if (c is ',' or ';' or '+') return false;
                else type.Append(c);
                continue;
            }
            if (c == '\\')
            {
                if (i + 1 >= value.Length) return false;
                var n = value[i + 1];
                if (Uri.IsHexDigit(n))
                {
                    if (i + 2 >= value.Length || !Uri.IsHexDigit(value[i + 2])) return false;
                    bytes.Add(Convert.ToByte(value.Substring(i + 1, 2), 16));
                    i += 2;
                    continue;
                }
                FlushBytes();
                val.Append(n);
                lastSignificant = val.Length;
                i++;
                continue;
            }
            FlushBytes();
            if (c is ',' or ';')
            {
                if (!Complete()) return false;
                continue;
            }
            if (c == '+') return false; // multi-valued RDN
            if (c == '=' || c == '"') return false;
            if (val.Length == 0 && c == ' ') continue;
            val.Append(c);
            if (c != ' ') lastSignificant = val.Length;
        }
        if (!Complete()) return false;
        dn = new DistinguishedName(rdns);
        return true;
    }

    public override string ToString() => string.Join(",", Rdns.Select(r => r.ToString()));
    public bool Equals(DistinguishedName? other) => other is not null && Normalized == other.Normalized;
    public override bool Equals(object? obj) => Equals(obj as DistinguishedName);
    public override int GetHashCode() => Normalized.GetHashCode(StringComparison.Ordinal);
}
