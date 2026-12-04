using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.Catalog;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.Catalog;

/// <summary>GET <c>/internal/catalog/{kind}/{id:guid}</c>: Resolve a catalog item.</summary>
public sealed class GetItemCatalog : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapGet("/catalog/{kind}/{id:guid}", (string kind, Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new GetItemQueryCatalog(kind, id), ct).ToHttpResultAsync());
    }
}
