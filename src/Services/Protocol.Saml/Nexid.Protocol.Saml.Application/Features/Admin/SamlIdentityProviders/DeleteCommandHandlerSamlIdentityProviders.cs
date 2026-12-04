using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>Handles <see cref="DeleteCommandSamlIdentityProviders"/> (DELETE <c>/api/admin/saml/identity-providers/{id:guid}</c>: Delete identity provider).</summary>
public sealed class DeleteCommandHandlerSamlIdentityProviders(IdentityProviderAdminService svc) : ICommandHandlerCqrs<DeleteCommandSamlIdentityProviders, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandSamlIdentityProviders command, CancellationToken ct)
    {
        var id = command.Id;
        await svc.DeleteAsync(id, ct);
        return OutcomeCqrs.NoContent();
    }
}
