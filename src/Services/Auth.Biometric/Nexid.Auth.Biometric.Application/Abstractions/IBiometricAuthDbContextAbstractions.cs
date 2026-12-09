using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Biometric.Domain;

namespace Nexid.Auth.Biometric.Application.Abstractions;

public interface IBiometricAuthDbContextAbstractions
{
    DbSet<BiometricLoginPolicy> Policies { get; }
    DbSet<BiometricFactor> Factors { get; }
    Guid CurrentTenantId { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
