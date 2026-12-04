using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.SamlIdentityProviders;

/// <summary>POST <c>/api/admin/saml/identity-providers/metadata</c>: Import IdP metadata.</summary>
public sealed class ImportMetadataSamlIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/saml/identity-providers");
        group.MapPost("/metadata", (MetadataImportInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ImportMetadataCommandSamlIdentityProviders(input), ct));
    }
}
