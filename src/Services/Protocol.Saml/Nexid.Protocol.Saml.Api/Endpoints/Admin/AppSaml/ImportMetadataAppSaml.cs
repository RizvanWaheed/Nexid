using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Features.Admin.AppSaml;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.AppSaml;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/saml/metadata</c>: Import SP metadata.</summary>
public sealed class ImportMetadataAppSaml : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/saml");
        group.MapPost("/metadata", (MetadataImportInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ImportMetadataCommandAppSaml(input), ct));
    }
}
