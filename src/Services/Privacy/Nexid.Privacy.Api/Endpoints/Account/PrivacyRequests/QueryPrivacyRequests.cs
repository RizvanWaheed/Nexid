using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Privacy.Application.Features.Account.PrivacyRequests;
using Nexid.Common.Hosting;

namespace Nexid.Privacy.Api.Endpoints.Account.PrivacyRequests;

/// <summary>GET <c>/api/account/privacy/requests</c>: List my privacy requests.</summary>
public sealed class QueryPrivacyRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/privacy");
        group.MapGet("/requests", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryPrivacyRequests(), ct));
    }
}
