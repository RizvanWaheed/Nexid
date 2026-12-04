using Nexid.AppRegistry.Application.Contracts;
using Nexid.AppRegistry.Application.Features.Admin.Apps;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Admin.Apps;

/// <summary>POST <c>/api/admin/apps</c>: Register application.</summary>
public sealed class CreateApps : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/apps");
        group.MapPost("/", (AppInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateCommandApps(input), ct).ToHttpResultAsync());
    }
}
