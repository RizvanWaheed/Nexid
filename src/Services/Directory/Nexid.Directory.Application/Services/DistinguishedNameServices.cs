using System.Text;

namespace Nexid.Directory.Application.Services;

public static class DistinguishedNameServices
{
    /// <summary>"CN=Finance\, EMEA,OU=Groups,DC=corp" → "Finance, EMEA" (RFC 4514 escaping).</summary>
    public static string CommonName(string dn)
    {
        var end = dn.Length;
        for (var i = 0; i < dn.Length; i++)
        {
            if (dn[i] == '\\') { i++; continue; }
            if (dn[i] == ',') { end = i; break; }
        }
        var first = dn[..end];
        var eq = first.IndexOf('=');
        var value = eq >= 0 ? first[(eq + 1)..] : first;
        var sb = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (value[i] == '\\' && i + 1 < value.Length) i++;
            sb.Append(value[i]);
        }
        return sb.ToString();
    }
}
