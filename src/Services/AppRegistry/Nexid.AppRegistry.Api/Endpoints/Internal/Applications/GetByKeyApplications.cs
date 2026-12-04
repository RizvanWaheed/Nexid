using Nexid.AppRegistry.Application.Features.Internal.Applications;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.SharedKernel;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Applications;

/// <summary>GET <c>/internal/applications/by-key/{protocol}/{key}</c>: Get by key.</summary>
/// <remarks>OIDC/OAuth client ids are globally unique, so that lookup crosses tenants (it is how the OIDC service learns the tenant of an authorize request). Other protocol keys are unique per tenant and resolved in the caller's tenant.</remarks>
public sealed class GetByKeyApplications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/applications/by-key/{protocol}/{key}", (AppProtocolDomain protocol, string key, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetByKeyQueryApplications(protocol, key), ct).ToHttpResultAsync());
    }
}
