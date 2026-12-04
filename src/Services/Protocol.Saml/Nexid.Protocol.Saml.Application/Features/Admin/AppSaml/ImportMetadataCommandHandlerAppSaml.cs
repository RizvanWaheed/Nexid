using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Admin.AppSaml;

/// <summary>Handles <see cref="ImportMetadataCommandAppSaml"/> (POST <c>/api/admin/apps/{appId:guid}/saml/metadata</c>: Import SP metadata).</summary>
public sealed class ImportMetadataCommandHandlerAppSaml(ServiceProviderAdminService svc) : ICommandHandlerCqrs<ImportMetadataCommandAppSaml, ServiceProviderInputContracts>
{
    public Task<ServiceProviderInputContracts> HandleAsync(ImportMetadataCommandAppSaml command, CancellationToken ct)
    {
        var input = command.Input;
        return svc.FromMetadataAsync(input, ct);
    }
}
