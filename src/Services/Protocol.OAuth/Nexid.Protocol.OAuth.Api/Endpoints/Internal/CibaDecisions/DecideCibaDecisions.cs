using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Features.Internal.CibaDecisions;

namespace Nexid.Protocol.OAuth.Api.Endpoints.Internal.CibaDecisions;

/// <summary>POST <c>/internal/oauth/ciba/{id}/decision</c>: Record an answer given on a phone.</summary>
public sealed class DecideCibaDecisions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/oauth");
        group.MapPost("/ciba/{id:guid}/decision", (Guid id, CibaInternalDecisionContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new DecideCommandCibaDecisions(id, input), ct));
    }
}
