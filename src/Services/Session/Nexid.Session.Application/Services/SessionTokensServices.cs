using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Nexid.Session.Application.Services;

public static class SessionTokensServices
{
    /// <summary>256-bit random, URL-safe session token.</summary>
    public static string Generate() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
