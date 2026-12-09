using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Biometric.Application.Abstractions;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Internal.PrivacyExports;

/// <summary>Handles <see cref="ExportUserDataQueryPrivacyExports"/>: enrolled biometric factors (templates are exported by the modality services).</summary>
public sealed class ExportUserDataQueryHandlerPrivacyExports([FromKeyedServices(DataSourcesCqrs.Read)] IBiometricAuthDbContextAbstractions db)
    : IQueryHandlerCqrs<ExportUserDataQueryPrivacyExports, object>
{
    public async Task<object> HandleAsync(ExportUserDataQueryPrivacyExports query, CancellationToken ct) => new
    {
        biometricFactors = await db.Factors.AsNoTracking().Where(f => f.UserId == query.UserId)
            .Select(f => new { f.Modality, f.EnrolledAt, f.LastUsedAt }).ToListAsync(ct),
    };
}
