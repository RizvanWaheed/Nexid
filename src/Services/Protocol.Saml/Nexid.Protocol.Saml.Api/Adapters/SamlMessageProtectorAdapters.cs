using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Api.Adapters;

/// <summary>
/// Encrypts state that must survive a browser round trip: a pending AuthnRequest while the user signs in (the SP's
/// cross-site POST does not carry the SameSite=Lax session cookie, so it is re-entered as a top-level GET), and the SP-role
/// challenge cookie. Both are time-limited.
/// </summary>
public sealed class SamlMessageProtectorAdapters(IDataProtectionProvider provider, TimeProvider time)
{
    public const string ChallengeCookie = "nexid.saml";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ITimeLimitedDataProtector _resume = provider.CreateProtector("Nexid.Saml.Resume.v1").ToTimeLimitedDataProtector();
    private readonly ITimeLimitedDataProtector _challenge = provider.CreateProtector("Nexid.Saml.Challenge.v1").ToTimeLimitedDataProtector();

    private sealed record ResumeState(SamlEnvelopeContracts Envelope, DateTimeOffset ReceivedAt);

    public string ProtectResume(SamlEnvelopeContracts envelope, DateTimeOffset receivedAt) =>
        _resume.Protect(JsonSerializer.Serialize(new ResumeState(envelope, receivedAt), Json), time.GetUtcNow().AddMinutes(30));

    public (SamlEnvelopeContracts Envelope, DateTimeOffset ReceivedAt)? UnprotectResume(string? token)
    {
        if (string.IsNullOrEmpty(token)) return null;
        try
        {
            var state = JsonSerializer.Deserialize<ResumeState>(_resume.Unprotect(token), Json);
            return state is null ? null : (state.Envelope, state.ReceivedAt);
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null;
        }
    }

    public string ProtectChallenge(SpChallengeStateContracts state) => _challenge.Protect(JsonSerializer.Serialize(state, Json), state.ExpiresAt);

    public SpChallengeStateContracts? UnprotectChallenge(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        try
        {
            return JsonSerializer.Deserialize<SpChallengeStateContracts>(_challenge.Unprotect(value), Json);
        }
        catch (Exception ex) when (ex is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null;
        }
    }
}
