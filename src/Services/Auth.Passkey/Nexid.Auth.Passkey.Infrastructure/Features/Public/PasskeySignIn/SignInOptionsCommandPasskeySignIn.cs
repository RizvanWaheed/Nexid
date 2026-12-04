using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;

/// <summary>POST <c>/api/auth/passkey/options</c>: Get passkey sign-in options.</summary>
public sealed record SignInOptionsCommandPasskeySignIn(PasskeyOptionsRequestContracts Req) : ICommandCqrs<CeremonyOptionsResponseContracts>;
