using System.Security.Cryptography;
using System.Text;

namespace Nexid.Common.Caching.Memcached;

/// <summary>
/// Memcached keys are at most 250 bytes without spaces or control characters. Keys that fit are used as they are (so other
/// clients can read them); any other key becomes <c>{prefix}#sha256:{hex}</c>, the same for every Nexid client.
/// </summary>
public static class MemcachedKeyMemcached
{
    public const int MaxLength = 250;

    public static string For(string key)
    {
        var bytes = Encoding.UTF8.GetByteCount(key);
        if (bytes <= MaxLength && key.All(c => c > ' ' && c != 127 && c < 128)) return key;
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        var prefix = new string(key.TakeWhile(c => c is > ' ' and < (char)127).Take(MaxLength - 72).ToArray());
        return $"{prefix}#sha256:{hash}";
    }
}
