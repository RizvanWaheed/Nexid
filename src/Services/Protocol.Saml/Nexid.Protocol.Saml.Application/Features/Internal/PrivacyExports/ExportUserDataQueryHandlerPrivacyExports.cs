using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Abstractions;

namespace Nexid.Protocol.Saml.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] ISamlDbContextAbstractions db) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new
        {
            samlLinks = await db.Links.AsNoTracking().Where(l => l.UserId == userId)
                .Join(db.IdentityProviders, l => l.IdentityProviderId, i => i.Id, (l, i) => new { provider = i.DisplayName, l.NameId, l.Email, l.CreatedAt, l.LastUsedAt })
                .ToListAsync(ct),
            samlSessions = await db.Participations.AsNoTracking().Where(p => p.UserId == userId)
                .Join(db.ServiceProviders, p => p.ServiceProviderId, s => s.Id, (p, s) => new { serviceProvider = s.EntityId, p.CreatedAt })
                .ToListAsync(ct),
        };
    }
}
