using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Nexid.Auth.Federation.Application.Services;

namespace Nexid.Auth.Federation.Infrastructure.Services;

/// <summary>Encrypts the challenge state into a cookie bound to this service's key ring.</summary>
public sealed class ChallengeStateProtectorServices(IDataProtectionProvider provider)
{
    public const string CookieName = "nexid.ext";
    public const string CookiePath = "/api/auth/external";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly IDataProtector _protector = provider.CreateProtector("Nexid.ExternalChallenge.v1");

    public string Protect(ExternalChallengeStateServices state) => _protector.Protect(JsonSerializer.Serialize(state, Json));

    public ExternalChallengeStateServices? Unprotect(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        try
        {
            return JsonSerializer.Deserialize<ExternalChallengeStateServices>(_protector.Unprotect(value), Json);
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null;
        }
    }
}
