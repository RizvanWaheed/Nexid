using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;

/// <summary>GET <c>/api/admin/identity-providers</c>: List identity providers.</summary>
public sealed record ListQueryIdentityProviders : IQueryCqrs<List<ProviderViewContracts>>;
