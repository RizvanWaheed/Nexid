using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.ApiResources;

/// <summary>PUT <c>/api/admin/api-resources/{id:guid}</c>: Update an API resource.</summary>
public sealed class UpdateApiResources : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/api-resources");
        group.MapPut("/{id:guid}", (Guid id, ApiResourceInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandApiResources(id, input), ct).ToHttpResultAsync());
    }
}
