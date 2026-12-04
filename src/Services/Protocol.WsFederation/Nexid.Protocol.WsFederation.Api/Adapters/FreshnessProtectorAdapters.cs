using System.Globalization;
using Microsoft.AspNetCore.DataProtection;

namespace Nexid.Protocol.WsFederation.Api.Adapters;

/// <summary>
/// Carries the arrival time of a wsignin1.0 request through the login round trip (tamper-proof), so a re-authentication
/// performed because of wfresh satisfies it instead of looping.
/// </summary>
public sealed class FreshnessProtectorAdapters(IDataProtectionProvider provider, TimeProvider time)
{
    public const string Parameter = "nexid_rt";
    private readonly ITimeLimitedDataProtector _protector = provider.CreateProtector("Nexid.WsFed.Freshness.v1").ToTimeLimitedDataProtector();

    public string Protect(DateTimeOffset receivedAt) =>
        _protector.Protect(receivedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture), time.GetUtcNow().AddMinutes(30));

    public DateTimeOffset? Unprotect(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        try
        {
            return DateTimeOffset.FromUnixTimeSeconds(long.Parse(_protector.Unprotect(value), CultureInfo.InvariantCulture));
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or FormatException)
        {
            return null;
        }
    }
}
