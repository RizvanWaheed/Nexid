using Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Admin.IdentityProviders;

/// <summary>DELETE <c>/api/admin/identity-providers/{id:guid}</c>: Delete identity provider.</summary>
public sealed class DeleteIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/identity-providers");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandIdentityProviders(id), ct).ToHttpResultAsync());
    }
}
