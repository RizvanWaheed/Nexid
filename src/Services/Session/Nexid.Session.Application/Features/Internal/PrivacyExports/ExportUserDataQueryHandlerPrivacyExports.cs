using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Common.Cqrs;
using Nexid.Session.Application.Abstractions;

namespace Nexid.Session.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] ISessionDbContextAbstractions db) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new
        {
            sessions = await db.Sessions.AsNoTracking().Where(s => s.UserId == userId).OrderByDescending(s => s.CreatedAt).Take(500)
                .Select(s => new { s.CreatedAt, s.LastSeenAt, s.ExpiresAt, s.IpAddress, s.DeviceLabel, s.AuthMethods, s.RevokedAt, s.RevokedReason })
                .ToListAsync(ct),
            secondFactors = await db.UserFactors.AsNoTracking().Where(f => f.UserId == userId).Select(f => new { f.Method, f.EnrolledAt }).ToListAsync(ct),
        };
    }
}
