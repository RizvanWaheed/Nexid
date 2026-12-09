using Nexid.Auth.Hosting;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Account.Consents;

namespace Nexid.Privacy.Api.Endpoints.Account.Consents;

/// <summary>GET <c>/api/account/privacy/consents</c>: The user's choices for each purpose.</summary>
public sealed class ListConsents : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/privacy/consents");
        group.MapGet("/", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryConsents(), ct));
    }
}
