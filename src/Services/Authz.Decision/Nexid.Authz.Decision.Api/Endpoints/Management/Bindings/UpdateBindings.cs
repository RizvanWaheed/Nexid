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

/// <summary>PUT <c>/v1/decision/bindings/{id}</c>: Replace a binding</summary>
public sealed class UpdateBindings : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPut("/bindings/{id:guid}", (Guid id, BindingInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new UpdateBindingCommandBindings(id, input), ct).ToHttpResultAsync())
            .WithName("decision.bindings.update")
            .WithSummary("Replace a binding");
}
