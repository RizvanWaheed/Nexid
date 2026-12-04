using Nexid.AppRegistry.Application.Features.Internal.Applications;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Applications;

/// <summary>GET <c>/internal/applications/{id:guid}</c>: Get application.</summary>
public sealed class GetByIdApplications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/applications/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetByIdQueryApplications(id), ct).ToHttpResultAsync());
    }
}
