using Nexid.AppRegistry.Application.Features.Internal.Applications;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Applications;

/// <summary>POST <c>/internal/applications/{id:guid}/decide</c>: Policy decision for an application.</summary>
public sealed class DecideApplications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/applications/{id:guid}/decide", (Guid id, AppPolicyRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DecideCommandApplications(id, request), ct));
    }
}
