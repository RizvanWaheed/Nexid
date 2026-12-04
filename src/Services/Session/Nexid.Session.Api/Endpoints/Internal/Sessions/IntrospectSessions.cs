using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Internal.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Internal.Sessions;

/// <summary>POST <c>/internal/sessions/introspect</c>: Introspect a session cookie.</summary>
public sealed class IntrospectSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/sessions/introspect", (TokenRequestContracts req, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new IntrospectCommandSessions(req), ct).ToHttpResultAsync());
    }
}
