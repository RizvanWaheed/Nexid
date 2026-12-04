using Nexid.AppRegistry.Application.Features.Internal.Applications;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.AppRegistry.Api.Endpoints.Internal.Applications;

/// <summary>POST <c>/internal/applications/{id:guid}/protocol-key</c>: Register the protocol key of an application.</summary>
public sealed class SetProtocolKeyApplications : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/applications/{id:guid}/protocol-key", (Guid id, SetProtocolKeyRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new SetProtocolKeyCommandApplications(id, request), ct).ToHttpResultAsync());
    }
}
