using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Features.Admin.TenantSettings;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Admin.TenantSettings;

/// <summary>GET <c>/api/admin/tenant/authorization</c>: Access-control models and entitlement delivery.</summary>
public sealed class GetAuthorizationProfileTenantSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant");
        group.MapGet("/authorization", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetAuthorizationProfileQueryTenantSettings(), ct));
    }
}
