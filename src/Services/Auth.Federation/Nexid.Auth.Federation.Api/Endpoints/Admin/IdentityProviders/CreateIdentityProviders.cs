using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Federation.Api.Endpoints.Admin.IdentityProviders;

/// <summary>POST <c>/api/admin/identity-providers</c>: Create identity provider.</summary>
public sealed class CreateIdentityProviders : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/identity-providers");
        group.MapPost("/", (ProviderInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandIdentityProviders(input), ct).ToHttpResultAsync());
    }
}
