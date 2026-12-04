using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Internal.IdentityProviders;

/// <summary>Handles <see cref="QueryPublicQueryIdentityProviders"/> (GET <c>/internal/identity-providers/public</c>: List identity providers shown on the login page).</summary>
public sealed class QueryPublicQueryHandlerIdentityProviders([FromKeyedServices(DataSourcesCqrs.Read)] IFederationDbContextAbstractions db) : IQueryHandlerCqrs<QueryPublicQueryIdentityProviders, IEnumerable<PublicProviderDtoContracts>>
{
    public async Task<IEnumerable<PublicProviderDtoContracts>> HandleAsync(QueryPublicQueryIdentityProviders query, CancellationToken ct)
    {
        return (await db.Providers.AsNoTracking().Where(p => p.Enabled).OrderBy(p => p.DisplayName).ToListAsync(ct))
                .Select(p => new PublicProviderDtoContracts(p.Id, p.DisplayName, p.Kind.ToString().ToLowerInvariant(), p.IsFederation));
    }
}
