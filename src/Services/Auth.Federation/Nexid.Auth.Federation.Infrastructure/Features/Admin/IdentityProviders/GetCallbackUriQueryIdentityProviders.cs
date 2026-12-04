using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Infrastructure.Features.Admin.IdentityProviders;

/// <summary>GET <c>/api/admin/identity-providers/callback-uri</c>: Get callback uri.</summary>
public sealed record GetCallbackUriQueryIdentityProviders : IQueryCqrs<CallbackUriResponseContracts>;
