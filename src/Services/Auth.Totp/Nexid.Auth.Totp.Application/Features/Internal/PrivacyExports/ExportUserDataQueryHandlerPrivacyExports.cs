using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Totp.Application.Abstractions;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Totp.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] ITotpDbContextAbstractions db) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new
        {
            authenticatorApp = await db.Enrollments.AsNoTracking().Where(e => e.UserId == userId)
                .Select(e => new { e.Enabled, e.CreatedAt, e.EnabledAt }).FirstOrDefaultAsync(ct),
            recoveryCodesRemaining = await db.RecoveryCodes.CountAsync(c => c.UserId == userId && c.UsedAt == null, ct),
        };
    }
}
