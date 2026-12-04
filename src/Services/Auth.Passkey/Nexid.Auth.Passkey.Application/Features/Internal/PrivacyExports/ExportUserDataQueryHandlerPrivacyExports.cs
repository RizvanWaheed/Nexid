using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Passkey.Application.Abstractions;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Passkey.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] IPasskeyDbContextAbstractions db) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new
        {
            securityKeys = await db.Credentials.AsNoTracking().Where(c => c.UserId == userId)
                .Select(c => new { c.Nickname, c.AaGuid, c.CreatedAt, c.LastUsedAt, c.IsBackedUp }).ToListAsync(ct),
        };
    }
}
