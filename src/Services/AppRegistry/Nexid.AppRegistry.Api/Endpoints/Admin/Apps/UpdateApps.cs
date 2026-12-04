using Nexid.AppRegistry.Application.Contracts;
using Nexid.AppRegistry.Application.Features.Admin.Apps;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Admin.Apps;

/// <summary>PUT <c>/api/admin/apps/{id:guid}</c>: Update app.</summary>
public sealed class UpdateApps : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps");
        group.MapPut("/{id:guid}", (Guid id, AppDetailsInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandApps(id, input), ct).ToHttpResultAsync());
    }
}
