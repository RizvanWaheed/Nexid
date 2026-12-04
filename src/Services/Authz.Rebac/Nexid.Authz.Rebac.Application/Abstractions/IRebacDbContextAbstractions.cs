using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Rebac.Domain;

namespace Nexid.Authz.Rebac.Application.Abstractions;

/// <summary>Persistence port of the ReBAC service (implemented by <c>RebacDbContextPersistence</c>).</summary>
public interface IRebacDbContextAbstractions
{
    DbSet<RelationTuple> Tuples { get; }
    DbSet<SchemaVersion> Schemas { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
