using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Account.Catalog;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Account.Catalog;

/// <summary>GET <c>/api/account/catalog</c>: List requestable groups and roles.</summary>
public sealed class QueryCatalog : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account");
        group.MapGet("/catalog", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQueryCatalog(), ct));
    }
}
