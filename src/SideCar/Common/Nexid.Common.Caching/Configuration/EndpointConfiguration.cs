using System.Globalization;

namespace Nexid.Common.Caching.Configuration;

/// <summary>A <c>host:port</c> cache endpoint (IPv6 literals in brackets: <c>[fd00::1]:6379</c>).</summary>
public readonly record struct EndpointConfiguration(string Host, int Port)
{
    public static bool TryParse(string? value, int defaultPort, out EndpointConfiguration endpoint)
    {
        endpoint = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var text = value.Trim();
        string host;
        var port = defaultPort;
        if (text.StartsWith('['))
        {
            var close = text.IndexOf(']');
            if (close < 0) return false;
            host = text[1..close];
            var rest = text[(close + 1)..];
            if (rest.Length > 0 && (!rest.StartsWith(':') || !int.TryParse(rest[1..], NumberStyles.None, CultureInfo.InvariantCulture, out port))) return false;
        }
        else
        {
            var colon = text.LastIndexOf(':');
            if (colon >= 0 && text.IndexOf(':') == colon)
            {
                host = text[..colon];
                if (!int.TryParse(text[(colon + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out port)) return false;
            }
            else host = text;
        }
        if (host.Length == 0 || port is < 1 or > 65535) return false;
        endpoint = new EndpointConfiguration(host, port);
        return true;
    }

    public override string ToString() => Host.Contains(':') ? $"[{Host}]:{Port}" : $"{Host}:{Port}";
}
