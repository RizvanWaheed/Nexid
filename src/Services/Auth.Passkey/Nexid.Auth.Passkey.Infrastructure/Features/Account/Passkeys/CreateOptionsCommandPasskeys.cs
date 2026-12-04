using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Infrastructure.Features.Account.Passkeys;

/// <summary>POST <c>/api/account/passkeys/options</c>: Get passkey registration options.</summary>
public sealed record CreateOptionsCommandPasskeys : ICommandCqrs<CeremonyOptionsResponseContracts>;
