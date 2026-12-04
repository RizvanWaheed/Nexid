using Nexid.AppRegistry.Application.Features.Internal.Applications;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Applications;

/// <summary>GET <c>/internal/applications/reference</c>: Get the tenant reference application.</summary>
public sealed class GetReferenceApplications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/applications/reference", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetReferenceQueryApplications(), ct).ToHttpResultAsync());
    }
}
