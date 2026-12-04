using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Bindings;
using Nexid.Authz.Decision.Application.Features.Evaluation;
using Nexid.Authz.Decision.Application.Features.Log;
using Nexid.Authz.Decision.Application.Features.Settings;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Management.Bindings;

/// <summary>GET <c>/v1/decision/bindings/{id}</c>: One binding</summary>
public sealed class GetBindings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapGet("/bindings/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetBindingQueryBindings(id), ct).OkOrNotFoundAsync())
            .WithName("decision.bindings.get")
            .WithSummary("One binding");
}
