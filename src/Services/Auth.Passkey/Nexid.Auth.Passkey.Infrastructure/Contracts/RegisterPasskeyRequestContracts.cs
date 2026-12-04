using Fido2NetLib;

namespace Nexid.Auth.Passkey.Infrastructure.Contracts;

/// <summary><see cref="PendingToken"/> is supplied during forced enrolment so the new key also completes the sign-in.</summary>
public sealed record RegisterPasskeyRequestContracts(string FlowId, AuthenticatorAttestationRawResponse Credential, string? Nickname, string? PendingToken);
