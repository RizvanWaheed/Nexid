using Microsoft.EntityFrameworkCore;
using Nexid.Bio.Subjects.Domain;

namespace Nexid.Bio.Subjects.Application.Abstractions;

/// <summary>Persistence port of bio-subjects.</summary>
public interface ISubjectsDbContextAbstractions
{
    DbSet<BiometricSubject> Subjects { get; }
    Guid CurrentTenantId { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
