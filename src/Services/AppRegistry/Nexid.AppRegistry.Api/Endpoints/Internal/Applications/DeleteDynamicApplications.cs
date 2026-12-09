using Nexid.AppRegistry.Application.Features.Internal.Applications;
using Nexid.Auth.Contracts;
using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Applications;

/// <summary>DELETE <c>/internal/applications/{id:guid}/dynamic</c>: Delete a self-registered application.</summary>
public sealed class DeleteDynamicApplications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapDelete("/applications/{id:guid}/dynamic", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DeleteDynamicCommandApplications(id), ct).ToHttpResultAsync());
    }
}
