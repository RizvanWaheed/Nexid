using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Session.Application.Features.Account.Sessions;
using Nexid.Common.Hosting;

namespace Nexid.Session.Api.Endpoints.Account.Sessions;

/// <summary>GET <c>/api/account/sessions</c>: List my sessions.</summary>
public sealed class QuerySessions : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/sessions");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQuerySessions(), ct));
    }
}
