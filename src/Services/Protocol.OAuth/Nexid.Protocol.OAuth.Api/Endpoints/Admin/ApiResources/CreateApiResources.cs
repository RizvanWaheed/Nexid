using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.ApiResources;

/// <summary>POST <c>/api/admin/api-resources</c>: Add an API resource (RFC 8707).</summary>
public sealed class CreateApiResources : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/api-resources");
        group.MapPost("/", (ApiResourceInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandApiResources(input), ct).ToHttpResultAsync());
    }
}
