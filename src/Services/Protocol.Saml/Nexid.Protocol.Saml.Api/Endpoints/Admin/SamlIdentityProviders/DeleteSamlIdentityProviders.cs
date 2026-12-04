using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.SamlIdentityProviders;

/// <summary>DELETE <c>/api/admin/saml/identity-providers/{id:guid}</c>: Delete identity provider.</summary>
public sealed class DeleteSamlIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/saml/identity-providers");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandSamlIdentityProviders(id), ct).ToHttpResultAsync());
    }
}
