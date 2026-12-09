using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.ClientRegistration;

/// <summary>DELETE <c>/api/admin/oauth/registration/tokens/{id:guid}</c>: Revoke an initial access token.</summary>
public sealed class RevokeTokenClientRegistration : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/oauth/registration");
        group.MapDelete("/tokens/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new RevokeTokenCommandClientRegistration(id), ct).ToHttpResultAsync());
    }
}
