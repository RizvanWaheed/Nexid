namespace Nexid.Auth.Contracts;

/// <param name="Amr">Authentication methods of the current session (RFC 8176).</param>
/// <param name="Scopes">Requested OAuth scopes / SAML attribute profile; drives which claims are released.</param>
/// <param name="MfaRequestedByClient">acr_values / RequestedAuthnContext asked for multi-factor authentication.</param>
public sealed record AppPolicyRequestContracts(Guid UserId, IReadOnlyList<string> Amr, IReadOnlyList<string> Scopes, bool MfaRequestedByClient);
