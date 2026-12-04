using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Infrastructure.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;

/// <summary>POST <c>/api/auth/passkey/mfa/verify</c>: Verify passkey as second factor.</summary>
public sealed record MfaVerifyCommandPasskeySignIn(PasskeyVerifyRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
