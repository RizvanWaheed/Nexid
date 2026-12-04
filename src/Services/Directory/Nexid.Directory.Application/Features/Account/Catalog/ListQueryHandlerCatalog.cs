using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Account.Catalog;

/// <summary>Handles <see cref="ListQueryCatalog"/> (GET <c>/api/account/catalog</c>: List requestable groups and roles).</summary>
public sealed class ListQueryHandlerCatalog(EntitlementService entitlements) : IQueryHandlerCqrs<ListQueryCatalog, object>
{
    public async Task<object> HandleAsync(ListQueryCatalog query, CancellationToken ct)
    {
        var items = await entitlements.GetCatalogAsync(ct);
        return new { roles = items.Where(i => i.Kind == "app_role"), groups = items.Where(i => i.Kind == "group") };
    }
}
