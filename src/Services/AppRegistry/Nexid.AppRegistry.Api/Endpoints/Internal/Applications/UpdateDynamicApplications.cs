using Nexid.AppRegistry.Application.Features.Internal.Applications;
using Nexid.Auth.Contracts;
using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Applications;

/// <summary>PUT <c>/internal/applications/{id:guid}/dynamic</c>: Update a self-registered application.</summary>
public sealed class UpdateDynamicApplications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPut("/applications/{id:guid}/dynamic", (Guid id, UpdateDynamicAppRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateDynamicCommandApplications(id, request), ct).ToHttpResultAsync());
    }
}
