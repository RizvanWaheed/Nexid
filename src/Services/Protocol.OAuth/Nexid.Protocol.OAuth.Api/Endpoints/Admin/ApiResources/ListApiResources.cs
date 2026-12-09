using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Admin.ApiResources;

/// <summary>GET <c>/api/admin/api-resources</c>: List API resources (RFC 8707) of the organisation and of the installation.</summary>
public sealed class ListApiResources : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/api-resources");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryApiResources(), ct));
    }
}
