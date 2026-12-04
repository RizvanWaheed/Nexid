using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;
using Nexid.Common.Hosting;

namespace Nexid.Protocol.Saml.Api.Endpoints.Admin.SamlIdentityProviders;

/// <summary>POST <c>/api/admin/saml/identity-providers</c>: Create identity provider.</summary>
public sealed class CreateSamlIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/saml/identity-providers");
        group.MapPost("/", (IdentityProviderInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandSamlIdentityProviders(input), ct).ToHttpResultAsync());
    }
}
