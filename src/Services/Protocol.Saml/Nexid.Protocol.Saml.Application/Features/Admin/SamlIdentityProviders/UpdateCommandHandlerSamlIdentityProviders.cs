using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>Handles <see cref="UpdateCommandSamlIdentityProviders"/> (PUT <c>/api/admin/saml/identity-providers/{id:guid}</c>: Update identity provider).</summary>
public sealed class UpdateCommandHandlerSamlIdentityProviders(ITenantContextTenancy tc, IOptions<NexidOptions> o, IdentityProviderAdminService svc) : ICommandHandlerCqrs<UpdateCommandSamlIdentityProviders, IdentityProviderViewContracts>
{
    public Task<IdentityProviderViewContracts> HandleAsync(UpdateCommandSamlIdentityProviders command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        return svc.UpdateAsync(id, input, SamlUrlsContracts.For(o.Value.PublicOriginUri, tc.Require().Slug), ct);
    }
}
