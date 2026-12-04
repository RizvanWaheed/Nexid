using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Features.Internal.Tenants;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Internal.Tenants;

/// <summary>GET <c>/internal/tenants/{ancestorId:guid}/descendants/{descendantId:guid}</c>: Is a tenant a descendant.</summary>
public sealed class IsDescendantTenants : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/tenants");
        group.MapGet("/{ancestorId:guid}/descendants/{descendantId:guid}", (Guid ancestorId, Guid descendantId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new IsDescendantQueryTenants(ancestorId, descendantId), ct));
    }
}
