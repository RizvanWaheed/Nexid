using System.Buffers.Text;
using System.Security.Cryptography;

namespace Nexid.Auth.Security;

/// <summary>Cryptographically random, URL-safe secrets (client secrets, webhook keys, tokens).</summary>
public static class SecretGeneratorSecurity
{
    public static string Generate(int bytes = 32) => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(bytes));
}
