using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>Handles <see cref="ImportMetadataCommandSamlIdentityProviders"/> (POST <c>/api/admin/saml/identity-providers/metadata</c>: Import IdP metadata).</summary>
public sealed class ImportMetadataCommandHandlerSamlIdentityProviders(IdentityProviderAdminService svc) : ICommandHandlerCqrs<ImportMetadataCommandSamlIdentityProviders, IdentityProviderInputContracts>
{
    public Task<IdentityProviderInputContracts> HandleAsync(ImportMetadataCommandSamlIdentityProviders command, CancellationToken ct)
    {
        var input = command.Input;
        return svc.FromMetadataAsync(input, ct);
    }
}
