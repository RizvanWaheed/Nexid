using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.ApiResources;

/// <summary>DELETE <c>/api/admin/api-resources/{id:guid}</c>: Delete an API resource and remove it from applications.</summary>
public sealed class DeleteApiResources : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/api-resources");
        group.MapDelete("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteCommandApiResources(id), ct).ToHttpResultAsync());
    }
}
