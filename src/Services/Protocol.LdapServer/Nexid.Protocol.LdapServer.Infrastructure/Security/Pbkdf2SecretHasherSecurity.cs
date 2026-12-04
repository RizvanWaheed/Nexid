using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Nexid.Protocol.LdapServer.Application.Abstractions;

namespace Nexid.Protocol.LdapServer.Infrastructure.Security;

/// <summary>
/// PBKDF2-SHA256 for service-account secrets. Secrets are 32 random characters (≈190 bits), so a moderate iteration count
/// is sufficient and keeps frequent application binds cheap.
/// </summary>
public sealed class Pbkdf2SecretHasherSecurity : ISecretHasherAbstractions
{
    private const int Iterations = 20_000;

    public string Hash(string secret)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(secret), salt, Iterations, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string secret, string stored)
    {
        var parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2-sha256" || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations)) return false;
        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(secret), salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
