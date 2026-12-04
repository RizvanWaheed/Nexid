using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.SamlIdentityProviders;

/// <summary>PUT <c>/api/admin/saml/identity-providers/{id:guid}</c>: Update identity provider.</summary>
public sealed class UpdateSamlIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/saml/identity-providers");
        group.MapPut("/{id:guid}", (Guid id, IdentityProviderInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandSamlIdentityProviders(id, input), ct));
    }
}
