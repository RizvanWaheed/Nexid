using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Auth.Federation.Infrastructure.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Infrastructure.Features.Admin.IdentityProviders;

/// <summary>Handles <see cref="GetCallbackUriQueryIdentityProviders"/> (GET <c>/api/admin/identity-providers/callback-uri</c>: Get callback uri).</summary>
public sealed class GetCallbackUriQueryHandlerIdentityProviders(ExternalAuthService external) : IQueryHandlerCqrs<GetCallbackUriQueryIdentityProviders, CallbackUriResponseContracts>
{
    public Task<CallbackUriResponseContracts> HandleAsync(GetCallbackUriQueryIdentityProviders query, CancellationToken ct)
    {
        return Task.FromResult<CallbackUriResponseContracts>(new CallbackUriResponseContracts(external.CallbackUri));
    }
}
