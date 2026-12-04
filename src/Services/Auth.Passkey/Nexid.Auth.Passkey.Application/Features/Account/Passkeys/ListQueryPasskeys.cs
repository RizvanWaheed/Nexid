using System.Text.Json.Nodes;
using Nexid.Auth.Passkey.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Application.Features.Account.Passkeys;

/// <summary>GET <c>/api/account/passkeys</c>: List my passkeys.</summary>
public sealed record ListQueryPasskeys : IQueryCqrs<List<PasskeyViewContracts>>;
