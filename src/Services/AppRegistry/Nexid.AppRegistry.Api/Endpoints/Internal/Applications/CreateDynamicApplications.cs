using Nexid.AppRegistry.Application.Features.Internal.Applications;
using Nexid.Auth.Contracts;
using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Applications;

/// <summary>POST <c>/internal/applications/dynamic</c>: Create the application of a self-registered client.</summary>
public sealed class CreateDynamicApplications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/applications/dynamic", (CreateDynamicAppRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CreateDynamicCommandApplications(request), ct));
    }
}
