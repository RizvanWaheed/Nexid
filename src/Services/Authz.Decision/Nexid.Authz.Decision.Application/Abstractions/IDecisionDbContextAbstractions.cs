using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Decision.Domain;

namespace Nexid.Authz.Decision.Application.Abstractions;

/// <summary>Persistence port of the decision service.</summary>
public interface IDecisionDbContextAbstractions
{
    DbSet<EngineBinding> Bindings { get; }
    DbSet<DecisionSettings> Settings { get; }
    DbSet<DecisionRecord> Records { get; }
    DbSet<AccessProfile> Profiles { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
