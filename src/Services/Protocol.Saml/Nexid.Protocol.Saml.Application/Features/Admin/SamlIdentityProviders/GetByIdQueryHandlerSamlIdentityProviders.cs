using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>Handles <see cref="GetByIdQuerySamlIdentityProviders"/> (GET <c>/api/admin/saml/identity-providers/{id:guid}</c>: Get identity provider).</summary>
public sealed class GetByIdQueryHandlerSamlIdentityProviders(ITenantContextTenancy tc, IOptions<NexidOptions> o, IdentityProviderAdminService svc) : IQueryHandlerCqrs<GetByIdQuerySamlIdentityProviders, IdentityProviderViewContracts>
{
    public Task<IdentityProviderViewContracts> HandleAsync(GetByIdQuerySamlIdentityProviders query, CancellationToken ct)
    {
        var id = query.Id;
        return svc.GetAsync(id, SamlUrlsContracts.For(o.Value.PublicOriginUri, tc.Require().Slug), ct);
    }
}
