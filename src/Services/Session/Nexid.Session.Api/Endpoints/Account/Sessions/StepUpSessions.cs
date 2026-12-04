using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Account.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Account.Sessions;

/// <summary>POST <c>/api/session/step-up</c>: Step up.</summary>
public sealed class StepUpSessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/session");
        group.MapPost("/step-up", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new StepUpCommandSessions(), ct));
    }
}
