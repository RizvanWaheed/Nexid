using Microsoft.EntityFrameworkCore;
using Nexid.AppRegistry.Domain;

namespace Nexid.AppRegistry.Application.Abstractions;

public interface IAppRegistryDbContextAbstractions
{
    DbSet<RegisteredApp> Apps { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
