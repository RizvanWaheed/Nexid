using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.ClientRegistration;

/// <summary>GET <c>/api/admin/oauth/registration/clients</c>: List self-registered clients.</summary>
public sealed class ListClientsClientRegistration : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/oauth/registration");
        group.MapGet("/clients", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListClientsQueryClientRegistration(), ct));
    }
}
