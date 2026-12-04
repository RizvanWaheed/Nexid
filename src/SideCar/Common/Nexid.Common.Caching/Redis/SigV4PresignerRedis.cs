using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Nexid.Common.Caching.Redis;

/// <summary>
/// AWS Signature Version 4 query-string presigning of <c>GET http://{cache}/?Action=connect&amp;User={user}</c>: the ElastiCache
/// IAM authentication token (the signed URL without its scheme). See "Authenticating with IAM" in the ElastiCache guide.
/// </summary>
public static class SigV4PresignerRedis
{
    private const string Service = "elasticache";
    private const string Algorithm = "AWS4-HMAC-SHA256";
    private static readonly string EmptyPayloadHash = Convert.ToHexStringLower(SHA256.HashData([]));

    public static string ElastiCacheToken(string cacheName, string userId, string region, bool serverless,
        string accessKey, string secretKey, string? sessionToken, DateTimeOffset now, int expiresSeconds = 900)
    {
        var host = cacheName.ToLowerInvariant();
        var amzDate = now.UtcDateTime.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        var date = amzDate[..8];
        var scope = $"{date}/{region}/{Service}/aws4_request";

        var query = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["Action"] = "connect",
            ["User"] = userId,
            ["X-Amz-Algorithm"] = Algorithm,
            ["X-Amz-Credential"] = $"{accessKey}/{scope}",
            ["X-Amz-Date"] = amzDate,
            ["X-Amz-Expires"] = expiresSeconds.ToString(CultureInfo.InvariantCulture),
            ["X-Amz-SignedHeaders"] = "host",
        };
        if (serverless) query["ResourceType"] = "ServerlessCache";
        if (!string.IsNullOrEmpty(sessionToken)) query["X-Amz-Security-Token"] = sessionToken;
        var canonicalQuery = string.Join('&', query.Select(p => $"{Encode(p.Key)}={Encode(p.Value)}"));

        var canonicalRequest = $"GET\n/\n{canonicalQuery}\nhost:{host}\n\nhost\n{EmptyPayloadHash}";
        var stringToSign = $"{Algorithm}\n{amzDate}\n{scope}\n{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalRequest)))}";

        var key = Hmac(Encoding.UTF8.GetBytes("AWS4" + secretKey), date);
        key = Hmac(key, region);
        key = Hmac(key, Service);
        key = Hmac(key, "aws4_request");
        var signature = Convert.ToHexStringLower(Hmac(key, stringToSign));
        return $"{host}/?{canonicalQuery}&X-Amz-Signature={signature}";
    }

    private static byte[] Hmac(byte[] key, string data) => HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(data));

    /// <summary>RFC 3986 percent-encoding as SigV4 requires (unreserved characters kept, everything else %XX).</summary>
    private static string Encode(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var b in Encoding.UTF8.GetBytes(value))
        {
            var c = (char)b;
            if (c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-' or '_' or '.' or '~') sb.Append(c);
            else sb.Append('%').Append(b.ToString("X2", CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }
}
