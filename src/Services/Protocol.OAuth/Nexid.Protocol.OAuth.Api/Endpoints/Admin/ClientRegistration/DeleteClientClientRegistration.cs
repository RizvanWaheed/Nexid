using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.ClientRegistration;

/// <summary>DELETE <c>/api/admin/oauth/registration/clients/{applicationId:guid}</c>: Delete a self-registered client.</summary>
public sealed class DeleteClientClientRegistration : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/oauth/registration");
        group.MapDelete("/clients/{applicationId:guid}", (Guid applicationId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteClientCommandClientRegistration(applicationId), ct).ToHttpResultAsync());
    }
}
