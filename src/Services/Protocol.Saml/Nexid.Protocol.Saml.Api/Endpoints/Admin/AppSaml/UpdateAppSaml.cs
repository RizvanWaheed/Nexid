using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Features.Admin.AppSaml;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.AppSaml;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/saml</c>: Update SAML of app.</summary>
public sealed class UpdateAppSaml : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps/{appId:guid}/saml");
        group.MapPut("/", (Guid appId, ServiceProviderInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandAppSaml(appId, input), ct));
    }
}
