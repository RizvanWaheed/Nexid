using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Users;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Users;

/// <summary>GET <c>/internal/users/count-active</c>: Get count active.</summary>
/// <remarks>tenantId lets the Tenant service count identities of child tenants without switching its ambient tenant.</remarks>
public sealed class CountActiveUsers : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/users");
        group.MapGet("/count-active", (Guid? tenantId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new CountActiveQueryUsers(tenantId), ct));
    }
}
