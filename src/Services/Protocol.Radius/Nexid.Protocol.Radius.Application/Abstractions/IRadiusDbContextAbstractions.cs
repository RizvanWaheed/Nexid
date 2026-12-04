using Microsoft.EntityFrameworkCore;
using Nexid.Protocol.Radius.Domain;

namespace Nexid.Protocol.Radius.Application.Abstractions;

public interface IRadiusDbContextAbstractions
{
    DbSet<RadiusClient> Clients { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
