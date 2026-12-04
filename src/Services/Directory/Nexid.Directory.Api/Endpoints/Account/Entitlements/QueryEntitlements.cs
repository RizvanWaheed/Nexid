using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Account.Entitlements;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Account.Entitlements;

/// <summary>GET <c>/api/account/entitlements</c>: List my groups and roles.</summary>
public sealed class QueryEntitlements : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapGet("/entitlements", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryEntitlements(), ct));
    }
}
