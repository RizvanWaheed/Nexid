using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Infrastructure.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;

/// <summary>POST <c>/api/auth/passkey/verify</c>: Sign in with a passkey.</summary>
public sealed record SignInCommandPasskeySignIn(PasskeyVerifyRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
