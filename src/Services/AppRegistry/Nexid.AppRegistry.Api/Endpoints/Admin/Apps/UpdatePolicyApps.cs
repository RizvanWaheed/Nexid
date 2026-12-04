using Nexid.AppRegistry.Application.Contracts;
using Nexid.AppRegistry.Application.Features.Admin.Apps;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Admin.Apps;

/// <summary>PUT <c>/api/admin/apps/{id:guid}/policy</c>: Update policy of app.</summary>
public sealed class UpdatePolicyApps : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps");
        group.MapPut("/{id:guid}/policy", (Guid id, PolicyInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdatePolicyCommandApps(id, input), ct).ToHttpResultAsync());
    }
}
