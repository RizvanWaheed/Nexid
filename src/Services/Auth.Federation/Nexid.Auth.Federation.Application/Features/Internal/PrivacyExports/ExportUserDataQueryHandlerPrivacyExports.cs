using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] IFederationDbContextAbstractions db) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new
        {
            externalLogins = await db.Logins.AsNoTracking().Where(l => l.UserId == userId)
                .Join(db.Providers, l => l.ProviderId, p => p.Id, (l, p) => new { provider = p.DisplayName, l.Email, l.CreatedAt, l.LastUsedAt })
                .ToListAsync(ct),
        };
    }
}
