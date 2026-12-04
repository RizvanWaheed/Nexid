using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Account.ExternalLogins;

/// <summary>GET <c>/api/account/external-logins</c>: List external logins.</summary>
public sealed record ListQueryExternalLogins : IQueryCqrs<LinkedAccountsResponseContracts>;
