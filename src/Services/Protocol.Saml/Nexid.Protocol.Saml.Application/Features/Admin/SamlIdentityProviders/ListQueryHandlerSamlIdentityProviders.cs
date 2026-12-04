using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>Handles <see cref="ListQuerySamlIdentityProviders"/> (GET <c>/api/admin/saml/identity-providers</c>: List identity providers).</summary>
public sealed class ListQueryHandlerSamlIdentityProviders(ITenantContextTenancy tc, IOptions<NexidOptions> o, IdentityProviderAdminService svc) : IQueryHandlerCqrs<ListQuerySamlIdentityProviders, IReadOnlyList<IdentityProviderViewContracts>>
{
    public Task<IReadOnlyList<IdentityProviderViewContracts>> HandleAsync(ListQuerySamlIdentityProviders query, CancellationToken ct)
    {
        return svc.ListAsync(SamlUrlsContracts.For(o.Value.PublicOriginUri, tc.Require().Slug), ct);
    }
}
