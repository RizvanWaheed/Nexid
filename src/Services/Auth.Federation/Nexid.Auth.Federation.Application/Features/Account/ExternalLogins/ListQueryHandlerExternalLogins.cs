using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;

namespace Nexid.Auth.Federation.Application.Features.Account.ExternalLogins;

/// <summary>Handles <see cref="ListQueryExternalLogins"/> (GET <c>/api/account/external-logins</c>: List external logins).</summary>
public sealed class ListQueryHandlerExternalLogins(ICurrentUserSecurity user, [FromKeyedServices(DataSourcesCqrs.Read)] IFederationDbContextAbstractions db) : IQueryHandlerCqrs<ListQueryExternalLogins, LinkedAccountsResponseContracts>
{
    public async Task<LinkedAccountsResponseContracts> HandleAsync(ListQueryExternalLogins query, CancellationToken ct)
    {
        var providers = await db.Providers.AsNoTracking().Where(p => p.Enabled).ToListAsync(ct);
        var links = await db.Logins.AsNoTracking().Where(l => l.UserId == user.UserId).ToListAsync(ct);
        return new LinkedAccountsResponseContracts(
            links.Select(l => new LinkedAccountViewContracts(l.Id, l.ProviderId, providers.FirstOrDefault(p => p.Id == l.ProviderId)?.DisplayName ?? "Removed provider",
                l.Email, l.CreatedAt, l.LastUsedAt)).ToList(),
            providers.Where(p => links.All(l => l.ProviderId != p.Id))
                .Select(p => new AvailableProviderViewContracts(p.Id, p.DisplayName, p.Kind.ToString().ToLowerInvariant())).ToList());
    }
}
