using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Admin.TenantSettings;

namespace Nexid.Tenant.Api.Endpoints.Admin.TenantSettings;

/// <summary>GET <c>/api/admin/tenant/residency</c>: The organisation's data region and transfer rules.</summary>
public sealed class GetResidencyTenantSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant");
        group.MapGet("/residency", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetResidencyQueryTenantSettings(), ct));
    }
}
