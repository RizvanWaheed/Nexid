using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.Catalog;

/// <summary>Handles <see cref="GetItemQueryCatalog"/> (GET <c>/internal/catalog/{kind}/{id:guid}</c>: Resolve a catalog item).</summary>
public sealed class GetItemQueryHandlerCatalog(EntitlementService entitlements) : IQueryHandlerCqrs<GetItemQueryCatalog, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(GetItemQueryCatalog query, CancellationToken ct)
    {
        var kind = query.Kind;
        var id = query.Id;
        return await entitlements.GetCatalogItemAsync(kind, id, ct) is { } item ? OutcomeCqrs.Ok(item) : OutcomeCqrs.NotFound();
    }
}
