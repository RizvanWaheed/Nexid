using Fido2NetLib;

namespace Nexid.Auth.Passkey.Infrastructure.Contracts;

public sealed record PasskeyVerifyRequestContracts(string FlowId, AuthenticatorAssertionRawResponse Credential);
