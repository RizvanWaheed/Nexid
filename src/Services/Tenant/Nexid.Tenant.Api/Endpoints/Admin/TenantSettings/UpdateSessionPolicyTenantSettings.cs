using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Features.Admin.TenantSettings;
using Nexid.Common.Hosting;

namespace Nexid.Tenant.Api.Endpoints.Admin.TenantSettings;

/// <summary>PUT <c>/api/admin/tenant/session-policy</c>: Update session policy.</summary>
public sealed class UpdateSessionPolicyTenantSettings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/tenant");
        group.MapPut("/session-policy", (SessionPolicyDomain input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateSessionPolicyCommandTenantSettings(input), ct).ToHttpResultAsync());
    }
}
