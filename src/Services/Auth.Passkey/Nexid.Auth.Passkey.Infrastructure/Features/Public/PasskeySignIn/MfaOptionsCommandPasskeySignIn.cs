using System.Text.Json.Nodes;
using Fido2NetLib;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Public.PasskeySignIn;

/// <summary>POST <c>/api/auth/passkey/mfa/options</c>: Get passkey options for step-up.</summary>
public sealed record MfaOptionsCommandPasskeySignIn(PendingOptionsRequestContracts Req) : ICommandCqrs<CeremonyOptionsResponseContracts>;
