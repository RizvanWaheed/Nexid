using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Admin.TenantSettings;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Admin.TenantSettings;

/// <summary>POST <c>/api/admin/tenant/children</c>: Create a child tenant.</summary>
public sealed class CreateChildTenantSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant");
        group.MapPost("/children", (ChildTenantInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateChildCommandTenantSettings(input), ct).ToHttpResultAsync());
    }
}
