using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Auth.Passkey.Infrastructure.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Account.Passkeys;

/// <summary>POST <c>/api/account/passkeys</c>: Register a passkey.</summary>
public sealed record CreateCommandPasskeys(RegisterPasskeyRequestContracts Req) : ICommandCqrs<RegisterPasskeyResponseContracts>;
