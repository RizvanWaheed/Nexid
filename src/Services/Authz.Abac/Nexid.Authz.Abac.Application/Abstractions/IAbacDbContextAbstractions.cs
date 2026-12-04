using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Abac.Domain;

namespace Nexid.Authz.Abac.Application.Abstractions;

/// <summary>Persistence port of the ABAC service (implemented by <c>AbacDbContextPersistence</c>).</summary>
public interface IAbacDbContextAbstractions
{
    DbSet<Policy> Policies { get; }
    DbSet<AbacSettings> Settings { get; }
    DbSet<AttributeDefinition> AttributeDefinitions { get; }
    DbSet<AttributeRecord> AttributeRecords { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
