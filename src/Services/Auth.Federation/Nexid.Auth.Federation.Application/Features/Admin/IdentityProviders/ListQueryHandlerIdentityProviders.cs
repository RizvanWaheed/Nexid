using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;

/// <summary>Handles <see cref="ListQueryIdentityProviders"/> (GET <c>/api/admin/identity-providers</c>: List identity providers).</summary>
public sealed class ListQueryHandlerIdentityProviders([FromKeyedServices(DataSourcesCqrs.Read)] IFederationDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryIdentityProviders, List<ProviderViewContracts>>
{
    public async Task<List<ProviderViewContracts>> HandleAsync(ListQueryIdentityProviders query, CancellationToken ct)
    {
        return await db.Providers.AsNoTracking().OrderBy(p => p.DisplayName)
                .Select(p => new ProviderViewContracts(p.Id, p.Kind, p.DisplayName, p.ClientId, p.Scopes, p.Authority, p.AppleTeamId, p.AppleKeyId, p.Enabled,
                    p.AutoProvision, p.AutoLinkByVerifiedEmail, p.DefaultGroupId, p.CreatedAt, p.ClientSecretProtected != null, p.ApplePrivateKeyProtected != null,
                    db.Logins.Count(l => l.ProviderId == p.Id)))
                .ToListAsync(ct);
    }
}
