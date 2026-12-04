using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Admin.IdentityProviders;

/// <summary>PUT <c>/api/admin/identity-providers/{id:guid}</c>: Update identity provider.</summary>
public sealed class UpdateIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/identity-providers");
        group.MapPut("/{id:guid}", (Guid id, ProviderInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandIdentityProviders(id, input), ct).ToHttpResultAsync());
    }
}
