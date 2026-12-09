using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Services;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/> (GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service.)</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] IOtpDbContextAbstractions db) : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new
        {
            secondFactors = await db.Factors.AsNoTracking().Where(f => f.UserId == userId)
                .Select(f => new { channel = f.Channel.ToString(), phone = f.DestinationHint, f.CreatedAt, f.LastUsedAt }).ToListAsync(ct),
            pushDevices = await db.Devices.AsNoTracking().Where(d => d.UserId == userId)
                .Select(d => new { d.Name, d.Platform, d.CreatedAt, d.LastUsedAt }).ToListAsync(ct),
            codesSentLast30Days = await db.Challenges.AsNoTracking().CountAsync(c => c.UserId == userId && c.CreatedAt > DateTimeOffset.UtcNow.AddDays(-30), ct),
        };
    }
}
