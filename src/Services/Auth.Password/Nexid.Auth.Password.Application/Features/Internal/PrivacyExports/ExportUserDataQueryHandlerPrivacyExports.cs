using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Password.Application.Abstractions;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] IPasswordDbContextAbstractions db) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new
        {
            password = await db.Credentials.AsNoTracking().Where(c => c.UserId == userId)
                .Select(c => new { hasPassword = true, c.ChangedAt, c.FailedAttempts, c.LockoutEnd }).FirstOrDefaultAsync(ct),
        };
    }
}
