using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>Handles <see cref="CreateCommandSamlIdentityProviders"/> (POST <c>/api/admin/saml/identity-providers</c>: Create identity provider).</summary>
public sealed class CreateCommandHandlerSamlIdentityProviders(ITenantContextTenancy tc, IOptions<NexidOptions> o, IdentityProviderAdminService svc) : ICommandHandlerCqrs<CreateCommandSamlIdentityProviders, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandSamlIdentityProviders command, CancellationToken ct)
    {
        var input = command.Input;
        var created = await svc.CreateAsync(input, SamlUrlsContracts.For(o.Value.PublicOriginUri, tc.Require().Slug), ct);
        return OutcomeCqrs.Created($"/api/admin/saml/identity-providers/{created.Id}", created);
    }
}
