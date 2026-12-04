using System.Text;

namespace Nexid.Protocol.LdapServer.Domain;

/// <summary>A single-valued relative distinguished name (type=value).</summary>
public sealed record Rdn(string Type, string Value)
{
    /// <summary>Comparison form: lower-case type and value, insignificant spaces removed.</summary>
    public string Normalized => Type.ToLowerInvariant() + "=" + Escape(string.Join(' ', Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant());

    public override string ToString() => Type + "=" + Escape(Value);

    /// <summary>RFC 4514 §2.4 escaping.</summary>
    public static string Escape(string value)
    {
        var sb = new StringBuilder(value.Length + 8);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            var special = c is ',' or '+' or '"' or '\\' or '<' or '>' or ';' or '=' || c == '#' && i == 0 || c == ' ' && (i == 0 || i == value.Length - 1);
            if (special) sb.Append('\\').Append(c);
            else if (c < 0x20) sb.Append('\\').Append(((int)c).ToString("x2"));
            else sb.Append(c);
        }
        return sb.ToString();
    }
}
